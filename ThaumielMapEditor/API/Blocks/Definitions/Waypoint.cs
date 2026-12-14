// -----------------------------------------------------------------------
// <copyright file="Waypoint.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using AdminToys;
using Mirror;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/Waypoint")]
    public sealed class Waypoint : ServerDefinition<Waypoint.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Waypoint";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Waypoint;

        [GitBookPage("Blocks/Definitions/Waypoint/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// Reference to the instantiated <see cref="WaypointToy"/> on the server.
            /// </summary>
            [YamlIgnore]
            #pragma warning disable CS8618
            public WaypointToy Base { get; private set; }
            #pragma warning restore CS8618

            /// <inheritdoc/>
            public override ObjectType ObjectType { get; set; } = ObjectType.Waypoint;

            /// <summary>
            /// Whether the waypoint's bounds are visualized.
            /// </summary>
            [YamlMember(Alias = "VisualizeBounds")]
            [BinaryProperty(Name = "VisualizeBounds")]
            [ToolGunSetting("Visualize Bounds", Key = "Visualize")]
            [BlockyBlock(
                "waypoint_visualize_bounds",
                GenerateGet = false,
                SetName = "waypoint_set_visualize_bounds",
                UnityTooltip = "Toggle whether the waypoint's bounds are visualized in the editor or at runtime.",
                UnityExplanation = "Shows the bounds box for debugging layouts.\nTurn off for the final version to hide helpers.",
                UnityMessage = "Set Visualize Bounds of Waypoint: %1 → %2",
                UnityArgs = "visualizeBounds=Checkbox:false")
            ]
            public bool VisualizeBounds
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    Base?.VisualizeBounds = value;
                }
            }

            /// <summary>
            /// Priority value for the waypoint.
            /// </summary>
            [YamlMember(Alias = "Priority")]
            [BinaryProperty(Name = "Priority")]
            [ToolGunSetting("Priority", Min = 0f, Max = 100f)]
            [BlockyBlock(
                "waypoint_priority",
                GenerateGet = false,
                SetName = "waypoint_set_priority",
                UnityTooltip = "Set the priority value of the waypoint. Higher values influence ordering or selection logic.",
                UnityExplanation = "Higher numbers win when systems pick between waypoints.",
                UnityMessage = "Set Priority of Waypoint: %1 → %2",
                UnityArgs = "priority=Number:0")
            ]
            public float Priority
            {
                get;
            
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    Base?.Priority = value;
                }
            }

            /// <summary>
            /// Size of the waypoint bounds as a <see cref="Vector3"/>
            /// </summary>
            [YamlMember(Alias = "BoundsSize")]
            [BinaryProperty(Name = "BoundsSize")]
            [ToolGunSetting("Bounds", Key = "Bounds", Min = 0.1f, Max = 50f)]
            public Vector3 BoundsSize
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    Base?.BoundsSize = value;
                }
            }

            /// <summary>
            /// Sets the bounds size from raw dimensions.
            /// </summary>
            /// <param name="x">The x size.</param>
            /// <param name="y">The y size.</param>
            /// <param name="z">The z size.</param>
            [BlockyBlock(
                "waypoint_set_bounds_size",
                UnityTooltip = "Set the size of the waypoint bounds.",
                UnityExplanation = "Resizes the trigger box with x, y, z extents.",
                UnityMessage = "Set Bounds Size of Waypoint: %1 →  x: %2  y: %3  z: %4",
                UnityArgs = "x=Number:1,y=Number:1,z=Number:1")
            ]
            public void SetBoundsSize(float x = 1f, float y = 1f, float z = 1f) => BoundsSize = new Vector3(x, y, z);

            /// <summary>
            /// Identifier assigned to this waypoint instance.
            /// </summary>
            [YamlIgnore]
            public byte WaypointId { get; private set; }

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (PrefabHelper.WaypointToy == null)
                {
                    LogManager.Warn($"Failed to spawn Waypoint. Prefab is null");
                    return;
                }

                WaypointToy toy = UnityEngine.Object.Instantiate(PrefabHelper.WaypointToy);
                Base = toy;
                NetworkServer.UnSpawn(Base.gameObject);
                Base.VisualizeBounds = VisualizeBounds;
                Base.Priority = Priority;
                Base.BoundsSize = BoundsSize;
                Object = Base.gameObject;
                SetWorldTransform(schematic);
                NetworkServer.Spawn(Base.gameObject);
                NetId = Base.netId;
                base.SpawnObject(schematic, serializable);
            }

            public void SpawnObject(SchematicData schematic)
            {
                if (PrefabHelper.WaypointToy == null)
                {
                    LogManager.Warn($"Failed to spawn Waypoint. Prefab is null");
                    return;
                }
                
                WaypointToy toy = UnityEngine.Object.Instantiate(PrefabHelper.WaypointToy);
                Base = toy;
                NetworkServer.UnSpawn(Base.gameObject);
                Base.VisualizeBounds = VisualizeBounds;
                Base.Priority = Priority;
                Base.BoundsSize = BoundsSize;
                Object = Base.gameObject;
                SetWorldTransform(schematic);
                NetworkServer.Spawn(Base.gameObject);
                NetId = Base.netId;
            }
        }
    }
}