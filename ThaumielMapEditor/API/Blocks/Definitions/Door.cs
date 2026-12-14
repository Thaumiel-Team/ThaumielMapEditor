// -----------------------------------------------------------------------
// <copyright file="Door.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using MapGeneration.RoomConnectors;
using MEC;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using ThaumielMapEditor.Events.EventArgs.Handlers;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Door")]
    public sealed class Door : ServerDefinition<Door.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Door";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Door;

        [GitBookPage("Blocks/Definitions/Door/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// Returns the <see cref="DoorVariant"/> prefab that matches the given <see cref="DoorType"/>.
            /// </summary>
            /// <param name="type">The door type to look up.</param>
            /// <returns>The matching prefab or <see langword="null"/> when it is not registered.</returns>
            public DoorVariant? GetDoorFromType(DoorType type) =>
                PrefabHelper.Doors.TryGetValue(type, out DoorVariant door) ? door : null;

            /// <summary>
            /// Reference to the underlying game <see cref="DoorVariant"/> object.
            /// </summary>
            [YamlIgnore]
            public DoorVariant? Base { get; internal set; }

            /// <summary>
            /// The visual and functional type of this door.
            /// </summary>
            [YamlMember(Alias = "DoorType")]
            [BinaryProperty(Name = "DoorType")]
            [ToolGunSetting("Door Type", Key = "Type")]
            public DoorType DoorType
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

            /// <summary>
            /// The keycard permission flags required to interact with this door.
            /// </summary>
            [YamlMember(Alias = "Permissions")]
            [BinaryProperty(Name = "Permissions")]
            [ToolGunSetting("Permissions")]
            public DoorPermissionFlags Permissions
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    Base?.RequiredPermissions = new(value, RequireAllPermissions, Bypass2176);
                    field = value;
                }
            }

            /// <summary>
            /// If <see langword="true"/>, the player must hold all listed permissions rather than just one.
            /// </summary>
            [YamlMember(Alias = "RequireAllPermissions")]
            [BinaryProperty(Name = "RequireAllPermissions")]
            [ToolGunSetting("Require All Perms", Key = "RequireAllPerms")]
            public bool RequireAllPermissions
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    Base?.RequiredPermissions = new(Permissions, value, Bypass2176);
                    field = value;
                }
            }

            /// <summary>
            /// If <see langword="true"/>, SCP-2176 can bypass this door's permissions.
            /// </summary>
            [YamlMember(Alias = "Bypass2176")]
            [BinaryProperty(Name = "Bypass2176")]
            [ToolGunSetting("Bypass 2176", Key = "Bypass2176")]
            public bool Bypass2176
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    Base?.RequiredPermissions = new(Permissions, RequireAllPermissions, value);
                    field = value;
                }
            }

            /// <summary>
            /// The maximum health of this door. Only applies to doors that extend <see cref="BreakableDoor"/>.
            /// Ignored for non-breakable door types.
            /// </summary>
            [YamlMember(Alias = "MaxHealth")]
            [BinaryProperty(Name = "MaxHealth")]
            [ToolGunSetting("Max Health", Min = 0f, Max = 10000f)]
            public float MaxHealth
            {
                get;
                set
                {
                    if (field == value || Base == null || Base is not BreakableDoor breakable)
                        return;

                    breakable.MaxHealth = value;
                    field = value;
                }
            }

            /// <summary>
            /// The current remaining health of this door. Only applies to doors that extend <see cref="BreakableDoor"/>.
            /// Ignored for non-breakable door types.
            /// </summary>
            [YamlMember(Alias = "Health")]
            [BinaryProperty(Name = "Health")]
            [ToolGunSetting("Health", Min = 0f, Max = 10000f)]
            public float Health
            {
                get;
                set
                {
                    if (field == value || Base == null || Base is not BreakableDoor breakable)
                        return;

                    breakable.RemainingHealth = value;
                    field = value;
                }
            }

            /// <summary>
            /// Whether the door is currently open.
            /// </summary>
            [YamlMember(Alias = "IsOpen")]
            [BinaryProperty(Name = "IsOpen")]
            [ToolGunSetting("Open", Key = "Open")]
            [BlockyBlock(
                "door_is_open",
                GetName = "door_is_open",
                GenerateSet = false,
                UnityTooltip = "Returns true if the door is currently open.",
                UnityExplanation = "Checks the live state. Use it to avoid re-opening an open door.",
                UnityMessage = "Is Door Open: %1")
            ]
            public bool IsOpen
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    Base?.NetworkTargetState = value;
                    field = value;
                }
            }

            /// <summary>
            /// Whether the door is locked via admin command.
            /// </summary>
            [YamlMember(Alias = "IsLocked")]
            [BinaryProperty(Name = "IsLocked")]
            [ToolGunSetting("Locked", Key = "Locked")]
            public bool IsLocked
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    Base?.ServerChangeLock(DoorLockReason.SpecialDoorFeature, value);
                    field = value;
                }
            }

            /// <summary>
            /// Opens the door.
            /// </summary>
            [BlockyBlock(
                "door_open",
                UnityTooltip = "Opens this door.",
                UnityExplanation = "Starts the opening animation and lets players pass.\nDoes nothing when the door is locked.",
                UnityMessage = "Open Door: %1")
            ]
            public void Open() => IsOpen = true;

            /// <summary>
            /// Closes the door.
            /// </summary>
            [BlockyBlock(
                "door_close",
                UnityTooltip = "Closes this door.",
                UnityExplanation = "Starts the closing animation and blocks passage again.",
                UnityMessage = "Close Door: %1")
            ]
            public void Close() => IsOpen = false;

            /// <summary>
            /// Locks the door.
            /// </summary>
            [BlockyBlock(
                "door_lock",
                UnityTooltip = "Locks this door, preventing it from being opened.",
                UnityExplanation = "Open attempts fail until Unlock runs.\nPlayers already inside are unaffected.",
                UnityMessage = "Lock Door: %1")
            ]
            public void Lock() => IsLocked = true;

            /// <summary>
            /// Unlocks the door.
            /// </summary>
            [BlockyBlock(
                "door_unlock",
                UnityTooltip = "Unlocks this door, allowing it to be opened.",
                UnityExplanation = "Removes the lock so the door can be opened again.",
                UnityMessage = "Unlock Door: %1")
            ]
            public void Unlock() => IsLocked = false;

            /// <summary>
            /// Sets the keycard permission flags.
            /// </summary>
            /// <param name="perms">The permission flags to apply.</param>
            [BlockyBlock(
                "door_set_permissions",
                UnityTooltip = "Set the keycard permission flags required to interact with this door.",
                UnityExplanation = "Replaces the door access list with perms. Combine flag blocks to require several keycards.",
                UnityMessage = "Set Permissions of Door: %1 → %2",
                UnityArgs = "perms=Dropdown:Assets.Scripts.Enums.DoorPermissionFlags")
            ]
            public void SetPermissions(DoorPermissionFlags perms) => Permissions = perms;

            /// <summary>
            /// Gets whether the door is currently closed.
            /// </summary>
            [BlockyBlock(
                "door_is_closed",
                UnityTooltip = "Returns true if the door is currently closed (not open).",
                UnityExplanation = "True whenever the door is not open.\nPair with Is Opening to detect the moving state.",
                UnityMessage = "Is Door Closed: %1")
            ]
            public bool IsClosed() => !IsOpen;

            /// <summary>
            /// Gets whether the door is currently moving.
            /// </summary>
            [BlockyBlock(
                "door_is_opening",
                UnityTooltip = "Returns true while the door is animating between open and closed (opening or closing).",
                UnityExplanation = "True during the whole animation in either direction.\nUse it to wait until movement finishes.",
                UnityMessage = "Is Door Opening: %1")
            ]
            public bool IsOpening() => Base != null && Base.GetExactState() is > 0f and < 1f;

            public override ObjectType ObjectType { get; set; } = ObjectType.Door;

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (!PrefabHelper.Doors.TryGetValue(DoorType, out var door))
                {
                    LogManager.Warn($"Failed to get DoorVariant from {schematic.FileName}, DoorType: {DoorType}");
                    return;
                }
                
                DoorVariant doorPrefab = UnityEngine.Object.Instantiate(door);
                NetworkServer.UnSpawn(doorPrefab.gameObject);

                if (doorPrefab.TryGetComponent<WallableSmallNodeRoomConnector>(out var con) && DoorType == DoorType.Hcz)
                    con.Network_syncBitmask = 3;

                if (doorPrefab.TryGetComponent(out DoorRandomInitialStateExtension doorRandomInitialStateExtension))
                    UnityEngine.Object.Destroy(doorRandomInitialStateExtension);

                Object = doorPrefab.gameObject;
                Base = doorPrefab;
                SetWorldTransform(schematic);
                doorPrefab.transform.SetPositionAndRotation(Position, Rotation);
                Base.transform.localScale = Scale;
                ApplyProperties(doorPrefab);
                NetworkServer.Spawn(Object);
                NetId = doorPrefab.netId;
                base.SpawnObject(schematic, serializable);
            }

            public void SpawnObject(SchematicData schematic)
            {
                if (!PrefabHelper.Doors.TryGetValue(DoorType, out var door))
                {
                    LogManager.Warn($"Failed to get DoorVariant from {schematic.FileName}, DoorType: {DoorType}");
                    return;
                }

                DoorVariant doorPrefab = UnityEngine.Object.Instantiate(door);
                NetworkServer.UnSpawn(doorPrefab.gameObject);

                if (doorPrefab.TryGetComponent<WallableSmallNodeRoomConnector>(out var con) && DoorType == DoorType.Hcz)
                    con.Network_syncBitmask = 3;

                if (doorPrefab.TryGetComponent(out DoorRandomInitialStateExtension doorRandomInitialStateExtension))
                    UnityEngine.Object.Destroy(doorRandomInitialStateExtension);

                Object = doorPrefab.gameObject;
                Base = doorPrefab;
                SetWorldTransform(schematic);
                doorPrefab.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                ApplyProperties(doorPrefab);
                NetworkServer.Spawn(Object);
                NetId = doorPrefab.netId;
                ObjectHandler.OnServerObjectSpawned(new(this));
                SpawnedObjects.Add(this);
                schematic.SpawnedServerObjects.Add(this);
            }

            private void SpawnObject()
            {
                if (!PrefabHelper.Doors.TryGetValue(DoorType, out var door))
                {
                    LogManager.Warn($"Failed to get DoorVariant, DoorType: {DoorType}");
                    return;
                }

                DoorVariant doorPrefab = UnityEngine.Object.Instantiate(door);
                NetworkServer.UnSpawn(doorPrefab.gameObject);

                if (doorPrefab.TryGetComponent<WallableSmallNodeRoomConnector>(out var con) && DoorType == DoorType.Hcz)
                    con.Network_syncBitmask = 3;

                if (doorPrefab.TryGetComponent(out DoorRandomInitialStateExtension doorRandomInitialStateExtension))
                    UnityEngine.Object.Destroy(doorRandomInitialStateExtension);

                Object = doorPrefab.gameObject;
                Base = doorPrefab;
                Base.gameObject.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                ApplyProperties(Base);
                NetworkServer.Spawn(Object);
                NetId = doorPrefab.netId;
            }

            /// <summary>
            /// Applies all current property values to the given door prefab.
            /// </summary>
            /// <param name="door">The <see cref="DoorVariant"/> to apply properties to.</param>
            public void ApplyProperties(DoorVariant door)
            {
                if (door is BreakableDoor breakable)
                {
                    breakable.MaxHealth = MaxHealth;
                    breakable.RemainingHealth = Health;
                }
                
                door.NetworkTargetState = IsOpen;
                door.ServerChangeLock(DoorLockReason.SpecialDoorFeature, IsLocked);
                door.RequiredPermissions = new(Permissions, RequireAllPermissions, Bypass2176);
                Timing.CallDelayed(Timing.WaitForOneFrame, () =>
                {
                    IsOpen = !IsOpen;
                    Timing.CallDelayed(Timing.WaitForOneFrame, () =>
                    {
                        IsOpen = !IsOpen;
                    });
                });
            }
        }
    }
}