// -----------------------------------------------------------------------
// <copyright file="ItemTypeExtensions.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using InventorySystem.Items;

namespace ThaumielMapEditor.API.Extensions
{
    public static class ItemTypeExtensions
    {
        public static bool IsCustom(this ItemType type)
            => type == ItemType.KeycardCustomManagement || type == ItemType.KeycardCustomMetalCase || type == ItemType.KeycardCustomSite02 || type == ItemType.KeycardCustomTaskForce;
    }
}