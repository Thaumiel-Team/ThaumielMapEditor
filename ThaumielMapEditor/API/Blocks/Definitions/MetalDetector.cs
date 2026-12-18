// -----------------------------------------------------------------------
// <copyright file="MetalDetector.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Hazards;
using InventorySystem.Items;
using LabApi.Features.Wrappers;
using LabApiExtensions.FakeExtension;
using Mirror;
using PlayerRoles;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    public class MetalDetector : ServerDefinition<MetalDetector.Server>
    {
        public static HashSet<Server> Instances = [];

        public static bool TryGetInstance(MetalGateHazard bse, [NotNullWhen(true)] out Server? inst)
        {
            inst = GetInstance(bse);
            return inst != null;
        }

        public static Server? GetInstance(MetalGateHazard bse)
        {
            foreach (Server serv in Instances)
            {
                if (serv.Base != bse)
                    continue;

                return serv;
            }

            return null;
        }

        public override string Name => "MetalDetector";

        public override ObjectType ObjectType => ObjectType.MetalDetector;

        public sealed class Server : ServerObject
        {
            public MetalGateHazard? Base { get; set; }

            /// <summary>
            /// Gets or sets the <see cref="ItemFlags"/> that will trigger the alarm.
            /// </summary>
            [ToolGunSetting("Item Triggers")]
            [BlockyBlock(
                "metal_detector_item_triggers",
                UnityTooltip = "The specified item flags that will trigger this metal detector.",
                UnityExplanation = "The specified item flags that will trigger this metal detector.")
            ]
            public ItemFlags ItemTriggers { get; set; } = ItemFlags.Metal;

            /// <summary>
            /// Gets or sets the <see cref="Team"/>'s that will always trigger the alarm. Without allocating a new array when setting.
            /// </summary>
            public Team[] TriggerTeamsNoAlloc
            {
                get;
                set
                {
                    field = value;
                    if (Base == null)
                        return;

                    Base.Teams = value;
                }
            } = [Team.ChaosInsurgency, Team.FoundationForces];

            /// <summary>
            /// Gets or sets the <see cref="Team"/>'s that will always trigger the alarm. 
            /// </summary>
            public IEnumerable<Team> TriggerTeams
            {
                get => TriggerTeamsNoAlloc;
                set => TriggerTeamsNoAlloc = value.ToArray();
            }

            /// <summary>
            /// Gets or sets the <see cref="RoleTypeId"/>'s that will always trigger the alarm. Without allocating a new array when setting.
            /// </summary>
            public RoleTypeId[] TriggerRolesNoAlloc
            {
                get;
                set
                {
                    field = value;
                    if (Base == null)
                        return;

                    Base.Roles = value;
                }
            } = [];

            /// <summary>
            /// Gets or sets the <see cref="RoleTypeId"/>'s that will always trigger the alarm. 
            /// </summary>
            public IEnumerable<RoleTypeId> TriggerRoles
            {
                get => TriggerRolesNoAlloc;
                set => TriggerRolesNoAlloc = value.ToArray();
            }

            /// <summary>
            /// Gets or sets whether roles like <see cref="RoleTypeId.Scp3114"/> or <see cref="RoleTypeId.Scp953"/> will trigger the alarm if their disguised role is in <see cref="TriggerTeams"/> or <see cref="TriggerRoles"/>.
            /// </summary>
            [ToolGunSetting("Trigger On Disguised Roles", Key = "TriggerOnDisguised")]
            public bool TriggerOnDisguisedRoles
            {
                get;
                set
                {
                    field = value;
                    if (Base == null)
                        return;

                    Base.TriggerOnDisguisedRoles = value;
                }
            } = true;

            /// <summary>
            /// Gets or sets whether ammo will trigger the alarm. 
            /// </summary>
            [ToolGunSetting("Trigger On Ammo")]
            public bool TriggerOnAmmo { get; set; } = true;

            /// <summary>
            /// Plays the alarm for this instance. 
            /// </summary>
            [BlockyBlock(
                "metal_detector_play_alarm",
                UnityTooltip = "Plays the alarm for this metal detector.",
                UnityExplanation = "Plays the alarm for this metal detector.")
            ]
            public void PlayAlarm() => Base?.RpcTriggerAlarm();

            /// <summary>
            /// Plays the alarm for this instance.
            /// </summary>
            /// <param name="trigger">The object that triggered this alarm.</param>
            public void PlayAlarm(object trigger) => Base?.ServerActivateAlarm(trigger);

            /// <summary>
            /// Plays the alarm for only this <see cref="Player"/>
            /// </summary>
            /// <param name="player">The player to play the alarm for.</param>
            public void PlayAlarmForPlayer(Player player)
            {
                if (Base == null)
                    return;

                player.SendFakeRPC(Base, -110717364);
            }

            /// <summary>
            /// Plays the alarm for only these <see cref="Player"/>'s
            /// </summary>
            /// <param name="players">The players to play the alarm for.</param>
            public void PlayAlarmForPlayers(IEnumerable<Player> players)
            {
                if (Base == null)
                    return;

                foreach (Player player in players)
                {
                    player.SendFakeRPC(Base, -110717364);
                }
            }

            internal void InvokeEntered(Collider collider) => OnObjectEntered?.Invoke(collider);

            /// <summary>
            /// Invoked when a object enters the collider for the Metal Detector.
            /// </summary>
            public event Action<Collider>? OnObjectEntered;

            internal void InvokeEntering(Collider collider) => OnObjectEntering?.Invoke(collider);

            /// <summary>
            /// Invoked when a object is entering the collider for the Metal Detector.
            /// </summary>
            public event Action<Collider>? OnObjectEntering;

            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                Base = UnityEngine.Object.Instantiate(PrefabHelper.MetalDetector);
                if (Base == null)
                {
                    LogManager.Warn($"Failed to spawn metal detector for schematic '{schematic.FileName}' because no prefab is registered'");
                    return;
                }

                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                SetWorldTransform(schematic);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
                Instances.Add(this);
                base.SpawnObject(schematic, serializable);
            }

            public override void DestroyObject(SchematicData schematic)
            {
                Instances.Remove(this);
                base.DestroyObject(schematic);
            }
        }
    }
}