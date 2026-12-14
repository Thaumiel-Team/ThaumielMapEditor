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
        public BlockyBlockAttribute(string name) => Name = name;

        /// <summary>
        /// Gets or sets the base block name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the getter block name. Defaults to the base name plus <c>_get</c>.
        /// </summary>
        public string? GetName { get; set; }

        /// <summary>
        /// Gets or sets the setter block name. Defaults to the base name plus <c>_set</c>.
        /// </summary>
        public string? SetName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a getter block is generated.
        /// </summary>
        public bool GenerateGet { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether a setter block is generated.
        /// </summary>
        public bool GenerateSet { get; set; } = true;

        /// <summary>
        /// Gets or sets the object key the block targets. Defaults to the declaring type name.
        /// </summary>
        public string? Target { get; set; }

        /// <summary>
        /// Gets or sets alternate input keys for method parameters.
        /// </summary>
        /// <remarks>
        /// Use comma separated parameter and alias pairs such as width=x,height=y.
        /// </remarks>
        public string? ParameterAliases { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a Unity definition is generated.
        /// </summary>
        public bool UnityGenerate { get; set; } = true;

        /// <summary>
        /// Gets or sets the Unity category name. Defaults to the outer type name.
        /// </summary>
        public string? UnityCategory { get; set; }

        /// <summary>
        /// Gets or sets the Unity block color.
        /// </summary>
        public string? UnityColor { get; set; }

        /// <summary>
        /// Gets or sets the Unity tooltip. Defaults to the member summary.
        /// </summary>
        public string? UnityTooltip { get; set; }

        /// <summary>
        /// Gets or sets the Unity explanation text.
        /// </summary>
        public string? UnityExplanation { get; set; }

        /// <summary>
        /// Gets or sets the Unity block message.
        /// </summary>
        public string? UnityMessage { get; set; }

        /// <summary>
        /// Gets or sets the Unity getter message.
        /// </summary>
        public string? UnityGetMessage { get; set; }

        /// <summary>
        /// Gets or sets the Unity setter message.
        /// </summary>
        public string? UnitySetMessage { get; set; }

        /// <summary>
        /// Gets or sets the Unity output type for value blocks.
        /// </summary>
        public string? UnityOutputType { get; set; }

        /// <summary>
        /// Gets or sets Unity argument overrides.
        /// </summary>
        /// <remarks>
        /// Use comma separated entries with the parameter name, widget and optional widget values.
        /// </remarks>
        public string? UnityArgs { get; set; }
    }
}