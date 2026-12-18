// -----------------------------------------------------------------------
// <copyright file="LODZone.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using AdminToys;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Blocks.Definitions;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Helpers;
using UnityEngine;

namespace ThaumielMapEditor.API.Components
{
    [GitBookPage("Components/LODZone")]
    public class LODZone : TriggerHandler
    {
        /// <summary>
        /// Gets the list of <see cref="PrimitiveToyType"/>s that should be spawned and despawned when a <see cref="Player"/> enters or exits this zone.
        /// </summary>
        public List<PrimitiveToyType> PrimitivestoUnload { get; private set; } = [];

        /// <summary>
        /// Gets the <see cref="SchematicData"/> this zone belongs to.
        /// </summary>
#pragma warning disable CS8618
        public SchematicData Schematic { get; private set; }
#pragma warning restore CS8618

        /// <summary>
        /// Gets the index of this <see cref="LODZone"/> within its <see cref="SchematicData"/>.
        /// </summary>
        public uint Index { get; private set; }
        
        /// <summary>
        /// Initializes this <see cref="LODZone"/> instance and subscribes to the trigger enter and exit events.
        /// </summary>
        /// <param name="schematic">The <see cref="SchematicData"/> this zone belongs to.</param>
        /// <param name="unload">The list of <see cref="PrimitiveToyType"/>s to spawn and despawn as players enter and exit.</param>
        /// <param name="index">The index of this zone within the schematic.</param>
        public void Init(SchematicData schematic, List<PrimitiveToyType> unload, uint index)
        {
            PrimitivestoUnload = unload;
            Schematic = schematic;
            Index = index;
        }

        public override void OnPlayerEntered(Player player)
        {
            UpdateDictionary(player);

            foreach (Primitive.Client prim in Schematic.GetClientObject<Primitive.Client>())
            {
                if (!PrimitivestoUnload.Contains(prim.PrimitiveToyType))
                    continue;

                prim.SpawnForPlayer(player);
                foreach (Player spectator in player.CurrentSpectators)
                {
                    prim.SpawnForPlayer(spectator);
                }
            }
        }

        public override void OnPlayerExited(Player player)
        {
            RemoveFromDictionary(player);

            foreach (Primitive.Client prim in Schematic.GetClientObject<Primitive.Client>())
            {
                if (!PrimitivestoUnload.Contains(prim.PrimitiveToyType))
                    continue;

                prim.DestroyForPlayer(player);
                foreach (Player spectator in player.CurrentSpectators)
                {
                    prim.DestroyForPlayer(spectator);
                }
            }
        }

        private void RemoveFromDictionary(Player player)
        {
            if (LODHelper.PlayersInLODZones.TryGetValue(player, out var zones))
            {
                zones.Remove(this);

                if (zones.Count == 0)
                    LODHelper.PlayersInLODZones.Remove(player);
            }
            else
            {
                LogManager.Warn($"Failed to get player {player.DisplayName} - ({player.PlayerId}) from PlayersInLODZones dictionary.");
            }
        }

        private void UpdateDictionary(Player player)
        {
            if (!LODHelper.PlayersInLODZones.TryGetValue(player, out var zones))
            {
                zones = [];
                LODHelper.PlayersInLODZones[player] = zones;
            }

            zones.Add(this);
        }
    }
}