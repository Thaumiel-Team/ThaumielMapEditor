// -----------------------------------------------------------------------
// <copyright file="Camera.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using AdminToys;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mirror;
using System;
using System.Linq;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using UnityEngine;
using YamlDotNet.Serialization;
using CameraType = ThaumielMapEditor.API.Enums.CameraType;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Camera")]
    public sealed class Camera : ServerDefinition<Camera.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Camera";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Camera;

        [GitBookPage("Blocks/Definitions/Camera/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The underlying in game camera toy instance.
            /// </summary>
            #pragma warning disable CS8618
            [YamlIgnore]
            public Scp079CameraToy Base { get; internal set; }
            #pragma warning restore CS8618

            /// <summary>
            /// Gets or sets the camera prefab type.
            /// </summary>
            [BlockyBlock(
                "camera_type",
                UnityTooltip = "The camera prefab type.",
                UnityExplanation = "Changing the type respawns the camera with the new prefab.")
            ]
            [ToolGunSetting("Camera Type")]
            [YamlMember(Alias = "CameraType")]
            [BinaryProperty(Name = "CameraType")]
            public CameraType Type
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || Object == null)
                        return;

                    NetworkServer.Destroy(Object);
                    Respawn();
                }
            }

            /// <summary>
            /// Gets or sets the display label for the camera.
            /// </summary>
            [ToolGunSetting("Label")]
            [YamlMember(Alias = "Label")]
            [BinaryProperty(Name = "Label")]
            [BlockyBlock(
                "camera_label",
                UnityTooltip = "The label that is shown for this camera.",
                UnityExplanation = "The label that 079 will see when viewing this camera.")
            ]
            public string Label
            {
                get;
                set
                {
                    if (field == value)
                        return;
                        
                    field = value;
                    if (Base == null)
                        return;

                    Base.NetworkLabel = value;
                }
            } = string.Empty;

            /// <summary>
            /// The <see cref="Room"/> that the camera belongs to.
            /// </summary>
            [YamlIgnore]
            public Room Room
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || value == null)
                        return;

                    Base.NetworkRoom = value.Base;
                }
            } = Room.Get(RoomName.SzExterior).First();

            [ToolGunSetting("Room", Key = "Room")]
            [YamlMember(Alias = "Room")]
            [BinaryProperty(Name = "Room")]
            [BlockyBlock(
                "camera_room",
                UnityTooltip = "The room that will be used for this camera.",
                UnityExplanation = "The room that will allow 079 to switch to this camera.")
            ]
            public RoomName RoomName
            {
                get => Room?.Name ?? RoomName.SzExterior;
                set => Room = Room.Get(value).First();
            }

            /// <summary>
            /// Vertical rotation constraint applied to the camera.
            /// </summary>
            [ToolGunSetting("Vertical", Key = "Vertical", Min = -180f, Max = 180f)]
            [YamlMember(Alias = "VerticalConstraint")]
            [BinaryProperty(Name = "VerticalConstraint")]
            [BlockyBlock(
                "camera_vertical_constraint",
                UnityTooltip = "The max vertical rotation allowed for this camera.",
                UnityExplanation = "The max vertical rotation allowed.")
            ]
            public Vector2 VerticalConstraint
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.NetworkVerticalConstraint = value;
                }
            }

            /// <summary>
            /// Horizontal rotation constraint applied to the camera.
            /// </summary>
            [ToolGunSetting("Horizontal", Key = "Horizontal", Min = -180f, Max = 180f)]
            [YamlMember(Alias = "HorizontalConstraint")]
            [BinaryProperty(Name = "HorizontalConstraint")]
            [BlockyBlock(
                "camera_horizontal_constraint",
                UnityTooltip = "The max horizontal rotation allowed for this camera.",
                UnityExplanation = "The max horizontal rotation allowed.")
            ]
            public Vector2 HorizontalConstraint
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.NetworkHorizontalConstraint = value;
                }
            }
        
            /// <summary>
            /// Zoom constraint for the camera (min/max).
            /// </summary>
            [ToolGunSetting("Zoom", Key = "Zoom", Min = 1f, Max = 120f)]
            [YamlMember(Alias = "ZoomConstraint")]
            [BinaryProperty(Name = "ZoomConstraint")]
            [BlockyBlock(
                "camera_zoom_constraint",
                UnityTooltip = "The max amount of zoom for this camera.",
                UnityExplanation = "The max amount of zoom.")
            ]
            public Vector2 ZoomConstraint
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.NetworkZoomConstraint = value;
                }
            }

            /// <inheritdoc/>
            public override ObjectType ObjectType { get; set; } = ObjectType.Camera;

            /// <summary>
            /// Returns the corresponding camera prefab instance for the provided <paramref name="type"/>.
            /// </summary>
            /// <param name="type">The camera type to resolve to a prefab.</param>
            /// <returns>The matching <see cref="Scp079CameraToy"/> prefab from <see cref="PrefabHelper"/>.</returns>
            /// <exception cref="ArgumentOutOfRangeException">Thrown when an unknown <paramref name="type"/> is provided.</exception>
            public static Scp079CameraToy GetCameraPrefab(CameraType type)
            {
            #pragma warning disable CS8603 // Possible null reference return.
                return type switch
                {
                    CameraType.Ez => PrefabHelper.CameraEz,
                    CameraType.EzArm => PrefabHelper.CameraEzArm,
                    CameraType.Hcz => PrefabHelper.CameraHcz,
                    CameraType.Lcz => PrefabHelper.CameraLcz,
                    CameraType.Sz => PrefabHelper.CameraSz,
                    _ => throw new ArgumentOutOfRangeException(nameof(type), $"Unknown CameraType: {type}")
                };
            #pragma warning restore CS8603 // Possible null reference return.
            }

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                Scp079CameraToy camera = UnityEngine.Object.Instantiate(GetCameraPrefab(Type));
                NetworkServer.UnSpawn(camera.gameObject);
                Base = camera;
                Object = camera.gameObject;
                SetWorldTransform(schematic);
                Object.transform.localScale = Scale;
                ApplyProperties(camera);
                NetworkServer.Spawn(camera.gameObject);
                NetId = camera.netId;
                base.SpawnObject(schematic, serializable);
            }

            /// <summary>
            /// Respawns this camera in place with the current <see cref="Type"/> prefab,
            /// </summary>
            [BlockyBlock(
                "camera_respawn",
                UnityTooltip = "Respawns this camera with its current prefab.",
                UnityExplanation = "Recreates the camera in place.")
            ]
            public void Respawn()
            {
                Scp079CameraToy camera = UnityEngine.Object.Instantiate(GetCameraPrefab(Type));
                NetworkServer.UnSpawn(camera.gameObject);
                Base = camera;
                Object = camera.gameObject;
                Object.transform.SetPositionAndRotation(Position, Rotation);
                Object.transform.localScale = Scale;
                ApplyProperties(camera);
                NetworkServer.Spawn(camera.gameObject);
                NetId = camera.netId;
            }

            /// <summary>
            /// Applies all current property values to the given camera toy.
            /// </summary>
            /// <param name="camera">The <see cref="Scp079CameraToy"/> to apply properties to.</param>
            public void ApplyProperties(Scp079CameraToy camera)
            {
                camera.NetworkLabel = Label;
                if (Room != null)
                    camera.NetworkRoom = Room.Base;
                    
                camera.NetworkVerticalConstraint = VerticalConstraint;
                camera.NetworkHorizontalConstraint = HorizontalConstraint;
                camera.NetworkZoomConstraint = ZoomConstraint;
            }
        }
    }
}