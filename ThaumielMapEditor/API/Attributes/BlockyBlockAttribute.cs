// -----------------------------------------------------------------------
// <copyright file="BlockyBlockAttribute.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;

namespace ThaumielMapEditor.API.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class BlockyBlockAttribute : Attribute
    {
        public BlockyBlockAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; set; } = string.Empty;
    }
}