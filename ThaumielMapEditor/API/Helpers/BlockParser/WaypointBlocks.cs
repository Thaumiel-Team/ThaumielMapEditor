// -----------------------------------------------------------------------
// <copyright file="WaypointBlocks.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using ThaumielMapEditor.API.Blocks.Definitions;
using ThaumielMapEditor.API.Data;

namespace ThaumielMapEditor.API.Helpers.BlockParser
{
    public class WaypointCreateBlock : BlockBase
    {
        public string Name { get; set; } = string.Empty;

        public override object? ReturnExecute() => ReturnExecute(Executor!.Schematic);

        public override object? ReturnExecute(SchematicData schematic)
        {
            Waypoint.Server server = new();
            server.SpawnObject(schematic);
            LogManager.Debug($"Created Waypoint '{Name}'.");
            return server;
        }
    }

    public class WaypointGetPropertyBlock : BlockBase
    {
        public string Property { get; set; } = string.Empty;

        public override object? ReturnExecute()
            => GetProperty(ResolveTarget());

        public override object? ReturnExecute(object obj)
            => GetProperty(ResolveTarget(obj));

        private object GetProperty(object? obj)
        {
            if (obj is not Waypoint.Server server)
            {
                LogManager.Warn("obj is not a Waypoint.Server.");
                return null!;
            }

            return Property switch
            {
                "Position" => server.Position,
                "Rotation" => server.Rotation,
                "Scale" => server.Scale,
                "Base" => server.Base!,
                "VisualizeBounds" => server.VisualizeBounds,
                "Priority" => server.Priority,
                "BoundsSize" => server.BoundsSize,
                "WaypointId" => server.WaypointId,
                _ => LogUnknownProperty(Property)
            };
        }

        private static object LogUnknownProperty(string property)
        {
            LogManager.Warn($"Unknown property '{property}'.");
            return null!;
        }
    }
}