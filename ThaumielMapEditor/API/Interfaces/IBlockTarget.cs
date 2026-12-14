// -----------------------------------------------------------------------
// <copyright file="IBlockTarget.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

namespace ThaumielMapEditor.API.Interfaces
{
    public interface IBlockTarget
    {
        /// <summary>
        /// Sets the world position from raw coordinates.
        /// </summary>
        [BlockyBlock(
            "primitive_set_position",
            Target = "Primitive",
            UnityTooltip = "Set the world position of the PrimitiveObject. Syncs to all spawned players.",
            UnityExplanation = "Moves the primitive to x, y, z world coordinates.\nThe change replicates to everyone automatically.",
            UnityMessage = "Set Position of Primitive: %1 →  x: %2  y: %3  z: %4",
            UnityArgs = "x=Number:0,y=Number:0,z=Number:0")
        ]
        public void SetPosition(float x, float y, float z);

        /// <summary>
        /// Sets the rotation from Euler angles.
        /// </summary>
        [BlockyBlock(
            "primitive_set_rotation",
            Target = "Primitive",
            UnityTooltip = "Set the rotation (Euler angles) of the PrimitiveObject. Syncs to all spawned players.",
            UnityExplanation = "Rotates using x, y, z degrees. Values wrap past 360.",
            UnityMessage = "Set Rotation of Primitive: %1 →  x: %2  y: %3  z: %4",
            UnityArgs = "x=Number:0,y=Number:0,z=Number:0")
        ]
        public void SetRotation(float x, float y, float z);

        /// <summary>
        /// Sets the local scale from raw coordinates.
        /// </summary>
        [BlockyBlock(
            "primitive_set_scale",
            Target = "Primitive",
            UnityTooltip = "Set the scale of the PrimitiveObject. Syncs to all spawned players.",
            UnityExplanation = "Resizes along x, y, z. (1, 1, 1) keeps the default size.",
            UnityMessage = "Set Scale of Primitive: %1 →  x: %2  y: %3  z: %4",
            UnityArgs = "x=Number:1,y=Number:1,z=Number:1")
        ]
        public void SetScale(float x, float y, float z);

        /// <summary>
        /// Sets the material color from raw channels.
        /// </summary>
        [BlockyBlock(
            "primitive_set_color",
            Target = "Primitive",
            UnityTooltip = "Set the RGBA color of the PrimitiveObject. Values are 0.0-1.0. Syncs to all spawned players.",
            UnityExplanation = "Mix r, g, b channels from 0 to 1, with a as transparency.\n0 alpha is invisible, 1 is fully solid.",
            UnityMessage = "Set Color of Primitive: %1 →  r: %2  g: %3  b: %4  a: %5",
            UnityArgs = "r=Number:1:0:1,g=Number:1:0:1,b=Number:1:0:1,a=Number:1:0:1")
        ]
        public void SetColor(float r = 1f, float g = 1f, float b = 1f, float a = 1f);

        /// <summary>
        /// Sets the primitive shape from a name.
        /// </summary>
        [BlockyBlock(
            "primitive_set_type",
            Target = "Primitive",
            UnityTooltip = "Set the mesh shape of the PrimitiveObject. Syncs to all spawned players.",
            UnityExplanation = "Swaps the mesh, like cube, sphere, or capsule, via primitiveType.",
            UnityMessage = "Set Shape of Primitive: %1 → %2",
            UnityArgs = "primitiveType=Dropdown:Assets.Scripts.Enums.PrimitiveType")
        ]
        public void SetPrimitiveType(string primitiveType);

        /// <summary>
        /// Sets the primitive flags from a name.
        /// </summary>
        [BlockyBlock(
            "primitive_set_flags",
            Target = "Primitive",
            UnityTooltip = "Set the PrimitiveFlags on the PrimitiveObject. Controls visibility and collision behaviour.",
            UnityExplanation = "Toggles see-through, collidable, and similar flags.\nCombine flag values for multiple behaviours.",
            UnityMessage = "Set Flags of Primitive: %1 → %2",
            UnityArgs = "primitiveFlags=Dropdown:Assets.Scripts.Enums.PrimitiveFlags")
        ]
        public void SetPrimitiveFlags(string primitiveFlags);

        /// <summary>
        /// Sets whether the primitive is static.
        /// </summary>
        [BlockyBlock(
            "primitive_set_static",
            Target = "Primitive",
            UnityTooltip = "Toggle whether the PrimitiveObject is treated as a static (non-moving) object. Syncs to all spawned players.",
            UnityExplanation = "Static objects skip movement updates, which saves performance.\nTurn off before animating position.",
            UnityMessage = "Set Static of Primitive: %1 → %2",
            UnityArgs = "isStatic=Checkbox:false")
        ]
        public void SetStatic(bool isStatic);

        /// <summary>
        /// Sets the movement smoothing value.
        /// </summary>
        [BlockyBlock(
            "primitive_set_smoothing",
            Target = "Primitive",
            UnityTooltip = "Set the movement smoothing byte (0-255) for interpolation on clients.",
            UnityExplanation = "Higher values smooth motion more but add lag. 0 snaps to exact positions.",
            UnityMessage = "Set Movement Smoothing of Primitive: %1 → %2",
            UnityArgs = "movementSmoothing=Number:0:0:255")
        ]
        public void SetMovementSmoothing(byte movementSmoothing);
    }
}