// -----------------------------------------------------------------------
// <copyright file="RagdollSpawner.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/RagdollSpawner")]
    public sealed class RagdollSpawner : ServerDefinition<RagdollSpawner.Server>
    {
        /// <inheritdoc/>
        public override string Name => "RagdollSpawner";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.RagdollSpawner;

        [GitBookPage("Blocks/Definitions/RagdollSpawner/Server")]
        public sealed class Server : ServerObject
        {
            [YamlIgnore]
            public Ragdoll? Base { get; internal set; }

            [YamlMember(Alias = "RoleType")]
            [BinaryProperty(Name = "RoleType")]
            [ToolGunSetting("Role Type", Key = "Role", Group = "Ragdoll", Header = "Ragdoll")]
            [BlockyBlock(
                "ragdoll_spawner_roletype",
                UnityTooltip = "The type of roles ragdoll to be spawned.",
                UnityExplanation = "The roletype whose ragdoll will be spawned.",
                UnityMessage = "Role: %1")
            ]
            public RoleTypeId RoleType { get; set; }

            [YamlMember(Alias = "Chance")]
            [BinaryProperty(Name = "Chance")]
            [ToolGunSetting("Spawn Chance", Key = "Chance", Group = "Ragdoll", Header = "Ragdoll", Min = 0f, Max = 100f)]
            [BlockyBlock(
                "ragdoll_spawner_chance",
                UnityTooltip = "The chance the ragdoll will spawn.",
                UnityExplanation = "The chance this spawner will spawn a ragdoll.",
                UnityMessage = "Pause Speaker: %1")
            ]
            public float SpawnChance { get; set; }

            [YamlMember(Alias = "DeathReason")]
            [BinaryProperty(Name = "DeathReason")]
            [ToolGunSetting("Death Reason", Group = "Ragdoll", Header = "Ragdoll", MaxLength = 128)]
            public string DeathReason { get; set; } = string.Empty;

            [YamlMember(Alias = "DollName")]
            [BinaryProperty(Name = "DollName")]
            [ToolGunSetting("Doll Name", Key = "Name", Group = "Ragdoll", Header = "Ragdoll", MaxLength = 64)]
            public string DollName { get; set; } = string.Empty;

            public override ObjectType ObjectType => ObjectType.RagdollSpawner;

            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                SetWorldTransform(schematic);
                if (Random.Range(0f, 100f) > SpawnChance)
                    return;

                CustomReasonDamageHandler handler = new(DeathReason);
                Base = Ragdoll.SpawnRagdoll(RoleType, Position, Rotation, handler, Name, Scale);
                Object = new();
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                SelectionProxyHelper.AddTrigger(Object);
                base.SpawnObject(schematic, serializable);
            }

            /// <inheritdoc/>
            public override void DestroyObject(SchematicData schematic)
            {
                Base?.Destroy();
                SelectionProxyHelper.DestroyProxy(this);
                base.DestroyObject(schematic);
            }
        }
    }
}