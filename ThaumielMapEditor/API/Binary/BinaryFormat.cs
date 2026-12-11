// -----------------------------------------------------------------------
// <copyright file="BinaryFormat.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using AdminToys;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;

namespace ThaumielMapEditor.API.Binary
{
    internal static class BinaryFormat
    {
        public static PackedSchematic ToPacked(SerializableSchematic schematic)
        {
            PackedSchematic packed = new()
            {
                RootObjectId = schematic.RootObjectId,
                FileName = schematic.FileName ?? string.Empty,
                Rotation = schematic.Rotation,
                Scale = schematic.Scale,
                Info = schematic.Info
            };

            foreach (SerializableObject obj in schematic.Objects)
            {
                if (obj is not null)
                    packed.Objects.Add(ToPacked(obj));
            }

            foreach (SerializableObject obj in schematic.ServerSideObjects)
            {
                if (obj is not null)
                    packed.ServerSideObjects.Add(ToPacked(obj));
            }

            foreach (SerializableLOD lod in schematic.LOD)
            {
                if (lod is null)
                    continue;

                packed.Lod.Add(ToPacked(lod));
            }

            return packed;
        }

        public static PackedObject ToPacked(SerializableObject obj)
        {
            PackedObject packed = new()
            {
                ObjectId = obj.ObjectId,
                ParentId = obj.ParentId,
                Name = obj.Name ?? string.Empty,
                Position = obj.Position,
                Scale = obj.Scale,
                Rotation = obj.Rotation,
                IsStatic = obj.IsStatic,
                MovementSmoothing = obj.MovementSmoothing,
                ObjectType = (int)obj.ObjectType,
                AnimatorName = obj.AnimatorName ?? string.Empty,
            };

            foreach (KeyValuePair<string, object> pair in obj.Values)
                packed.Values[pair.Key] = pair.Value;

            foreach (SerializableTool tool in obj.Tools)
            {
                if (tool is null)
                    continue;

                packed.Tools.Add(ToPacked(tool));
            }

            return packed;
        }

        public static PackedTool ToPacked(SerializableTool tool)
        {
            PackedTool packed = new()
            {
                ToolName = tool.ToolName ?? string.Empty,
            };

            foreach (KeyValuePair<string, object> pair in tool.Properties)
                packed.Properties[pair.Key] = pair.Value;

            return packed;
        }

        public static PackedLod ToPacked(SerializableLOD lod)
        {
            PackedLod packed = new()
            {
                Bounds = lod.Bounds,
            };

            foreach (PrimitiveToyType primitive in lod.Primitives)
                packed.Primitives.Add((int)primitive);

            return packed;
        }

        public static PackedMap ToPacked(SerializableMap map)
        {
            PackedMap packed = new()
            {
                FileName = map.FileName ?? string.Empty,
                Id = map.Id,
                Room = map.Room ?? string.Empty,
                LocalPosition = map.LocalPosition,
            };

            foreach (SerializedMapSchematic schematic in map.Schematics)
            {
                if (schematic is null)
                    continue;

                packed.Schematics.Add(new PackedMapSchematic
                {
                    Position = schematic.Position,
                    SchematicName = schematic.SchematicName ?? string.Empty,
                });
            }

            return packed;
        }

        public static SerializableSchematic FromPacked(PackedSchematic packed)
        {
            SerializableSchematic schematic = new()
            {
                RootObjectId = packed.RootObjectId,
                FileName = packed.FileName ?? string.Empty,
                Rotation = packed.Rotation,
                Scale = packed.Scale,
                Info = packed.Info
            };

            foreach (PackedObject obj in packed.Objects)
            {
                if (obj is not null)
                    schematic.Objects.Add(FromPacked(obj));
            }

            foreach (PackedObject obj in packed.ServerSideObjects)
            {
                if (obj is not null)
                    schematic.ServerSideObjects.Add(FromPacked(obj));
            }

            foreach (PackedLod lod in packed.Lod)
            {
                if (lod is not null)
                    schematic.LOD.Add(FromPacked(lod));
            }

            return schematic;
        }

        public static SerializableObject FromPacked(PackedObject packed)
        {
            SerializableObject obj = new()
            {
                ObjectId = packed.ObjectId,
                ParentId = packed.ParentId,
                Name = packed.Name ?? string.Empty,
                Position = packed.Position,
                Scale = packed.Scale,
                Rotation = packed.Rotation,
                IsStatic = packed.IsStatic,
                MovementSmoothing = ToByte(packed.MovementSmoothing),
                ObjectType = (ObjectType)packed.ObjectType,
                AnimatorName = packed.AnimatorName ?? string.Empty,
            };

            foreach (KeyValuePair<string, object?> pair in packed.Values)
                obj.Values[pair.Key] = pair.Value!;

            foreach (PackedTool tool in packed.Tools)
            {
                if (tool is not null)
                    obj.Tools.Add(FromPacked(tool));
            }

            return obj;
        }

        public static SerializableTool FromPacked(PackedTool packed)
        {
            SerializableTool tool = new()
            {
                ToolName = packed.ToolName ?? string.Empty,
            };

            foreach (KeyValuePair<string, object?> pair in packed.Properties)
                tool.Properties[pair.Key] = pair.Value!;

            return tool;
        }

        public static SerializableLOD FromPacked(PackedLod packed)
        {
            SerializableLOD lod = new()
            {
                Bounds = packed.Bounds,
            };

            foreach (int primitive in packed.Primitives)
                lod.Primitives.Add((PrimitiveToyType)primitive);

            return lod;
        }

        public static SerializableMap FromPacked(PackedMap packed)
        {
            SerializableMap map = new()
            {
                FileName = packed.FileName ?? string.Empty,
                Id = packed.Id,
                Room = packed.Room ?? string.Empty,
                LocalPosition = packed.LocalPosition,
            };

            foreach (PackedMapSchematic schematic in packed.Schematics)
            {
                if (schematic is null)
                    continue;

                map.Schematics.Add(new SerializedMapSchematic
                {
                    Position = schematic.Position,
                    SchematicName = schematic.SchematicName ?? string.Empty,
                });
            }

            return map;
        }

        private static byte ToByte(float value)
        {
            if (value <= 0f)
                return 0;

            if (value >= 255f)
                return byte.MaxValue;

            return (byte)Math.Round(value);
        }
    }
}