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
            [BlockyBlock(
                "tesla_trigger_range",
                UnityTooltip = "Gets or sets the radius in which players trigger the gate.",
                UnityExplanation = "Players inside this radius cause the gate to fire.\nKeep it smaller than the idle range.",
                UnityGetMessage = "Get Trigger Range of Tesla: %1",
                UnitySetMessage = "Set Trigger Range of Tesla: %1 → %2",
                UnityArgs = "triggerRange=Number:0:0:30")
            ]
            public float TriggerRange
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.sizeOfTrigger = value;
                }
            }

            /// <summary>
            /// Gets or sets the radius in which the gate stays idle.
            /// </summary>
            [YamlMember(Alias = "IdleRange")]
            [BinaryProperty(Name = "IdleRange")]
            [ToolGunSetting("Idle Range", Min = 0f, Max = 30f)]
            [BlockyBlock(
                "tesla_idle_range",
                UnityTooltip = "Gets or sets the radius in which the gate stays idle.",
                UnityExplanation = "The gate waits inside this radius and fires when a player enters the trigger range.",
                UnityGetMessage = "Get Idle Range of Tesla: %1",
                UnitySetMessage = "Set Idle Range of Tesla: %1 → %2",
                UnityArgs = "idleRange=Number:0:0:30")
            ]
            public float IdleRange
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.distanceToIdle = value;
                }
            }

            /// <summary>
            /// Gets or sets the delay before the gate shocks.
            /// </summary>
            [YamlMember(Alias = "WindupTime")]
            [BinaryProperty(Name = "WindupTime")]
            [ToolGunSetting("Windup Time", Min = 0f, Max = 10f)]
            [BlockyBlock(
                "tesla_windup_time",
                UnityTooltip = "Gets or sets the delay before the gate shocks.",
                UnityExplanation = "Time between triggering and the shock burst.\nLonger values give players a chance to escape.",
                UnityGetMessage = "Get Windup Time of Tesla: %1",
                UnitySetMessage = "Set Windup Time of Tesla: %1 → %2",
                UnityArgs = "windupTime=Number:0:0:10")
            ]
            public float WindupTime
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.windupTime = value;
                }
            }

            /// <summary>
            /// Gets or sets the cooldown after the gate shocks.
            /// </summary>
            [YamlMember(Alias = "CooldownTime")]
            [BinaryProperty(Name = "CooldownTime")]
            [ToolGunSetting("Cooldown Time", Min = 0f, Max = 30f)]
            [BlockyBlock(
                "tesla_cooldown_time",
                UnityTooltip = "Gets or sets the cooldown after the gate shocks.",
                UnityExplanation = "The gate cannot fire again until the cooldown ends.",
                UnityGetMessage = "Get Cooldown Time of Tesla: %1",
                UnitySetMessage = "Set Cooldown Time of Tesla: %1 → %2",
                UnityArgs = "cooldownTime=Number:0:0:30")
            ]
            public float CooldownTime
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.cooldownTime = value;
                }
            }

            [BlockyBlock(
                "tesla_idling",
                UnityTooltip = "Gets or sets whether the gate is currently idling.",
                UnityExplanation = "Idle gates stay quiet until a player enters range.",
                UnityGetMessage = "Is Tesla Idling: %1",
                UnitySetMessage = "Set Tesla Idling: %1 → %2",
                UnityArgs = "isIdling=Checkbox:false")
            ]
            public bool IsIdling
            {
                get;
                set
                {
                    if (field == value)
                        return;

                    field = value;
                    if (Base == null)
                        return;

                    Base.ServerSideIdle(value);
                }
            }

            [BlockyBlock(
                "tesla_trigger_instant",
                UnityTooltip = "Triggers the gate immediately.",
                UnityExplanation = "Fires the shock burst without waiting for a player.",
                UnityMessage = "Trigger Instant Tesla: %1")
            ]
            public void TriggerInstant() => Base?.RpcInstantBurst(TeslaGate.TriggerReason.Custom);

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

                Base.sizeOfTrigger = TriggerRange;
                Base.distanceToIdle = IdleRange;
                Base.windupTime = WindupTime;
                Base.cooldownTime = CooldownTime;
            }
        }
    }
}