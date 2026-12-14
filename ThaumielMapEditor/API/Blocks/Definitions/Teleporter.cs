// -----------------------------------------------------------------------
// <copyright file="Teleporter.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using DrawableLine;
using PlayerRoles;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Components;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Teleporter")]
    public sealed class Teleporter : ServerDefinition<Teleporter.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Teleporter";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Teleporter;

        [GitBookPage("Blocks/Definitions/Teleporter/Server")]
        public sealed class Server : ServerObject
        {
            private static readonly Dictionary<Guid, Server> RegisteredTeleporters = [];

            /// <summary>
            /// Gets the <see cref="Server"/>s currently registered by their <see cref="Id"/>.
            /// </summary>
            public static IReadOnlyDictionary<Guid, Server> Teleporters => RegisteredTeleporters;

            /// <summary>
            /// Gets the Id for this <see cref="Server"/> instance
            /// </summary>
            [YamlMember(Alias = "Id")]
            [BinaryProperty(Name = "Id")]
            public Guid Id { get; set; }

            /// <summary>
            /// Gets or sets the Id to teleport to for this <see cref="Server"/> instance
            /// </summary>
            [YamlMember(Alias = "Target")]
            [BinaryProperty(Name = "Target")]
            public List<Guid> Targets { get; set; } = [];

            /// <summary>
            /// Gets or sets the cooldown time for this <see cref="Server"/> instance
            /// </summary>
            [BlockyBlock(
                "teleporter_cooldown",
                UnityTooltip = "The cooldown between teleports.",
                UnityExplanation = "The number of seconds a player must wait before teleporting again.")
            ]
            [YamlMember(Alias = "CoolDown")]
            [BinaryProperty(Name = "CoolDown")]
            [ToolGunSetting("Cooldown", Key = "Cooldown", Min = 0f, Max = 120f)]
            public float CoolDown { get; set; }

            /// <summary>
            /// Gets or sets the <see cref="RoleTypeId"/>s allowed for this <see cref="Server"/> instance
            /// </summary>
            [YamlMember(Alias = "AllowedRoles")]
            [BinaryProperty(Name = "AllowedRoles")]
            public List<RoleTypeId> AllowedRoles { get; set; } = [];

            /// <summary>
            /// Gets or sets whether this <see cref="Server"/> instance uses perplayer cooldowns or global cooldowns.
            /// </summary>
            [BlockyBlock(
                "teleporter_per_player_cooldown",
                UnityTooltip = "Whether the cooldown is tracked per player.",
                UnityExplanation = "When disabled the cooldown is shared by every player.")
            ]
            [YamlMember(Alias = "PerPlayerCooldown")]
            [BinaryProperty(Name = "PerPlayerCooldown")]
            [ToolGunSetting("Per Player Cooldown", Key = "PerPlayer")]
            public bool PerPlayerCooldown { get; set; }

            /// <summary>
            /// Gets the <see cref="TeleporterFlags"/> of this <see cref="Server"/> instance
            /// </summary>
            [BlockyBlock(
                "teleporter_flags",
                UnityTooltip = "The behaviour flags for this teleporter.",
                UnityExplanation = "Controls how the teleporter selects its destination.")
            ]
            [YamlMember(Alias = "Flags")]
            [BinaryProperty(Name = "Flags")]
            [ToolGunSetting("Flags")]
            public TeleporterFlags Flags { get; set; }

            /// <inheritdoc/>
            public override ObjectType ObjectType { get; set; } = ObjectType.Teleporter;

            [YamlIgnore]
            #pragma warning disable CS8618
            public TeleporterHandler TeleporterHandler { get; private set; }
            #pragma warning restore CS8618

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                SetWorldTransform(schematic);
                Object = new($"Teleporter_{Id}");
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                BoxCollider collider = Object.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                TeleporterHandler = Object.AddComponent<TeleporterHandler>();
                TeleporterHandler.Init(this);
                RegisteredTeleporters[Id] = this;
                base.SpawnObject(schematic, serializable);
            }

            /// <inheritdoc/>
            public override void DestroyObject(SchematicData schematic)
            {
                RegisteredTeleporters.Remove(Id);
                if (TeleporterHandler != null && TeleporterHandler.gameObject != null)
                    UnityEngine.Object.Destroy(TeleporterHandler.gameObject);

                base.DestroyObject(schematic);
            }

            public void DrawLines()
            {
                if (TeleporterHandler.Collider == null)
                    return;
                    
                DrawableLines.GenerateBounds(TeleporterHandler.Collider.bounds);
            }
        }
    }
}