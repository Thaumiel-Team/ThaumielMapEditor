// -----------------------------------------------------------------------
// <copyright file="Tesla.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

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
    [GitBookPage("Blocks/Definitions/Tesla")]
    public sealed class Tesla : ServerDefinition<Tesla.Server>
    {
        /// <inheritdoc/>
        public override string Name => "Tesla";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.Tesla;

        [GitBookPage("Blocks/Definitions/Tesla/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The instantiated in game tesla gate.
            /// </summary>
            [YamlIgnore]
            public TeslaGate? Base { get; private set; }

            /// <summary>
            /// Gets or sets the radius in which players trigger the gate.
            /// </summary>
            [YamlMember(Alias = "TriggerRange")]
            [BinaryProperty(Name = "TriggerRange")]
            [ToolGunSetting("Trigger Range", Min = 0f, Max = 30f)]
            public float? TriggerRange
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || value == null)
                        return;

                    Base.sizeOfTrigger = value.Value;
                }
            }

            /// <summary>
            /// Gets or sets the radius in which the gate stays idle.
            /// </summary>
            [YamlMember(Alias = "IdleRange")]
            [BinaryProperty(Name = "IdleRange")]
            [ToolGunSetting("Idle Range", Min = 0f, Max = 30f)]
            public float? IdleRange
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || value == null)
                        return;

                    Base.distanceToIdle = value.Value;
                }
            }

            /// <summary>
            /// Gets or sets the delay before the gate shocks.
            /// </summary>
            [YamlMember(Alias = "WindupTime")]
            [BinaryProperty(Name = "WindupTime")]
            [ToolGunSetting("Windup Time", Min = 0f, Max = 10f)]
            public float? WindupTime
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || value == null)
                        return;

                    Base.windupTime = value.Value;
                }
            }

            /// <summary>
            /// Gets or sets the cooldown after the gate shocks.
            /// </summary>
            [YamlMember(Alias = "CooldownTime")]
            [BinaryProperty(Name = "CooldownTime")]
            [ToolGunSetting("Cooldown Time", Min = 0f, Max = 30f)]
            public float? CooldownTime
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null || value == null)
                        return;

                    Base.cooldownTime = value.Value;
                }
            }

            /// <inheritdoc/>
            public override ObjectType ObjectType => ObjectType.Tesla;

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (PrefabHelper.Tesla == null)
                {
                    LogManager.Warn($"Failed to spawn tesla for schematic '{schematic.FileName}' because the tesla prefab was not found");
                    return;
                }

                Base = UnityEngine.Object.Instantiate(PrefabHelper.Tesla);
                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                SetWorldTransform(schematic);
                ApplyProperties();
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
                base.SpawnObject(schematic, serializable);
            }

            private void ApplyProperties()
            {
                if (Base == null)
                    return;

                if (TriggerRange.HasValue)
                    Base.sizeOfTrigger = TriggerRange.Value;

                if (IdleRange.HasValue)
                    Base.distanceToIdle = IdleRange.Value;

                if (WindupTime.HasValue)
                    Base.windupTime = WindupTime.Value;

                if (CooldownTime.HasValue)
                    Base.cooldownTime = CooldownTime.Value;
            }
        }
    }
}