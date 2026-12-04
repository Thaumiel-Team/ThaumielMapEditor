// -----------------------------------------------------------------------
// <copyright file="PackedMapSchematic.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using MessagePack;

namespace ThaumielMapEditor.API.Binary
{
    [MessagePackObject]
    public sealed class PackedMapSchematic
    {
        [Key(0)]
        public Vector3 Position { get; set; }

        [Key(1)]
        public string SchematicName { get; set; } = string.Empty;
    }
}