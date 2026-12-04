// -----------------------------------------------------------------------
// <copyright file="PackedLod.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using MessagePack;

namespace ThaumielMapEditor.API.Binary
{
    [MessagePackObject]
    public sealed class PackedLod
    {
        [Key(0)]
        public Vector3 Bounds { get; set; }

        [Key(1)]
        public List<int> Primitives { get; set; } = [];
    }
}