// -----------------------------------------------------------------------
// <copyright file="DoorType.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using ThaumielMapEditor.API.Blocks.Definitions;

namespace ThaumielMapEditor.API.Enums
{
    /// <summary>
    /// Defines the types that <see cref="Door.Server"/> can use.
    /// </summary>
    [GitBookPage("Enums/DoorType")]
    public enum DoorType
    {
        /// <summary>
        /// Light containment zone
        /// </summary>
        Lcz = 1,

        /// <summary>
        /// Heavy containment zone
        /// </summary>
        Hcz = 2,

        /// <summary>
        /// Entrance zone
        /// </summary>
        Ez = 3,

        /// <summary>
        /// The gates used at Gate A, and Gate B
        /// </summary>
        Gate = 4,

        /// <summary>
        /// The containment bulkheads in heavy containment zone
        /// </summary>
        BulkHead = 5,

        /// <summary>
        /// The double doors at the surface entrance
        /// </summary>
        SurfaceExteriorDoor = 6,

        /// <summary>
        /// The single doors inside the surface zone
        /// </summary>
        SurfaceInteriorDoor = 7,

        /// <summary>
        /// The double doors inside the surface zone
        /// </summary>
        SurfaceDoubleDoor = 8,

        /// <summary>
        /// The white garage door
        /// </summary>
        GarageDoorWhite = 9,

        /// <summary>
        /// The tall white garage door
        /// </summary>
        GarageDoorWhiteTall = 10,

        /// <summary>
        /// The yellow garage door
        /// </summary>
        GarageDoorYellow = 11
    }
}