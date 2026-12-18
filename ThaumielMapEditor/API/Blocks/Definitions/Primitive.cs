// -----------------------------------------------------------------------
// <copyright file="Primitive.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using AdminToys;
using LabApi.Features.Wrappers;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Components;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Interfaces;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;
using YamlDotNet.Serialization;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Primitive")]
    public class Primitive : ObjectDefinition<Primitive>
    {
        /// <summary>
        /// Gets or sets the material color.
        /// </summary>
        [YamlMember(Alias = "Color")]
        public Color Color { get; set; } = Color.white;

        /// <summary>
        /// Gets or sets the primitive shape.
        /// </summary>
        [YamlMember(Alias = "PrimitiveType")]
        public PrimitiveToyType PrimitiveType { get; set; } = PrimitiveToyType.Cube;

        /// <summary>
        /// Gets or sets the primitive flags.
        /// </summary>
        [YamlMember(Alias = "PrimitiveFlags")]
        public PrimitiveFlags PrimitiveFlags { get; set; } = PrimitiveFlags.None;

        /// <inheritdoc/>
        public override string Name => "Primitive";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Primitive;

        /// <summary>
        /// Gets a value indicating whether the server representation should apply the object's transform.
        /// </summary>
        protected virtual bool ApplyServerTransform => true;

        /// <inheritdoc/>
        public override ServerObject? ServerObject(ObjectBase data)
            => new Server(data, this);

        /// <inheritdoc/>
        public override ClientObject? ClientObject(ObjectBase data)
        {
            if (PrefabHelper.PrimitiveObject?.netIdentity == null)
            {
                LogManager.Warn($"Skipping primitive '{data.Name}': Primitive prefab not registered.");
                return null;
            }

            return new Client(data, this)
            {
                AssetId = PrefabHelper.PrimitiveObject.netIdentity.assetId,
            };
        }

        [GitBookPage("Blocks/Definitions/Primitive/Server")]
        public class Server : ServerObject, IBlockTarget
        {
            private readonly Primitive definition;

            /// <summary>
            /// Initializes a new instance of the <see cref="Server"/> class.
            /// </summary>
            /// <param name="data">The shared object state.</param>
            /// <param name="definition">The definition that owns the serialized values.</param>
            public Server(ObjectBase data, Primitive definition)
            {
                CopyStateFrom(data);
                this.definition = definition;
            }

            /// <summary>
            /// Gets the underlying <see cref="PrimitiveObjectToy"/>.
            /// </summary>
            public PrimitiveObjectToy? Base { get; private set; }

            /// <summary>
            /// Gets or sets the material color.
            /// </summary>
            [ToolGunSetting("Color")]
            public Color Color
            {
                get => definition.Color;
                set
                {
                    definition.Color = value;
                    Base?.MaterialColor = value;
                }
            }

            /// <summary>
            /// Gets or sets the primitive shape.
            /// </summary>
            [Obsolete("Use PrimitiveToyType instead.")]
            public PrimitiveType PrimitiveType
            {
                get => (PrimitiveType)PrimitiveToyType;
                set => PrimitiveToyType = (PrimitiveToyType)value;
            }

            /// <summary>
            /// Gets or sets the primitive shape.
            /// </summary>
            [YamlMember(Alias = "PrimitiveType")]
            [BinaryProperty(Name = "PrimitiveType")]
            [ToolGunSetting("Primitive Type", Key = "Type")]
            public PrimitiveToyType PrimitiveToyType
            {
                get => definition.PrimitiveType;
                set
                {
                    definition.PrimitiveType = value;
                    Base?.PrimitiveType = value;
                }
            }

            /// <summary>
            /// Gets or sets the primitive flags.
            /// </summary>
            [ToolGunSetting("Visible", Key = "Visible", Flag = "Visible")]
            [ToolGunSetting("Collidable", Key = "Collidable", Flag = "Collidable")]
            public PrimitiveFlags PrimitiveFlags
            {
                get => definition.PrimitiveFlags;
                set
                {
                    definition.PrimitiveFlags = value;
                    Base?.PrimitiveFlags = value;
                }
            }

            /// <inheritdoc/>
            public void SetPosition(float x, float y, float z) => Position = new Vector3(x, y, z);

            /// <inheritdoc/>
            public void SetRotation(float x, float y, float z) => Rotation = Quaternion.Euler(new Vector3(x, y, z));

            /// <inheritdoc/>
            public void SetScale(float x, float y, float z) => Scale = new Vector3(x, y, z);

            /// <inheritdoc/>
            public void SetColor(float r, float g, float b, float a) => Color = new Color(r, g, b, a);

            /// <inheritdoc/>
            public void SetPrimitiveType(string primitiveType)
            {
                if (Enum.TryParse(primitiveType, out PrimitiveToyType value))
                {
                    PrimitiveToyType = value;
                }
                else
                    LogManager.Warn($"Failed to parse PrimitiveToyType from '{primitiveType}'.");
            }

            /// <inheritdoc/>
            public void SetPrimitiveFlags(string primitiveFlags)
            {
                if (Enum.TryParse(primitiveFlags, out PrimitiveFlags flags))
                {
                    PrimitiveFlags = flags;
                }
                else
                    LogManager.Warn($"Failed to parse PrimitiveFlags from '{primitiveFlags}'.");
            }

            /// <inheritdoc/>
            public void SetStatic(bool isStatic) => IsStatic = isStatic;

            /// <inheritdoc/>
            public void SetMovementSmoothing(byte movementSmoothing) => MovementSmoothing = movementSmoothing;

            /// <inheritdoc/>
            public override bool ParentToSpawnTransform => true;

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                PrimitiveObjectToy? primitive = UnityEngine.Object.Instantiate(PrefabHelper.PrimitiveObject);
                if (primitive == null)
                    return;

                NetworkServer.UnSpawn(primitive.gameObject);
                Base = primitive;
                Object = primitive.gameObject;
                primitive.PrimitiveFlags = PrimitiveFlags;
                primitive.PrimitiveType = PrimitiveToyType;
                primitive.MaterialColor = Color;
                primitive.gameObject.transform.position = ApplyTransform ? Position : Vector3.zero;
                primitive.gameObject.transform.rotation = ApplyTransform ? Rotation : Quaternion.identity;
                primitive.gameObject.transform.localScale = ApplyTransform ? Scale : Vector3.one;
                NetworkServer.Spawn(primitive.gameObject);
                NetId = primitive.netId;
                base.SpawnObject(schematic, serializable);
            }

            /// <summary>
            /// Spawns this primitive without a serialized source, used by block scripts.
            /// </summary>
            /// <param name="schematic">The schematic this primitive belongs to.</param>
            public void SpawnObject(SchematicData schematic)
            {
                PrimitiveObjectToy? primitive = UnityEngine.Object.Instantiate(PrefabHelper.PrimitiveObject);
                if (primitive == null)
                    return;

                NetworkServer.UnSpawn(primitive.gameObject);
                Base = primitive;
                Object = primitive.gameObject;
                primitive.PrimitiveFlags = PrimitiveFlags;
                primitive.PrimitiveType = PrimitiveToyType;
                primitive.MaterialColor = Color;
                primitive.gameObject.transform.position = Position;
                primitive.gameObject.transform.rotation = Rotation;
                primitive.gameObject.transform.localScale = Scale;
                NetworkServer.Spawn(primitive.gameObject);
                NetId = primitive.netId;
            }

            private bool ApplyTransform => definition.ApplyServerTransform;
        }

        [GitBookPage("Blocks/Definitions/Primitive/Client")]
        public class Client : ClientObject, IBlockTarget
        {
            private readonly Primitive definition;

            /// <summary>
            /// Initializes a new instance of the <see cref="Client"/> class.
            /// </summary>
            /// <param name="data">The shared object state.</param>
            /// <param name="definition">The definition that owns the serialized values.</param>
            public Client(ObjectBase data, Primitive definition)
            {
                CopyStateFrom(data);
                this.definition = definition;
            }

            /// <summary>
            /// Gets or sets the server side collider used for this primitive.
            /// </summary>
            public MeshCollider? ServerCollider { get; set; }

            /// <summary>
            /// Gets or sets the material color.
            /// </summary>
            public Color Color
            {
                get => definition.Color;
                set
                {
                    if (definition.Color == value)
                        return;

                    definition.Color = value;
                    MarkSyncNeeded(SyncFlags.Color);
                }
            }

            /// <summary>
            /// Gets or sets the primitive shape.
            /// </summary>
            [Obsolete("Use PrimitiveToyType instead.")]
            public PrimitiveType PrimitiveType
            {
                get => (PrimitiveType)PrimitiveToyType;
                set => PrimitiveToyType = (PrimitiveToyType)value;
            }

            /// <summary>
            /// Gets or sets the primitive shape.
            /// </summary>
            [YamlMember(Alias = "PrimitiveType")]
            [BinaryProperty(Name = "PrimitiveType")]
            public PrimitiveToyType PrimitiveToyType
            {
                get => definition.PrimitiveType;
                set
                {
                    if (definition.PrimitiveType == value)
                        return;

                    definition.PrimitiveType = value;
                    MarkSyncNeeded(SyncFlags.PrimitiveType);
                }
            }

            /// <summary>
            /// Gets or sets the primitive flags.
            /// </summary>
            public PrimitiveFlags PrimitiveFlags
            {
                get => definition.PrimitiveFlags;
                set
                {
                    if (definition.PrimitiveFlags == value)
                        return;

                    definition.PrimitiveFlags = value;
                    MarkSyncNeeded(SyncFlags.PrimitiveFlags);
                }
            }

            /// <inheritdoc/>
            public void SetPosition(float x, float y, float z) => Position = new Vector3(x, y, z);

            /// <inheritdoc/>
            public void SetRotation(float x, float y, float z) => Rotation = Quaternion.Euler(new Vector3(x, y, z));

            /// <inheritdoc/>
            public void SetScale(float x, float y, float z) => Scale = new Vector3(x, y, z);

            /// <inheritdoc/>
            public void SetColor(float r, float g, float b, float a) => Color = new Color(r, g, b, a);

            /// <inheritdoc/>
            public void SetPrimitiveType(string primitiveType)
            {
                if (Enum.TryParse(primitiveType, out PrimitiveToyType value))
                {
                    PrimitiveToyType = value;
                }
                else
                    LogManager.Warn($"Failed to parse PrimitiveToyType from '{primitiveType}'.");
            }

            /// <inheritdoc/>
            public void SetPrimitiveFlags(string primitiveFlags)
            {
                if (Enum.TryParse(primitiveFlags, out PrimitiveFlags flags))
                {
                    PrimitiveFlags = flags;
                }
                else
                    LogManager.Warn($"Failed to parse PrimitiveFlags from '{primitiveFlags}'.");
            }

            /// <inheritdoc/>
            public void SetStatic(bool isStatic) => IsStatic = isStatic;

            /// <inheritdoc/>
            public void SetMovementSmoothing(byte movementSmoothing) => MovementSmoothing = movementSmoothing;

            /// <inheritdoc/>
            public override ObjectType ObjectType => ObjectType.Primitive;

            /// <inheritdoc/>
            public override bool ShouldSpawnFor(Player player, LODZone[] zones)
            {
                if (zones.Length == 0)
                    return true;

                foreach (LODZone zone in zones)
                {
                    if (zone == null || zone.Collider == null || !zone.PrimitivestoUnload.Contains(PrimitiveToyType))
                        continue;

                    if (zone.Collider.bounds.Contains(player.Position))
                        return true;
                }

                return false;
            }

            /// <inheritdoc/>
            public override void OnAddedToSchematic(SchematicData schematic)
                => ColliderHelper.CreateCollisionMesh(this);

            /// <inheritdoc/>
            protected override void WriteSyncVars(NetworkWriter payloadWriter)
            {
                base.WriteSyncVars(payloadWriter);
                payloadWriter.WriteInt((int)PrimitiveToyType);
                payloadWriter.WriteColor(Color);
                payloadWriter.WriteByte((byte)PrimitiveFlags);
            }

            /// <inheritdoc/>
            protected override ulong GetDerivedDirtyBits(SyncFlags flags)
            {
                ulong mask = 0UL;
                if (flags.HasFlagFast(SyncFlags.PrimitiveType))
                    mask |= 0x20UL;

                if (flags.HasFlagFast(SyncFlags.Color))
                    mask |= 0x40UL;

                if (flags.HasFlagFast(SyncFlags.PrimitiveFlags))
                    mask |= 0x80UL;

                return mask;
            }

            /// <inheritdoc/>
            protected override void WriteDerivedSyncVars(NetworkWriter writer, SyncFlags flags)
            {
                if (flags.HasFlagFast(SyncFlags.PrimitiveType))
                    writer.WriteInt((int)PrimitiveToyType);

                if (flags.HasFlagFast(SyncFlags.Color))
                    writer.WriteColor(Color);

                if (flags.HasFlagFast(SyncFlags.PrimitiveFlags))
                    writer.WriteByte((byte)PrimitiveFlags);
            }
        }
    }
}