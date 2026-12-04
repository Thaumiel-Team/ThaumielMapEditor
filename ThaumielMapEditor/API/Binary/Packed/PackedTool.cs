// -----------------------------------------------------------------------
// <copyright file="PackedTool.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using MessagePack;

namespace ThaumielMapEditor.API.Binary
{
    [MessagePackObject]
    public sealed class PackedTool
    {
        [Key(0)]
        public string ToolName { get; set; } = string.Empty;

        [Key(1)]
        public Dictionary<string, object?> Properties { get; set; } = [];
    }
}