// -----------------------------------------------------------------------
// <copyright file="Pickup.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using InventorySystem.Items;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;
using LabPickup = LabApi.Features.Wrappers.Pickup;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Pickup")]
    public sealed class Pickup : ServerDefinition<Pickup.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Pickup";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Pickup;

        [GitBookPage("Blocks/Definitions/Pickup/Server")]
        public sealed class Server : ServerObject
        {
            [YamlIgnore]
            public static List<Server> Instances = [];
        
            [YamlIgnore]
            public uint SpawnAmount { get; set; }

            [YamlIgnore]
            public HashSet<ushort> SpawnedSerials = [];

            public static void Cleanup()
            {
                foreach (Server instance in Instances)
                {
                    instance.SpawnedSerials.Clear();
                }

                Instances.Clear();
            }

            /// <summary>
            /// Whether the <paramref name="item"/> was spawned by a <see cref="Pickup"/> definition.
            /// </summary>
            /// <param name="item">The <see cref="Item"/> to check.</param>
            /// <param name="inst">The <see cref="Pickup"/> instance that spawned this Item.</param>
            /// <returns><see langword="true"/> if it was spawned by a <see cref="Pickup"/> definition.</returns>
            public static bool IsItem(Item item, out Server? inst)
            {
                foreach (Server instance in Instances)
                {
                    if (instance.SpawnedSerials.Contains(item.Serial))
                    {
                        inst = instance;
                        return true;
                    }
                }

                inst = null;
                return false;
            }

            /// <summary>
            /// Whether the <paramref name="pickup"/> was spawned by a <see cref="Pickup"/> definition.
            /// </summary>
            /// <param name="pickup">The <see cref="LabPickup"/> to check.</param>
            /// <param name="inst">The <see cref="Pickup"/> instance that spawned this Pickup.</param>
            /// <returns><see langword="true"/> if it was spawned by a <see cref="Pickup"/> definition.</returns>
            public static bool IsPickup(LabPickup pickup, out Server? inst)
            {
                foreach (Server instance in Instances)
                {
                    if (instance.SpawnedSerials.Contains(pickup.Serial))
                    {
                        inst = instance;
                        return true;
                    }
                }

                inst = null;
                return false;
            }

            [YamlMember(Alias = "ItemToSpawn")]
            [BinaryProperty(Name = "ItemToSpawn")]
            public ItemType ItemToSpawn
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Object == null)
                        return;

                    Respawn();
                }
            }

            [YamlMember(Alias = "SpawnPercentage")]
            [BinaryProperty(Name = "SpawnPercentage")]
            public float SpawnPercentage { get; set; }

            [YamlMember(Alias = "MaxAmount")]
            [BinaryProperty(Name = "MaxAmount")]
            public uint MaxAmount { get; set; }

            [YamlMember(Alias = "IsInfinite")]
            [BinaryProperty(Name = "IsInfinite")]
            public bool IsInfinite { get; set; }

            public override ObjectType ObjectType { get; set; } = ObjectType.Pickup;

            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                SetWorldTransform(schematic);
            
                if (SpawnPercentage < 100f && UnityEngine.Random.Range(0f, 100f) > SpawnPercentage)
                    return;

                SpawnPickup();
                Object = new();
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                SelectionProxyHelper.AddTrigger(Object);
                LogManager.Debug($"Spawned pickup {ItemToSpawn} at {Position}");
                Instances.Add(this);
                base.SpawnObject(schematic, serializable);
            }

            /// <inheritdoc/>
            public override void DestroyObject(SchematicData schematic)
            {
                Instances.Remove(this);
                DestroyLivePickups();
                SelectionProxyHelper.DestroyProxy(this);
                base.DestroyObject(schematic);
            }

            /// <summary>
            /// Respawns this pickup in place with the current <see cref="ItemToSpawn"/>.
            /// </summary>
            public void Respawn()
            {
                DestroyLivePickups();
                SpawnAmount = 0;
                SpawnPickup();
            }

            public void SpawnPickup()
            {
                if (MaxAmount > 0 && SpawnAmount >= MaxAmount)
                    return;

                LabPickup? pickup = LabPickup.Create(ItemToSpawn, Position, Rotation, Scale);
                if (pickup == null)
                {
                    LogManager.Warn($"Failed to create pickup of type {ItemToSpawn}.");
                    return;
                }

                pickup.Spawn();
                SpawnedSerials.Add(pickup.Serial);
                SpawnAmount++;
                NetId = pickup.Base.netId;
            }

            private void DestroyLivePickups()
            {
                if (SpawnedSerials.Count == 0)
                    return;

                foreach (LabPickup pickup in LabPickup.List.ToArray())
                {
                    if (pickup == null || pickup.IsDestroyed)
                        continue;

                    if (!SpawnedSerials.Contains(pickup.Serial))
                        continue;
                        
                    pickup.Destroy();
                }

                SpawnedSerials.Clear();
            }
        }
    }
}