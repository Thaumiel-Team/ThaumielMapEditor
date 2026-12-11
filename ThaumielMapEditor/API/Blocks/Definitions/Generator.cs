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

            public bool ActivationReady
            {
                get
                {
                    if (Base == null)
                        return false;

                    return Base.ActivationReady;
                }
            }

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

            public bool IsLocked => !IsUnlocked;

            public float TimeLeft
            {
                get
                {
                    if (Base == null)
                        return 0;

                    return Base.TimeLeft;
                }
            }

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