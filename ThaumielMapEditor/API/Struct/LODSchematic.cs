// -----------------------------------------------------------------------
// <copyright file="LODSchematic.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using ThaumielMapEditor.API.Data;

namespace ThaumielMapEditor.API.Struct
{
    public struct LODSchematic
    {
        public LODSchematic(string name, Vector3 bounds, int idx)
        {
            Name = name;
            Schematic = null;
            Bounds = bounds;
            Index = idx;
        }

        public LODSchematic(SchematicData schm, Vector3 bounds, int idx) : this(schm?.FileName ?? string.Empty, bounds, idx)
        {
            Schematic = schm;
        }

        /// <summary>
        /// Gets the name of the schematic this entry refers to.
        /// </summary>
        public string Name { get; private set; }
        public SchematicData? Schematic { get; private set; }
        public Vector3 Bounds { get; set; }
        public int Index { get; set; }
    }
}