// -----------------------------------------------------------------------
// <copyright file="PackedSchematic.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using MessagePack;

namespace ThaumielMapEditor.API.Binary
{
    [MessagePackObject]
    public sealed class PackedSchematic
    {
        [Key(0)]
        public int RootObjectId { get; set; }

        [Key(1)]
        public string FileName { get; set; } = string.Empty;

        [Key(2)]
        public Quaternion Rotation { get; set; }

        [Key(3)]
        public Vector3 Scale { get; set; }

        [Key(4)]
        public List<PackedObject> Objects { get; set; } = [];

        [Key(5)]
        public List<PackedObject> ServerSideObjects { get; set; } = [];

        [Key(6)]
        public List<PackedLod> Lod { get; set; } = [];

        [Key(7)]
        public Dictionary<string, string> Info { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}