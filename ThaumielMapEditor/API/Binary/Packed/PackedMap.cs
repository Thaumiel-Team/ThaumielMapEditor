// -----------------------------------------------------------------------
// <copyright file="PackedMap.cs" company="Thaumiel Team">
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
    public sealed class PackedMap
    {
        [Key(0)]
        public string FileName { get; set; } = string.Empty;

        [Key(1)]
        public Guid Id { get; set; }

        [Key(2)]
        public string Room { get; set; } = string.Empty;

        [Key(3)]
        public Vector3 LocalPosition { get; set; }

        [Key(4)]
        public List<PackedMapSchematic> Schematics { get; set; } = [];
    }
}