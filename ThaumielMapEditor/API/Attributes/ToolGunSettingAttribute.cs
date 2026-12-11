// -----------------------------------------------------------------------
// <copyright file="ToolGunSettingAttribute.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;

namespace ThaumielMapEditor.API.Attributes
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
    public sealed class ToolGunSettingAttribute : Attribute
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ToolGunSettingAttribute"/> class.
        /// </summary>
        /// <param name="label">The label shown in the setting.</param>
        public ToolGunSettingAttribute(string label) => Label = label;

        /// <summary>
        /// Gets the label shown in the setting.
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// Gets or sets the prefix used for the generated class and config entry.
        /// </summary>
        public string? Group { get; set; }

        /// <summary>
        /// Gets or sets the header name used by the generated setting.
        /// </summary>
        public string? Header { get; set; }

        /// <summary>
        /// Gets or sets the identifier used for the generated class and config entry.
        /// Defaults to the property name.
        /// </summary>
        public string? Key { get; set; }

        /// <summary>
        /// Gets or sets the enum flag driven by the generated toggle.
        /// </summary>
        public string? Flag { get; set; }

        /// <summary>
        /// Gets or sets a statement that runs after the property is updated.
        /// </summary>
        public string? AfterUpdate { get; set; }

        /// <summary>
        /// Gets or sets the minimum slider value.
        /// </summary>
        public float Min { get; set; }

        /// <summary>
        /// Gets or sets the maximum slider value.
        /// </summary>
        public float Max { get; set; }

        /// <summary>
        /// Gets or sets the maximum display length of a text setting.
        /// </summary>
        public int MaxLength { get; set; } = 128;
    }
}
