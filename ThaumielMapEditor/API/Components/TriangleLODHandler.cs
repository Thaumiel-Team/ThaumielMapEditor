// -----------------------------------------------------------------------
// <copyright file="TriangleLODHandler.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LabApi.Features.Wrappers;
using MEC;
using ThaumielMapEditor.API.Blocks;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Struct;
using UnityEngine;

namespace ThaumielMapEditor.API.Components
{
    public class TriangleLODHandler : TriggerHandler
    {
        /// <summary>
        /// Gets the maximum number of objects shown or hidden per frame.
        /// </summary>
        public const int ObjectsPerFrame = 200;

        private readonly Dictionary<Player, CoroutineHandle> Updates = [];
        private readonly HashSet<Player> Viewers = [];
        private IEnumerable<TriangleLODHandler> Relatives = [];

        /// <summary>
        /// Gets or sets the players currently inside this zone.
        /// </summary>
        public HashSet<Player> ContainedPlayers { get; set; } = [];

        /// <summary>
        /// Gets or sets the LOD schematic handled by this zone.
        /// </summary>
        public LODSchematic Schematic { get; set; }

        /// <summary>
        /// Gets or sets the schematic that owns this zone.
        /// </summary>
        public SchematicData? Root { get; set; }

        /// <summary>
        /// Initializes this zone.
        /// </summary>
        /// <param name="schematic">The LOD schematic handled by this zone.</param>
        /// <param name="root">The schematic that owns this zone.</param>
        /// <param name="relatives">The other <see cref="TriangleLODHandler"/> instances attached to the root schematic.</param>
        public void Init(LODSchematic schematic, SchematicData root, IEnumerable<TriangleLODHandler>? relatives = null)
        {
            Schematic = schematic;
            Root = root;
            Relatives = relatives ?? [];

            BoxCollider? collider = Collider;
            if (collider != null)
                collider.size = Schematic.Bounds;
        }

        public void SetRelatives(IEnumerable<TriangleLODHandler> relatives)
        {
            List<TriangleLODHandler> list = relatives.ToList();
            foreach (TriangleLODHandler relative in relatives)
            {
                if (relative == this)
                    list.Remove(relative);
            }

            Relatives = list;
        }

        public override void OnPlayerEntered(Player player)
        {
            if (player == null || player.IsDestroyed)
                return;

            if (!ContainedPlayers.Add(player))
                return;

            ShowSchematic(player);
        }

        public override void OnPlayerExited(Player player)
        {
            if (player == null || Contains(player))
                return;

            ContainedPlayers.Remove(player);

            foreach (Player viewer in Viewers.ToArray())
            {
                if (ShouldStayVisible(viewer))
                    continue;

                HideSchematic(viewer, true);
            }
        }

        /// <summary>
        /// Shows the schematic for the players inside the zone and hides it for every other player.
        /// </summary>
        /// <remarks>
        /// Called once the LOD schematic is fully spawned so players that never trigger the zone start hidden.
        /// </remarks>
        public void ApplyInitialState()
        {
            if (Schematic.Schematic == null)
                return;

            ContainedPlayers.Clear();
            Viewers.Clear();

            foreach (Player player in Player.ReadyList.ToArray())
            {
                if (!IsUsable(player))
                    continue;

                if (Contains(player))
                {
                    ContainedPlayers.Add(player);
                    ShowSchematic(player);
                    continue;
                }

                HideSchematic(player, true);
            }
        }

        /// <summary>
        /// Checks whether the given player is inside the zone bounds.
        /// </summary>
        /// <param name="player">The player to check.</param>
        /// <returns><see langword="true"/> when the player is inside the zone.</returns>
        public bool Contains(Player player)
        {
            BoxCollider? collider = Collider;
            return collider != null && player != null && !player.IsDestroyed && collider.bounds.Contains(player.Position);
        }

        /// <summary>
        /// Queues the schematic to be shown for the given player.
        /// </summary>
        /// <param name="player">The player to show the schematic for.</param>
        /// <param name="ignoreSpectators">Whether the spectators of the player should be skipped.</param>
        public void ShowSchematic(Player player, bool ignoreSpectators = false)
        {
            if (player == null || player.IsDestroyed)
                return;

            Viewers.Add(player);
            QueueUpdate(player, true);

            foreach (TriangleLODHandler relative in Relatives)
            {
                if (!relative.Viewers.Contains(player))
                    continue;

                relative.HideSchematic(player);
            }

            if (ignoreSpectators)
                return;

            foreach (Player spectator in player.CurrentSpectators.ToArray())
            {
                if (spectator == null || spectator == player)
                    continue;

                ShowSchematic(spectator, true);
            }
        }

        /// <summary>
        /// Queues the schematic to be hidden for the given player.
        /// </summary>
        /// <param name="player">The player to hide the schematic for.</param>
        /// <param name="ignoreSpectators">Whether the spectators of the player should be skipped.</param>
        public void HideSchematic(Player player, bool ignoreSpectators = false)
        {
            if (player == null)
                return;

            Viewers.Remove(player);
            QueueUpdate(player, false);

            if (ignoreSpectators)
                return;

            foreach (Player spectator in player.CurrentSpectators.ToArray())
            {
                if (spectator == null || spectator == player || ShouldStayVisible(spectator))
                    continue;

                HideSchematic(spectator, true);
            }
        }

        private bool ShouldStayVisible(Player viewer)
        {
            if (viewer == null || viewer.IsDestroyed)
                return false;

            if (ContainedPlayers.Contains(viewer))
                return true;

            foreach (Player contained in ContainedPlayers)
            {
                if (contained == null || contained.IsDestroyed)
                    continue;

                foreach (Player spectator in contained.CurrentSpectators)
                {
                    if (spectator == viewer)
                        return true;
                }
            }

            return false;
        }

        private void QueueUpdate(Player player, bool show)
        {
            if (!IsUsable(player))
                return;

            if (Updates.TryGetValue(player, out CoroutineHandle running) && Timing.IsRunning(running))
                Timing.KillCoroutines(running);

            Updates[player] = Timing.RunCoroutine(UpdateRoutine(player, show));
        }

        private IEnumerator<float> UpdateRoutine(Player player, bool show)
        {
            SchematicData? schematic = Schematic.Schematic;
            if (schematic == null)
            {
                Updates.Remove(player);
                yield break;
            }

            List<ClientObject> clients = schematic.GetClientObjects().ToList();
            List<ServerObject> servers = schematic.GetServerObjects().ToList();

            int handled = 0;

            foreach (ClientObject client in clients)
            {
                if (!IsUsable(player))
                {
                    Updates.Remove(player);
                    yield break;
                }

                if (client == null)
                    continue;

                if (show)
                {
                    if (!client.IsSpawnedForPlayer(player))
                        client.SpawnForPlayer(player);
                }
                else if (client.IsSpawnedForPlayer(player))
                    client.DespawnForPlayer(player);

                if (++handled < ObjectsPerFrame)
                    continue;

                handled = 0;
                yield return Timing.WaitForOneFrame;
            }

            foreach (ServerObject server in servers)
            {
                if (!IsUsable(player))
                {
                    Updates.Remove(player);
                    yield break;
                }

                if (server == null || server.Object == null)
                    continue;

                if (show)
                {
                    server.ShowForPlayer(player);
                }
                else
                    server.HideForPlayer(player);

                if (++handled < ObjectsPerFrame)
                    continue;

                handled = 0;
                yield return Timing.WaitForOneFrame;
            }

            Updates.Remove(player);
        }

        private static bool IsUsable(Player? player) =>
            player != null
            && !player.IsDestroyed
            && !player.IsHost
            && !player.IsDummy
            && player.Connection != null
            && player.Connection.isReady;

        internal void Forget(Player player)
        {
            if (player == null)
                return;

            ContainedPlayers.Remove(player);
            Viewers.Remove(player);

            if (!Updates.TryGetValue(player, out CoroutineHandle handle))
                return;

            if (Timing.IsRunning(handle))
                Timing.KillCoroutines(handle);

            Updates.Remove(player);
        }

        private void OnDestroy()
        {
            foreach (CoroutineHandle handle in Updates.Values)
                Timing.KillCoroutines(handle);

            Updates.Clear();
            Viewers.Clear();
            ContainedPlayers.Clear();
        }
    }
}