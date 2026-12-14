// -----------------------------------------------------------------------
// <copyright file="Target.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using AdminToys;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Target")]
    public sealed class Target : ServerDefinition<Target.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Target";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Target;

        [GitBookPage("Blocks/Definitions/Target/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The instantiated <see cref="ShootingTarget"/> component for the spawned object.
            /// This value is null until <see cref="SpawnObject(SchematicData, SerializableObject)"/> is called.
            /// </summary>
            [YamlIgnore]
            #pragma warning disable CS8618
            public ShootingTarget Base { get; private set; }
            #pragma warning restore CS8618

            /// <summary>
            /// The configured <see cref="TargetType"/> for this target.
            /// </summary>
            [BlockyBlock(
                "target_type",
                UnityTooltip = "The shooting target variant.",
                UnityExplanation = "Changing the type respawns the target with the new prefab.")
            ]
            [YamlMember(Alias = "TargetType")]
            [BinaryProperty(Name = "TargetType")]
            [ToolGunSetting("Target Type")]
            public TargetType Type
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || Object == null)
                        return;
                        
                    NetworkServer.Destroy(Object);
                    SpawnObject();
                }
            }

            /// <inheritdoc/>
            public override ObjectType ObjectType { get; set; } = ObjectType.Target;

            /// <summary>
            /// Returns the prefab <see cref="ShootingTarget"/> that corresponds to the provided <paramref name="type"/>.
            /// </summary>
            /// <param name="type">The target variant to resolve a prefab for.</param>
            /// <returns>The matching <see cref="ShootingTarget"/> prefab.</returns>
            /// <exception cref="InvalidOperationException">Thrown when an unsupported <paramref name="type"/> is provided.</exception>
            public ShootingTarget? GetPrefab(TargetType type)
            {
    			ShootingTarget? prefab = type switch
    			{
    				TargetType.Binary => PrefabHelper.ShootingTargetBinary,
    				TargetType.ClassD => PrefabHelper.ShootingTargetDBoy,
    				TargetType.Sport => PrefabHelper.ShootingTargetSport,
    				_ => throw new InvalidOperationException(),
    			};
                return prefab;
            }

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                ShootingTarget? prefab = GetPrefab(Type);
                if (prefab == null) 
                    return;
                
                ShootingTarget? target = UnityEngine.Object.Instantiate(prefab);
                NetworkServer.UnSpawn(target.gameObject);
                Object = target.gameObject;
                Base = target;
                SetWorldTransform(schematic);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(target.gameObject);
                NetId = target.netId;
                base.SpawnObject(schematic, serializable);
            }

            private void SpawnObject()
            {
                ShootingTarget? prefab = GetPrefab(Type);
                if (prefab == null) 
                    return;
                
                ShootingTarget? target = UnityEngine.Object.Instantiate(prefab);
                NetworkServer.UnSpawn(target.gameObject);
                Object = target.gameObject;
                Base = target;
                Base.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                NetworkServer.Spawn(target.gameObject);
                NetId = target.netId;
            }
        }
    }
}