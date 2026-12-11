// -----------------------------------------------------------------------
// <copyright file="TriangleLod.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Components;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Serialization;
using ThaumielMapEditor.API.Struct;
using UnityEngine;

namespace ThaumielMapEditor.API.Helpers
{
    public class TriangleLod
    {
        private static readonly HashSet<SchematicData> LodSchematics = [];

        /// <summary>
        /// Gets the LOD schematics spawned for each schematic that owns LOD entries.
        /// </summary>
        public static Dictionary<SchematicData, List<LODSchematic>> Schematics { get; set; } = [];

        /// <summary>
        /// Gets the trigger zones created for each schematic that owns LOD entries.
        /// </summary>
        public static Dictionary<SchematicData, List<TriangleLODHandler>> Zones { get; set; } = [];

        /// <summary>
        /// Spawns the LOD schematics of the given schematic and hides them from the players outside their zone.
        /// </summary>
        /// <param name="data">The schematic that owns the LOD entries.</param>
        public static void LoadSchematic(SchematicData data)
        {
            if (data == null || data.Primitive == null || data.Primitive.Base == null)
                return;

            if (Schematics.ContainsKey(data) || LodSchematics.Contains(data))
                return;

            List<LODSchematic> entries = ParseSchematic(data);
            if (entries.Count == 0)
                return;

            Transform root = data.Primitive.Base.transform;
            List<LODSchematic> spawned = [];
            List<TriangleLODHandler> zones = [];

            foreach (LODSchematic entry in entries)
            {
                if (entry.Name.Equals(data.FileName, StringComparison.OrdinalIgnoreCase))
                {
                    LogManager.Warn($"Triangle LOD entry of '{data.FileName}' points at itself and was skipped.");
                    continue;
                }

                SerializableSchematic? source = Loader.GetSchematicByName(entry.Name);
                if (source == null)
                {
                    LogManager.Warn($"Triangle LOD schematic '{entry.Name}' was not found for '{data.FileName}'.");
                    continue;
                }

                GameObject holder = new($"{data.FileName}-TriLOD{entry.Index}-ColliderObj");
                holder.transform.SetParent(root, false);

                BoxCollider collider = holder.AddComponent<BoxCollider>();
                collider.size = entry.Bounds;
                collider.isTrigger = true;

                TriangleLODHandler zone = holder.AddComponent<TriangleLODHandler>();

                SchematicData lod = Loader.SpawnSchematic(source, data.Position, data.Rotation, data.Scale, _ => ApplyInitialState(data, zone));
                if (lod.Primitive == null)
                {
                    LogManager.Warn($"Triangle LOD schematic '{entry.Name}' failed to spawn for '{data.FileName}'.");
                    UnityEngine.Object.Destroy(holder);
                    continue;
                }

                LodSchematics.Add(lod);
                zone.Init(new LODSchematic(lod, entry.Bounds, entry.Index), data);
                spawned.Add(zone.Schematic);
                zones.Add(zone);
            }

            if (spawned.Count == 0)
                return;

            Schematics[data] = spawned;
            Zones[data] = zones;

            foreach (TriangleLODHandler handler in zones)
                handler.SetRelatives(zones);

            LogManager.Debug($"Queued {spawned.Count} triangle LOD schematic(s) for '{data.FileName}'.");
        }

        /// <summary>
        /// Applies the initial zone state once the matching LOD schematic finished spawning.
        /// </summary>
        /// <param name="data">The schematic that owns the zone.</param>
        /// <param name="zone">The zone to initialize.</param>
        private static void ApplyInitialState(SchematicData data, TriangleLODHandler zone)
        {
            if (zone == null)
                return;

            if (!Zones.TryGetValue(data, out List<TriangleLODHandler>? zones) || !zones.Contains(zone))
                return;

            zone.ApplyInitialState();
        }

        /// <summary>
        /// Reapplies the zone state for the given player.
        /// </summary>
        /// <param name="player">The player to refresh.</param>
        public static void Refresh(Player player)
        {
            if (player == null || player.IsDestroyed)
                return;

            foreach (List<TriangleLODHandler> zones in Zones.Values)
            {
                foreach (TriangleLODHandler zone in zones)
                {
                    if (zone == null)
                        continue;

                    if (!zone.Contains(player))
                    {
                        zone.HideSchematic(player, true);
                        continue;
                    }

                    if (zone.ContainedPlayers.Add(player))
                        zone.ShowSchematic(player);
                }
            }
        }

        /// <summary>
        /// Removes the given player from every zone.
        /// </summary>
        /// <param name="player">The player to remove.</param>
        public static void RemovePlayer(Player player)
        {
            if (player == null)
                return;

            foreach (List<TriangleLODHandler> zones in Zones.Values)
            {
                foreach (TriangleLODHandler zone in zones)
                    zone?.Forget(player);
            }
        }

        /// <summary>
        /// Destroys the zones and the spawned LOD schematics of the given schematic.
        /// </summary>
        /// <param name="data">The schematic that owns the LOD entries.</param>
        public static void Destroy(SchematicData data)
        {
            if (data == null)
                return;

            Zones.Remove(data);

            if (Schematics.TryGetValue(data, out List<LODSchematic>? entries))
            {
                Schematics.Remove(data);

                foreach (LODSchematic entry in entries)
                {
                    SchematicData? lod = entry.Schematic;
                    if (lod == null || !lod.IsSpawned)
                        continue;

                    LodSchematics.Remove(lod);
                    Loader.DestroySchematic(lod);
                }
            }

            if (data.Primitive?.Base == null)
                return;

            foreach (TriangleLODHandler zone in data.Primitive.Base.gameObject.GetComponentsInChildren<TriangleLODHandler>(true))
            {
                if (zone == null || zone.gameObject == null)
                    continue;

                UnityEngine.Object.Destroy(zone.gameObject);
            }
        }

        /// <summary>
        /// Clears every tracked triangle LOD schematic.
        /// </summary>
        public static void Clear()
        {
            Schematics.Clear();
            LodSchematics.Clear();
        }

        /// <summary>
        /// Parses the LOD schematics listed in the <c>trilodschm</c> info entry.
        /// </summary>
        /// <param name="data">The schematic that owns the LOD entries.</param>
        /// <returns>The parsed LOD schematics ordered by index.</returns>
        public static List<LODSchematic> ParseSchematic(SchematicData data)
        {
            List<LODSchematic> list = [];
            if (data == null || data.Info == null)
                return list;

            if (!data.Info.TryGetValue("trilodenabled", out string? enabled) || !TryParseBool(enabled, out bool isEnabled) || !isEnabled)
                return list;

            if (!data.Info.TryGetValue("trilodschm", out string? tri) || string.IsNullOrWhiteSpace(tri))
                return list;

            int index = 0;

            foreach (string entry in SplitEntries(tri))
            {
                if (string.IsNullOrWhiteSpace(entry))
                    continue;

                if (!TryParseEntry(entry, out string name, out Vector3 bounds))
                {
                    LogManager.Warn($"Skipped invalid LOD entry '{entry.Trim()}' in schematic '{data.FileName}'.");
                    continue;
                }

                list.Add(new LODSchematic(name, bounds, ++index));
            }

            return list;
        }

        private static IEnumerable<string> SplitEntries(string value)
        {
            int depth = 0;
            int start = 0;

            for (int i = 0; i < value.Length; i++)
            {
                switch (value[i])
                {
                    case '[':
                        depth++;
                        break;

                    case ']':
                        if (depth > 0)
                            depth--;

                        break;

                    case ',' when depth == 0:
                        yield return value.Substring(start, i - start);
                        start = i + 1;
                        break;
                }
            }

            yield return value.Substring(start);
        }

        private static bool TryParseEntry(string entry, out string name, out Vector3 bounds)
        {
            name = string.Empty;
            bounds = default;

            string[] parts = entry.Trim().Trim('[', ']').Split(',');
            if (parts.Length < 4)
                return false;

            string parsedName = parts[0].Trim();
            if (parsedName.Length == 0)
                return false;

            if (!TryParseFloat(parts[1], out float x) || !TryParseFloat(parts[2], out float y) || !TryParseFloat(parts[3], out float z))
                return false;

            name = parsedName;
            bounds = new Vector3(x, y, z);
            return true;
        }

        private static bool TryParseBool(string? value, out bool result)
        {
            if (bool.TryParse(value?.Trim(), out result))
                return true;

            if (TryParseFloat(value ?? string.Empty, out float number))
            {
                result = number != 0f;
                return true;
            }

            result = false;
            return false;
        }

        private static bool TryParseFloat(string value, out float result) =>
            float.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out result);
    }
}