// -----------------------------------------------------------------------
// <copyright file="Pickup.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Keycards;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Extensions;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;
using YamlDotNet.Serialization;
using GameKeycardItem = InventorySystem.Items.Keycards.KeycardItem;
using GameKeycardPickup = InventorySystem.Items.Keycards.KeycardPickup;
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
        
            [BlockyBlock(
                "pickup_spawn_amount",
                GenerateSet = false,
                UnityTooltip = "The number of items this pickup has spawned.")
            ]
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

            [BlockyBlock(
                "pickup_item",
                UnityTooltip = "The item spawned by this pickup.",
                UnityExplanation = "Changing the item respawns the pickup.")
            ]
            [YamlMember(Alias = "ItemToSpawn")]
            [BinaryProperty(Name = "ItemToSpawn")]
            [ToolGunSetting("Item", AfterUpdate = "PickupPreview.Refresh(target);")]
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

            [BlockyBlock(
                "pickup_spawn_percentage",
                UnityTooltip = "The chance that this pickup spawns.",
                UnityExplanation = "A value from zero to one hundred. One hundred always spawns.")
            ]
            [YamlMember(Alias = "SpawnPercentage")]
            [BinaryProperty(Name = "SpawnPercentage")]
            [ToolGunSetting("Spawn Chance", Min = 0f, Max = 100f)]
            public float SpawnPercentage { get; set; }

            [BlockyBlock(
                "pickup_max_amount",
                UnityTooltip = "The maximum number of items this pickup can spawn.",
                UnityExplanation = "Zero means unlimited.")
            ]
            [YamlMember(Alias = "MaxAmount")]
            [BinaryProperty(Name = "MaxAmount")]
            [ToolGunSetting("Max Amount", Min = 0f, Max = 99f)]
            public uint MaxAmount { get; set; }

            [BlockyBlock(
                "pickup_infinite",
                UnityTooltip = "Whether this pickup spawns without a limit.",
                UnityExplanation = "Infinite pickups ignore the maximum amount.")
            ]
            [YamlMember(Alias = "IsInfinite")]
            [BinaryProperty(Name = "IsInfinite")]
            [ToolGunSetting("Infinite")]
            public bool IsInfinite { get; set; }

            [BlockyBlock(
                "pickup_gravity",
                UnityTooltip = "Whether spawned items are affected by gravity.",
                UnityExplanation = "When disabled the items stay frozen in place.")
            ]
            [YamlMember(Alias = "Gravity")]
            [BinaryProperty(Name = "Gravity")]
            [ToolGunSetting("Gravity")]
            public bool Gravity
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Object == null)
                        return;

                    ApplyGravityToSpawnedPickups();
                }
            }

            private void ApplyGravityToSpawnedPickups()
            {
                foreach (LabPickup pickup in LabPickup.List.ToArray())
                {
                    if (pickup == null || pickup.IsDestroyed)
                        continue;

                    if (!SpawnedSerials.Contains(pickup.Serial))
                        continue;

                    if (Gravity)
                    {
                        pickup.TryUnfreeze();
                        return;
                    }

                    pickup.TryFreeze();
                }
            }

            /// <summary>
            /// Custom keycard values used by the custom keycard item types. Supported keys are ItemName, HolderName, Label, Permissions, BodyColor, PermissionsColor, LabelColor, Serial, Rank and Wear.
            /// </summary>
            public Dictionary<string, object> CustomKeycardPermissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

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
            [BlockyBlock(
                "pickup_respawn",
                UnityTooltip = "Respawns this pickup with its current item.",
                UnityExplanation = "Destroys the live pickups and spawns new ones.")
            ]
            public void Respawn()
            {
                DestroyLivePickups();
                SpawnAmount = 0;
                SpawnPickup();
            }

            [BlockyBlock(
                "pickup_spawn",
                UnityTooltip = "Spawns one pickup item.",
                UnityExplanation = "Creates the configured item at the pickup position.")
            ]
            public void SpawnPickup()
            {
                if (MaxAmount > 0 && SpawnAmount >= MaxAmount)
                    return;

                LabPickup? pickup = CreatePickup();
                if (pickup == null)
                {
                    LogManager.Warn($"Failed to create pickup of type {ItemToSpawn}.");
                    return;
                }

                pickup.Spawn();
                if (!Gravity)
                    pickup.TryFreeze();

                SpawnedSerials.Add(pickup.Serial);
                SpawnAmount++;
                NetId = pickup.Base.netId;
            }

            public LabPickup? CreatePickup()
            {
                if (!ItemToSpawn.IsCustom())
                    return LabPickup.Create(ItemToSpawn, Position, Rotation, Scale, networkSpawn: false);

                return CreateCustomKeycardPickup();
            }

            private LabPickup? CreateCustomKeycardPickup()
            {
                if (!ItemToSpawn.TryGetTemplate<GameKeycardItem>(out var template))
                {
                    LogManager.Warn($"Failed to find the keycard template for {ItemToSpawn}.");
                    return null;
                }

                if (!template.Customizable)
                {
                    LogManager.Warn($"{ItemToSpawn} is not a customizable keycard.");
                    return null;
                }

                if (!TryGetCustomKeycardArguments(template, out object[] arguments))
                    return null;

                int index = 0;
                foreach (DetailBase detail in template.Details)
                {
                    if (detail is not ICustomizableDetail customizable)
                        continue;

                    customizable.SetArguments(new ArraySegment<object>(arguments, index, customizable.CustomizablePropertiesAmount));
                    index += customizable.CustomizablePropertiesAmount;
                }

                LabPickup? pickup = LabPickup.Create(ItemToSpawn, Position, Rotation, Scale, networkSpawn: false);
                if (pickup?.Base is not GameKeycardPickup keycardPickup)
                {
                    LogManager.Warn($"Failed to create a custom keycard pickup for {ItemToSpawn}.");

                    if (pickup != null)
                        UnityEngine.Object.Destroy(pickup.GameObject);

                    return null;
                }

                KeycardDetailSynchronizer.ServerProcessPickup(keycardPickup);
                return pickup;
            }

            private bool TryGetCustomKeycardArguments(GameKeycardItem template, out object[] arguments)
            {
                List<object> values = [];

                if (template.Details == null)
                {
                    arguments = [];
                    return false;
                }

                foreach (DetailBase detail in template.Details)
                {
                    switch (detail)
                    {
                        case CustomItemNameDetail:
                            values.Add(GetCustomString("itemname", ItemToSpawn.ToString()));
                            break;

                        case CustomLabelDetail:
                            values.Add(GetCustomString("label", string.Empty));
                            values.Add(GetCustomColor("labelcolor"));
                            break;

                        case NametagDetail:
                            values.Add(GetCustomString("holdername", string.Empty));
                            break;

                        case CustomPermsDetail:
                            values.Add(GetCustomPermissions());
                            values.Add(GetCustomColor("permissionscolor"));
                            break;

                        case CustomRankDetail:
                            values.Add(GetCustomInt("rank", 0));
                            break;

                        case CustomSerialNumberDetail:
                            values.Add(GetCustomString("serial", "00000000"));
                            break;

                        case CustomTintDetail:
                            values.Add(GetCustomColor("bodycolor", "cardcolor", "keycardcolor"));
                            break;

                        case CustomWearDetail:
                            values.Add((byte)Mathf.Clamp(GetCustomInt("wear", 0), 0, byte.MaxValue));
                            break;

                        case ICustomizableDetail:
                            LogManager.Warn($"Unsupported custom keycard detail {detail.GetType().Name} on {ItemToSpawn}.");
                            arguments = [];
                            return false;

                        default:
                            continue;
                    }
                }

                arguments = values.ToArray();
                return true;
            }

            private string GetCustomString(string key, string fallback)
                => CustomKeycardPermissions.TryGetValue(key, out object? value) && value != null
                    ? value.ToString() ?? fallback : fallback;

            private int GetCustomInt(string key, int fallback)
                => CustomKeycardPermissions.TryConvertValue(key, out int value) ? value : fallback;

            private Color32 GetCustomColor(params string[] keys)
            {
                foreach (string key in keys)
                {
                    if (CustomKeycardPermissions.TryConvertValue(key, out Color color))
                        return color;
                }

                return Color.white;
            }

            private KeycardLevels GetCustomPermissions()
            {
                if (!CustomKeycardPermissions.TryGetValue("permissions", out object? raw) || raw == null)
                    return new KeycardLevels(0, 0, 0);

                if (raw is KeycardLevels levels)
                    return levels;

                if (AsDictionary(raw) is Dictionary<string, object> map)
                {
                    return new KeycardLevels(
                        map.TryConvertValue("containment", out int containment) ? containment : 0,
                        map.TryConvertValue("armory", out int armory) ? armory : 0,
                        map.TryConvertValue("admin", out int admin) ? admin : 0
                    );
                }

                if (raw is string text)
                {
                    string value = text.Trim();

                    if (TryParseKeycardLevels(value, out KeycardLevels parsed))
                        return parsed;

                    if (Enum.TryParse(value.Replace(" ", string.Empty), true, out DoorPermissionFlags flags))
                        return new KeycardLevels(flags);

                    if (int.TryParse(value, out int numeric))
                        return new KeycardLevels((DoorPermissionFlags)numeric);

                    LogManager.Warn($"Unrecognized custom keycard permissions '{text}'.");
                    return new KeycardLevels(0, 0, 0);
                }

                if (raw is DoorPermissionFlags parsedFlags)
                    return new KeycardLevels(parsedFlags);

                try
                {
                    return new KeycardLevels((DoorPermissionFlags)Convert.ToInt32(raw));
                }
                catch
                {
                    LogManager.Warn($"Unrecognized custom keycard permissions '{raw}'.");
                    return new KeycardLevels(0, 0, 0);
                }
            }

            private static bool TryParseKeycardLevels(string value, out KeycardLevels levels)
            {
                string[] parts = value.Split(',');
                if (parts.Length == 3 && int.TryParse(parts[0].Trim(), out int containment) && int.TryParse(parts[1].Trim(), out int armory) && int.TryParse(parts[2].Trim(), out int admin))
                {
                    levels = new KeycardLevels(containment, armory, admin);
                    return true;
                }

                levels = default;
                return false;
            }

            private static Dictionary<string, object>? AsDictionary(object? value)
            {
                if (value is Dictionary<string, object> typed)
                    return typed;

                if (value is not IDictionary<object, object> untyped)
                    return null;

                Dictionary<string, object> result = new(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<object, object> pair in untyped)
                {
                    if (pair.Key == null)
                        continue;

                    result[pair.Key.ToString()!] = pair.Value;
                }

                return result;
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