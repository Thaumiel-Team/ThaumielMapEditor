// -----------------------------------------------------------------------
// <copyright file="PrefabHelper.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using Hazards;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items.Firearms.Attachments;
using MapGeneration.Distributors;
using MapGeneration.RoomConnectors;
using Mirror;
using PlayerRoles.Voice.LandlinePhones;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Extensions;
using UnityEngine;

namespace ThaumielMapEditor.API.Helpers
{
    public class PrefabHelper
    {
        /// <summary>
        /// A list of all registered prefabs and their associated collider data.
        /// </summary>
        public static List<PrefabCollidersData> PrefabColliders = [];

        /// <summary>
        /// Indicates whether <see cref="RegisterPrefabs"/> has been called.
        /// </summary>
        public static bool RanRegister = false;

        public static PrimitiveObjectToy? PrimitiveObject { get; private set; }
        public static LightSourceToy? LightSource { get; private set; }
        public static WorkstationController? Workstation { get; private set; }
        public static InvisibleInteractableToy? Interactable { get; private set; }
        public static CapybaraToy? Capybara { get; private set; }
        public static SpawnableCullingParent? CullingParent { get; private set; }
        public static TextToy? TextToy { get; private set; }
        public static WaypointToy? WaypointToy { get; private set; }
        public static BarbedWireHazard? BarbedWire { get; private set; }
        public static TeslaGate? Tesla { get; private set; }
        public static LandlinePhone? Phone { get; private set; }
        public static ShootingTarget? ShootingTargetSport { get; private set; }
        public static ShootingTarget? ShootingTargetDBoy { get; private set; }
        public static ShootingTarget? ShootingTargetBinary { get; private set; }
        public static Locker? LockerLargeGun { get; private set; }
        public static Locker? LockerRifleRack { get; private set; }
        public static Locker? LockerMisc { get; private set; }
        public static Locker? LockerRegularMedkit { get; private set; }
        public static Locker? LockerAdrenalineMedkit { get; private set; }
        public static Locker? LockerExperimentalWeapon { get; private set; }
        public static Locker? Pedestal { get; private set; }
        public static Locker? PedestalRounded { get; private set; }
        public static Dictionary<PersonnelLockerType, BaseLocker> PersonnelLocker { get; private set; } = [];
        public static Dictionary<DoorType, DoorVariant> Doors { get; private set; } = [];
        public static Dictionary<GeneratorType, GeneratorBase> Generators { get; private set; } = [];
        public static Scp079CameraToy? CameraLcz { get; private set; }
        public static Scp079CameraToy? CameraHcz { get; private set; }
        public static Scp079CameraToy? CameraSz { get; private set; }
        public static Scp079CameraToy? CameraEzArm { get; private set; }
        public static Scp079CameraToy? CameraEz { get; private set; }
        public static GameObject? SimpleBoxes { get; private set; }
        public static GameObject? PipesShort { get; private set; }
        public static GameObject? BoxesLadder { get; private set; }
        public static GameObject? TankSupportedShelf { get; private set; }
        public static GameObject? AngledFences { get; private set; }
        public static GameObject? HugeOrangePipes { get; private set; }
        public static GameObject? PipesLong { get; private set; }
        public static GameObject? BrokenElectricalBox { get; private set; }
        public static MetalGateHazard? MetalDetector { get; private set; }

        public static void RegisterPrefabs()
        {
            if (RanRegister)
                return;

            foreach (GameObject prefab in NetworkClient.prefabs.Values)
            {
                string prefabName = prefab.name;
                LogManager.Info(prefabName);
                PrefabColliders.Add(new PrefabCollidersData
                {
                    Prefab = prefab,
                    Colliders = ColliderData.ParseObjectColliders(prefab)
                });

                if (prefab.TryGetComponent<PrimitiveObjectToy>(out var primitiveObject))
                {
                    PrimitiveObject = primitiveObject;
                    continue;
                }

                if (prefab.TryGetComponent<LightSourceToy>(out var lightSource))
                {
                    LightSource = lightSource;
                    continue;
                }

                if (prefab.TryGetComponent<DoorVariant>(out var doorVariant))
                {
                    switch (prefabName)
                    {
                        case "LCZ BreakableDoor":
                            Doors[DoorType.Lcz] = doorVariant;
                            continue;
                            
                        case "HCZ BreakableDoor":
                            Doors[DoorType.Hcz] = doorVariant;
                            continue;

                        case "EZ BreakableDoor":
                            Doors[DoorType.Ez] = doorVariant;
                            continue;

                        case "HCZ BulkDoor":
                            Doors[DoorType.BulkHead] = doorVariant;
                            continue;

                        case "Spawnable Unsecured Pryable GateDoor":
                            Doors[DoorType.Gate] = doorVariant;
                            continue;

                        case "SZ Exterior Double Door":
                            Doors[DoorType.SurfaceDoubleDoor] = doorVariant;
                            continue;

                        case "SZ Exterior Single door":
                            Doors[DoorType.SurfaceExteriorDoor] = doorVariant;
                            continue;

                        case "SZ Interior Single door":
                            Doors[DoorType.SurfaceInteriorDoor] = doorVariant;
                            continue;

                        case "GarageDoor_White Variant":
                            Doors[DoorType.GarageDoorWhite] = doorVariant;
                            continue;

                        case "GarageDoor_White_Tall":
                            Doors[DoorType.GarageDoorWhiteTall] = doorVariant;
                            continue;

                        case "GarageDoor_Yellow":
                            Doors[DoorType.GarageDoorYellow] = doorVariant;
                            continue;
                    }
                }

                if (prefab.TryGetComponent<WorkstationController>(out var workstation))
                {
                    Workstation = workstation;
                    continue;
                }

                if (prefab.TryGetComponent<InvisibleInteractableToy>(out var interactable))
                {
                    Interactable = interactable;
                    continue;
                }

                if (prefab.TryGetComponent<CapybaraToy>(out var capybara))
                {
                    Capybara = capybara;
                    continue;
                }

                if (prefab.TryGetComponent<SpawnableCullingParent>(out var cullingParent))
                {
                    CullingParent = cullingParent;
                    continue;
                }

                if (prefab.TryGetComponent<TextToy>(out var texttoy))
                {
                    TextToy = texttoy;
                    continue;
                }

                if (prefab.GetComponent<SpawnableClutterConnector>())
                {
                    switch (prefabName)
                    {
                        case "Simple Boxes Open Connector":
                            SimpleBoxes = prefab;
                            continue;

                        case "Pipes Short Open Connector":
                            PipesShort = prefab;
                            continue;

                        case "Boxes Ladder Open Connector":
                            BoxesLadder = prefab;
                            continue;

                        case "Tank-Supported Shelf Open Connector":
                            TankSupportedShelf = prefab;
                            continue;

                        case "Angled Fences Open Connector":
                            AngledFences = prefab;
                            continue;

                        case "Huge Orange Pipes Open Connector":
                            HugeOrangePipes = prefab;
                            continue;

                        case "Pipes Long Open Connector":
                            PipesLong = prefab;
                            continue;
                    }
                }

                if (prefabName == "Broken Electrical Box Open Connector")
                {
                    BrokenElectricalBox = prefab;
                    continue;
                }

                if (prefab.TryGetComponent(out Scp079CameraToy cameraToy))
                {
                    switch (prefabName)
                    {
                        case "LczCameraToy":
                            CameraLcz = cameraToy;
                            continue;

                        case "HczCameraToy":
                            CameraHcz = cameraToy;
                            continue;

                        case "SzCameraToy":
                            CameraSz = cameraToy;
                            continue;

                        case "EzArmCameraToy":
                            CameraEzArm = cameraToy;
                            continue;

                        case "EzCameraToy":
                            CameraEz = cameraToy;
                            continue;
                    }
                }

                if (prefab.TryGetComponent(out WaypointToy waypointToy))
                {
                    WaypointToy = waypointToy;
                    continue;
                }

                if (prefab.TryGetComponent(out Locker locker))
                {
                    switch (prefabName)
                    {
                        case "LargeGunLockerStructure":
                            LockerLargeGun = locker;
                            continue;

                        case "RifleRackStructure":
                            LockerRifleRack = locker;
                            continue;

                        case "MiscLocker":
                            LockerMisc = locker;
                            continue;

                        case "RegularMedkitStructure":
                            LockerRegularMedkit = locker;
                            continue;
                            
                        case "AdrenalineMedkitStructure":
                            LockerAdrenalineMedkit = locker;
                            continue;

                        case "PedestalStructure":
                            Pedestal = locker;
                            continue;

                        case "PedestalStructureRounded Variant":
                            PedestalRounded = locker;
                            continue;

                        case "Experimental Weapon Locker":
                            LockerExperimentalWeapon = locker;
                            continue;
                    }
                }

                // not a Locker
                if (prefab.TryGetComponent(out BaseLocker personnelLocker))
                {
                    if (prefabName.Contains("PersonnelLocker"))
                    {
                        prefabName = prefabName.Replace("PersonnelLocker", "");
                        if (!Enum.TryParse(prefabName, true, out PersonnelLockerType type))
                        {
                            LogManager.Warn($"Failed to parse '{prefabName}' to PersonnelLockerType");
                            continue;
                        }
                        
                        if (PersonnelLocker.ContainsKey(type))
                            continue;

                        PersonnelLocker.Add(type, personnelLocker);
                        continue;
                    }
                }

                if (prefab.TryGetComponent(out ShootingTarget shootingTarget))
                {
                    switch (prefabName)
                    {
                        case "sportTargetPrefab":
                            ShootingTargetSport = shootingTarget;
                            continue;

                        case "dboyTargetPrefab":
                            ShootingTargetDBoy = shootingTarget;
                            continue;

                        case "binaryTargetPrefab":
                            ShootingTargetBinary = shootingTarget;
                            continue;
                    }
                }

                if (prefab.TryGetComponent(out TeslaGate tesla))
                {
                    if (!prefabName.Contains("Rework"))
                        continue;

                    Tesla = tesla;
                    continue;
                }

                if (prefab.TryGetComponent(out BarbedWireHazard barbed))
                {
                    BarbedWire = barbed;
                    continue;
                }

                if (prefab.TryGetComponent(out LandlinePhone phone))
                {
                    Phone = phone;
                    continue;
                }

                if (prefab.TryGetComponent(out GeneratorBase gen))
                {
                    switch (prefabName)
                    {
                        case "EmergencySurfaceGeneratorStructure":
                            Generators[GeneratorType.Surface] = gen;
                            continue;
                        
                        case "Scp079GeneratorStructure":
                            Generators[GeneratorType.Normal] = gen;
                            continue;
                    }
                }

                if (prefab.TryGetComponent(out MetalGateHazard metal))
                {
                    MetalDetector = metal;
                    LogManager.Info($"{prefabName} components: {prefab.PrintComponentTree()}");
                    continue;
                }
            }

            RanRegister = true;
        }

        /// <summary>
        /// Gets the asset id of the specified <see cref="GameObject"/>.
        /// </summary>
        /// <param name="obj">The <see cref="GameObject"/> to get the AssetId from.</param>
        /// <returns>0 if no AssetId was found otherwise returns the AssetId.</returns>
        public static uint GetAssetId(GameObject obj)
        {
            if (!obj.TryGetComponent<NetworkBehaviour>(out var net))
            {
                LogManager.Warn($"Failed to get AssetId. Obj has no NetworkBehaviour component");
                return 0;
            }

            return net.netIdentity.assetId;
        }
    }
}