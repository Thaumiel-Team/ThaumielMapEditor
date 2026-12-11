// -----------------------------------------------------------------------
// <copyright file="Interactable.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using AdminToys;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using static AdminToys.InvisibleInteractableToy;
using System;
using LabApi.Features.Wrappers;
using YamlDotNet.Serialization;
using Interactables.Interobjects.DoorUtils;
using ThaumielMapEditor.Events.EventArgs.Handlers;
using PlayerRoles;
using System.Collections.Generic;
using DrawableLine;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Interactable")]
    public sealed class Interactable : ServerDefinition<Interactable.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Interactable";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Interactable;

        [GitBookPage("Blocks/Definitions/Interactable/Server")]
        public sealed class Server : ServerObject
        {
            private static readonly Dictionary<InvisibleInteractableToy, Server> InteractionCache = [];

            /// <summary>
            /// Invoked when the <see cref="Player"/> interacts with the <see cref="InvisibleInteractableToy"/> base object.
            /// Only invoked if <see cref="InteractionDuration"/> is 0.
            /// </summary>
            public static event Action<Server, Player>? OnInteracted;

            /// <summary>
            /// Invoked when the <see cref="Player"/> starts interacting with the <see cref="InvisibleInteractableToy"/> base object.
            /// Only invoked if <see cref="InteractionDuration"/> is greater than 0.
            /// </summary>
            public static event Action<Server, Player>? OnSearching;

            /// <summary>
            /// Invoked when the <see cref="Player"/> finishes interacting with the <see cref="InvisibleInteractableToy"/> base object.
            /// Only invoked if <see cref="InteractionDuration"/> is greater than 0.
            /// </summary>
            public static event Action<Server, Player>? OnSearched;

            /// <summary>
            /// Invoked when the <see cref="Player"/> cancels their interaction with the <see cref="InvisibleInteractableToy"/> base object.
            /// Only invoked if <see cref="InteractionDuration"/> is greater than 0.
            /// </summary>
            public static event Action<Server, Player>? OnSearchAborted;

            /// <summary>
            /// The runtime instance of the underlying <see cref="InvisibleInteractableToy"/>.
            /// </summary>
            [YamlIgnore]
            #pragma warning disable CS8618
            public InvisibleInteractableToy Base { get; private set; }
            #pragma warning restore CS8618

            public override ObjectType ObjectType { get; set; } = ObjectType.Interactable;

            [YamlMember(Alias = "Shape")]
            [BinaryProperty(Name = "Shape")]
            [ToolGunSetting("Shape", Group = "Interact", Header = "Interactable")]
            public ColliderShape Shape
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    Base?.Shape = value;
                }
            }

            [YamlMember(Alias = "Duration")]
            [BinaryProperty(Name = "Duration")]
            [ToolGunSetting("Duration", Key = "Duration", Group = "Interact", Header = "Interactable", Min = 0f, Max = 30f)]
            public float InteractionDuration
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    Base?.InteractionDuration = value;
                }
            }

            [YamlMember(Alias = "Locked")]
            [BinaryProperty(Name = "Locked")]
            [ToolGunSetting("Locked", Key = "Locked", Group = "Interact", Header = "Interactable")]
            public bool IsLocked
            {
                get;
                set
                {
                    if (field == value)
                        return;
                    
                    field = value;
                    Base?.IsLocked = value;
                }
            }

            [YamlMember(Alias = "Permissions")]
            [BinaryProperty(Name = "Permissions")]
            [ToolGunSetting("Permissions", Group = "Interact", Header = "Interactable")]
            public DoorPermissionFlags Permissions { get; set; }

            public override Vector3 Scale
            {
                get;
                set
                {
                    field = value;
                    Base?.Scale = value;
                }
            }

            [YamlIgnore]
            public bool CanSearch => Base?.CanSearch ?? false;

            [YamlMember(Alias = "AllowedRoles")]
            [BinaryProperty(Name = "AllowedRoles")]
            public List<RoleTypeId> AllowedRoles { get; set; } = [];

            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (PrefabHelper.Interactable == null)
                {
                    LogManager.Warn($"Failed to spawn Interact Object. Prefab is null.");
                    return;
                }

                InvisibleInteractableToy toy = UnityEngine.Object.Instantiate(PrefabHelper.Interactable);
                NetworkServer.UnSpawn(toy.gameObject);
                Base = toy;
                Object = toy.gameObject;
                SetWorldTransform(schematic);
                Base?.Shape = Shape;
                Base?.InteractionDuration = InteractionDuration;
                Base?.IsLocked = IsLocked;
                Base?.Scale = Scale;
                NetworkServer.Spawn(toy.gameObject);
                NetId = toy.netId;
                toy.OnInteracted += HandleInteracted;
                toy.OnSearching += HandleSearching;
                toy.OnSearched += HandleSearched;
                toy.OnSearchAborted += HandleSearchAborted;
                InteractionCache[toy] = this;
                base.SpawnObject(schematic, serializable);
            }

            public void SpawnObject(SchematicData schematic)
            {
                if (PrefabHelper.Interactable == null)
                {
                    LogManager.Warn($"Failed to spawn Interact Object. Prefab is null.");
                    return;
                }

                InvisibleInteractableToy toy = UnityEngine.Object.Instantiate(PrefabHelper.Interactable);
                NetworkServer.UnSpawn(toy.gameObject);
                Base = toy;
                Object = toy.gameObject;
                SetWorldTransform(schematic);
                Base.Shape = Shape;
                Base.InteractionDuration = InteractionDuration;
                Base.IsLocked = IsLocked;
                Base.Scale = Scale;
                NetworkServer.Spawn(toy.gameObject);
                NetId = toy.netId;
                toy.OnInteracted += HandleInteracted;
                toy.OnSearching += HandleSearching;
                toy.OnSearched += HandleSearched;
                toy.OnSearchAborted += HandleSearchAborted;
                InteractionCache[toy] = this;
                schematic.SpawnedServerObjects.Add(this);
                ObjectHandler.OnServerObjectSpawned(new(this));
                SpawnedObjects.Add(this);
            }

            /// <inheritdoc/>
            public override void DestroyObject(SchematicData schematic)
            {
                if (Base != null)
                {
                    InteractionCache.Remove(Base);
                    Base.OnInteracted -= HandleInteracted;
                    Base.OnSearching -= HandleSearching;
                    Base.OnSearched -= HandleSearched;
                    Base.OnSearchAborted -= HandleSearchAborted;
                }
                
                base.DestroyObject(schematic);
            }

            private void HandleInteracted(ReferenceHub hub) =>
                OnInteracted?.Invoke(this, Player.Get(hub));

            private void HandleSearching(ReferenceHub hub) =>
                OnSearching?.Invoke(this, Player.Get(hub));

            private void HandleSearched(ReferenceHub hub) =>
                OnSearched?.Invoke(this, Player.Get(hub));

            private void HandleSearchAborted(ReferenceHub hub) =>
                OnSearchAborted?.Invoke(this, Player.Get(hub));

            public static bool TryGetInteractionObject(InvisibleInteractableToy toy, out Server interactionobj) =>
                InteractionCache.TryGetValue(toy, out interactionobj!);

            public void DrawLines() => 
                DrawableLines.GenerateBounds(Base._collider.bounds);
        }
    }
}