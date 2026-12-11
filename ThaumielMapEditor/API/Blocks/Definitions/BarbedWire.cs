// -----------------------------------------------------------------------
// <copyright file="BarbedWire.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Generic;
using Hazards;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using ThaumielMapEditor.API.Attributes;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;
using YamlDotNet.Serialization;
using BarbedWireEffect = CustomPlayerEffects.BarbedWire;

namespace ThaumielMapEditor.API.Blocks.Definitions
{
    [GitBookPage("Blocks/Definitions/BarbedWire")]
    public sealed class BarbedWire : ServerDefinition<BarbedWire.Server>
    {
        public static HashSet<Server> Instances { get; internal set; } = [];

        public static bool TryGetInstance(BarbedWireHazard bse, out Server? inst)
        {
            inst = GetInstance(bse);
            return inst != null;
        }

        public static Server? GetInstance(BarbedWireHazard bse)
        {
            foreach (Server serv in Instances)
            {
                if (serv.Base != bse)
                    continue;

                return serv;
            }

            return null;
        }

        /// <inheritdoc/>
        public override string Name => "BarbedWire";

        /// <inheritdoc/>
        public override ObjectType ObjectType => ObjectType.BarbedWire;

        [GitBookPage("Blocks/Definitions/BarbedWire/Server")]
        public sealed class Server : ServerObject
        {
            /// <summary>
            /// The instantiated in game barbed wire hazard.
            /// </summary>
            [YamlIgnore]
            public BarbedWireHazard? Base { get; private set; }

            /// <summary>
            /// Gets or sets the <see cref="RoleTypeId"/>'s that wont be affected by this barbed wire instance.
            /// </summary>
            public List<RoleTypeId> RoleWhiteList { get; set; } = [];

            /// <summary>
            /// Gets or sets whether a <see cref="JailbirdItem"/> can charge through the barbed wire instance.
            /// </summary>
            [ToolGunSetting("Allow Jailbird Pass", Key = "AllowJailbirdPass")]
            public bool AllowJailbirdPassThrough { get; set; } = true;

            /// <summary>
            /// Gets or sets whether a SCP-096 can charge through the barbed wire instance.
            /// </summary>
            [ToolGunSetting("Allow 096 Charge Pass", Key = "Allow096ChargePass")]
            public bool Allow096ChargePassThrough { get; set; } = true;

            /// <summary>
            /// Gets or sets the duration of the <see cref="BarbedWireEffect"/> that will be applied to a <see cref="Player"/>  when they enter.
            /// </summary>
            [ToolGunSetting("Effect Duration", Min = 0f, Max = 5f)]
            public float EffectDuration { get; set; } = 0.05f;

            /// <summary>
            /// Gets or sets the intensity of the <see cref="BarbedWireEffect"/> that will be applied to a <see cref="Player"/> when they enter.
            /// </summary>
            [ToolGunSetting("Effect Intensity", Min = 0f, Max = 255f)]
            public byte EffectIntensity { get; set; } = 1;
            
            /// <summary>
            /// Gets or sets whether the <see cref="EffectDuration"/> will be added to a <see cref="Player"/>'s preexisting <see cref="BarbedWireEffect"/> if they have it.
            /// </summary>
            [ToolGunSetting("Add Effect Duration")]
            public bool AddEffectDuration { get; set; }

            /// <inheritdoc/>
            public override ObjectType ObjectType => ObjectType.BarbedWire;

            /// <inheritdoc/>
            public override void SpawnObject(SchematicData schematic, SerializableObject serializable)
            {
                if (PrefabHelper.BarbedWire == null)
                {
                    LogManager.Warn($"Failed to spawn barbed wire for schematic '{schematic.FileName}' because the prefab was not found");
                    return;
                }

                Base = UnityEngine.Object.Instantiate(PrefabHelper.BarbedWire);
                Object = Base.gameObject;
                NetworkServer.UnSpawn(Object);
                SetWorldTransform(schematic);
                NetworkServer.Spawn(Object);
                NetId = Base.netId;
                Instances.Add(this);
                base.SpawnObject(schematic, serializable);
            }

            public override void DestroyObject(SchematicData schematic)
            {
                Instances.Remove(this);
                base.DestroyObject(schematic);
            }
        }
    }
}