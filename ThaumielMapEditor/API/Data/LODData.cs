// -----------------------------------------------------------------------
// <copyright file="LODData.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using AdminToys;
using UnityEngine;

namespace ThaumielMapEditor.API.Data
{
    [GitBookPage("Data/LODData")]
    public class LODData
    {
        /// <summary>
        /// Gets the index of this <see cref="LODData"/> within its schematic.
        /// </summary>
        public uint Index { get; internal set; }

        /// <summary>
        /// Gets the bounds of the <see cref="LODData"/> zone.
        /// </summary>
        public Vector3 Bounds { get; internal set; }

        /// <summary>
        /// Gets the list of <see cref="PrimitiveToyType"/>s that will be spawned and despawned as players enter and exit this zone.
        /// </summary>
        public List<PrimitiveToyType> Primitives { get; internal set; } = [];
    }
}