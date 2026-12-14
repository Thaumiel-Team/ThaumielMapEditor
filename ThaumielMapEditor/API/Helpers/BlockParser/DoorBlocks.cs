// -----------------------------------------------------------------------
// <copyright file="DoorBlocks.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Interactables.Interobjects.DoorUtils;
using ThaumielMapEditor.API.Blocks.Definitions;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;

namespace ThaumielMapEditor.API.Helpers.BlockParser
{
    public static class DoorCache
    {
        public static Dictionary<SchematicData, Door.Server> DoorNameCache = [];
    }

    public class DoorGetPropertyBlock : BlockBase
    {
        private enum Properties
        {
            DoorType,
            Permissions,
            IsOpen,
            IsLocked,
            RequireAllPermissions,
            Bypass2176,
            Name,
            Position,
            Rotation,
            Scale,
            ExactState,
        }

        public string Property { get; set; } = string.Empty;

        public override object? ReturnExecute()
        {
            return ResolveTarget() is Door.Server door ? GetProperty(door) : null!;
        }

        public override object? ReturnExecute(object obj)
        {
            if (ResolveTarget(obj) is not Door.Server door)
                return null!;

            if (string.IsNullOrEmpty(Property))
                return null!;

            return GetProperty(door);
        }

        private object GetProperty(Door.Server door)
        {
            return Property switch
            {
                "DoorType" => door.DoorType,
                "Permissions" => door.Permissions,
                "IsOpen" => door.IsOpen,
                "IsLocked" => door.IsLocked,
                "RequireAllPermissions" => door.RequireAllPermissions,
                "Bypass2176" => door.Bypass2176,
                "Name" => door.Name,
                "Position" => door.Position,
                "Rotation" => door.Rotation,
                "Scale" => door.Scale,
                "ExactState" => door.Base != null ? door.Base.GetExactState() : 0f,
                _ => LogUnknownProperty(Property)
            };
        }

        private static object LogUnknownProperty(string property)
        {
            LogManager.Warn($"Unknown property '{property}'.");
            return null!;
        }
    }

    public class FindDoorByNameBlock : BlockBase
    {
        public string Name { get; set; } = string.Empty;

        public override object? ReturnExecute()
        {
            if (!DoorCache.DoorNameCache.TryGetValue(Executor?.Schematic!, out var cache))
            {
                foreach (Door.Server door in Executor?.Schematic.GetServerObject<Door.Server>()!)
                {
                    if (string.Equals(Name, door.Name, StringComparison.InvariantCultureIgnoreCase))
                    {
                        DoorCache.DoorNameCache.Add(Executor?.Schematic!, door);
                        return door;
                    }
                }
            }

            return cache;
        }
    }

    public class CreateDoorBlock : BlockBase
    {
        public DoorType DoorType { get; set; }
        public DoorPermissionFlags DoorPermissionFlags { get; set; }
        public bool IsOpen { get; set; }
        public bool IsLocked { get; set; }
        public bool RequireAllPermissions { get; set; }
        public bool Bypass2176 { get; set; }

        public override object? ReturnExecute()
        {
            Door.Server door = new()
            {
                DoorType = DoorType,
                Permissions = DoorPermissionFlags,
                IsOpen = IsOpen,
                IsLocked = IsLocked,
                RequireAllPermissions = RequireAllPermissions,
                Bypass2176 = Bypass2176
            };

            door.SpawnObject(Executor!.Schematic);
            return door;
        }
    }

}