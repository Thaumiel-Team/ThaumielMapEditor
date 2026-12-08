// -----------------------------------------------------------------------
// <copyright file="Item.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using InventorySystem.Items;

namespace ThaumielMapEditor.API.Components.Tools.Helpers
{
    [Serializable]
    public class GiveItem
    {
        public ItemType Item { get; set; }
        public uint Count { get; set; }
    }

    [Serializable]
    public class RemoveItem
    {
        public ItemType Item { get; set; }
        public uint Count { get; set; }
    }
}