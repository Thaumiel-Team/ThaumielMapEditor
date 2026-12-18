// -----------------------------------------------------------------------
// <copyright file="Generator.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using MapGeneration.Distributors;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;
using static MapGeneration.Distributors.GeneratorBase;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Generator")]
    public sealed class Generator : ServerDefinition<Generator.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Generator";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Generator;

        [GitBookPage("Blocks/Definitions/Generator/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The instantiated in game generator.
            /// </summary>
            [YamlIgnore]
            public GeneratorBase? Base { get; private set; }

            /// <inheritdoc/>
            public override ObjectType ObjectType => ObjectType.Generator;

            /// <summary>
            /// Whether or not this generator is locked.
            /// </summary>
            [BlockyBlock(
                "generator_locked",
                UnityTooltip = "Whether this generator is locked.",
                UnityExplanation = "Changing the locked state respawns the generator with the matching prefab.")
            ]
            [ToolGunSetting("Locked")]
            public bool Locked
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Respawn();
                }
            }

            [BlockyBlock(
                "generator_flags",
                UnityTooltip = "The generator behaviour flags.",
                UnityExplanation = "Controls generator behaviour such as activation and engagement.")
            ]
            [ToolGunSetting("Flags")]
            public GeneratorFlags Flags
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.Network_flags = (byte)value;
                }
            }

            [BlockyBlock(
                "generator_activation_ready",
                UnityTooltip = "Whether this generator is ready to activate.")
            ]
            public bool ActivationReady
            {
                get
                {
                    if (Base == null)
                        return false;

                    return Base.ActivationReady;
                }
            }

            [BlockyBlock(
                "generator_is_open",
                UnityTooltip = "Whether this generator is open.",
                UnityExplanation = "An open generator can be interacted with.")
            ]
            public bool IsOpen
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.IsOpen = value;
                }
            }

            [BlockyBlock(
                "generator_is_unlocked",
                UnityTooltip = "Whether this generator is unlocked.",
                UnityExplanation = "An unlocked generator does not require permissions to use.")
            ]
            public bool IsUnlocked
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.IsUnlocked = value;
                }
            }

            [BlockyBlock(
                "generator_is_locked",
                UnityTooltip = "Whether this generator is locked.")
            ]
            public bool IsLocked => !IsUnlocked;

            [BlockyBlock(
                "generator_time_left",
                UnityTooltip = "The time left before this generator finishes.")
            ]
            public float TimeLeft
            {
                get
                {
                    if (Base == null)
                        return 0;

                    return Base.TimeLeft;
                }
            }

            [BlockyBlock(
                "generator_engaged",
                UnityTooltip = "Whether this generator is engaged.",
                UnityExplanation = "An engaged generator is currently being activated.")
            ]
            public bool Engaged
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.Engaged = value;
                }
            }

            [BlockyBlock(
                "generator_activating",
                UnityTooltip = "Whether this generator is activating.",
                UnityExplanation = "An activating generator is running its activation sequence.")
            ]
            public bool Activating
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.Activating = value;
                }
            }

            [BlockyBlock(
                "generator_remaining_time",
                UnityTooltip = "The remaining activation time for this generator.")
            ]
            public short RemainingTime
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.RemainingTime = value;
                }
            }

            [BlockyBlock(
                "generator_required_permissions",
                UnityTooltip = "The permissions required to use this generator.",
                UnityExplanation = "Players need these permissions to interact with the generator.")
            ]
            [ToolGunSetting("Required Permissions", Key = "RequiredPermissions")]
            public DoorPermissionFlags RequiredPermissions
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.RequiredPermissions = value;
                }
            }

            [BlockyBlock(
                "generator_last_activator",
                UnityTooltip = "The player that last activated the generator.",
                UnityExplanation = "The player that last activated the generator.")
            ]
            public Player? LastActivator
            {
                get
                {
                    if (Base == null)
                        return null;

                    return Player.Get(Base.LastActivator.Hub);
                }
            }

            /// <summary>
            /// Whether or not the <see cref="Player"/> can use the switch on this generator.
            /// </summary>
            /// <param name="player">The player to check</param>
            /// <returns><see langword="true"/> if the <paramref name="player"/> can use this generator's switch otherwise false.</returns>
            [BlockyBlock(
                "generator_can_use",
                UnityTooltip = "Whether or not the player can use this generators switch.",
                UnityExplanation = "Whether or not the player can use this generators switch.")
            ]
            public bool CanUse(Player player)
            {
                if (Base == null)
                    return false;

                return Base.CanSwitch(player.ReferenceHub);
            }

            /// <summary>
            /// Returns the prefab depending on the <see cref="Locked"/> state of this generator.
            /// </summary>
            /// <returns>The matching prefab or <see langword="null"/> when it is not registered.</returns>
            public GeneratorBase? GetGenerator()
            {
                if (!PrefabHelper.Generators.TryGetValue(Locked ? GeneratorType.Normal : GeneratorType.Surface, out var gen))
                    return null;

                return gen;
            }

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                GeneratorBase? prefab = GetGenerator();
                if (prefab == null)
                {
                    LogManager.Warn($"Failed to spawn generator for schematic '{schematic.FileName}' because no prefab is registered'");
                    return;
                }

                Base = UnityEngine.Object.Instantiate(prefab);
                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                SetWorldTransform(schematic);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
                base.SpawnObject(schematic, serializable);
            }

            [BlockyBlock(
                "generator_respawn",
                UnityTooltip = "Respawns this generator in place.",
                UnityExplanation = "Recreates the generator with its current settings.")
            ]
            public void Respawn()
            {
                GeneratorBase? prefab = GetGenerator();
                if (prefab == null)
                {
                    LogManager.Warn($"Failed to respawn generator because no prefab is registered");
                    return;
                }

                Base = UnityEngine.Object.Instantiate(prefab);
                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
            }
        }
    }
}