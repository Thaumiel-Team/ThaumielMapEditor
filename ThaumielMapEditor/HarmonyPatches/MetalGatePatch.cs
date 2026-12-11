// -----------------------------------------------------------------------
// <copyright file="MetalGatePatch.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.ComponentModel;
using System.Linq;
using HarmonyLib;
using Hazards;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.PlayableScps.Scp953;
using PlayerRoles.PlayableScps.Scp953.Disguises;
using ThaumielMapEditor.API.Blocks.Definitions;
using UnityEngine;

namespace ThaumielMapEditor.HarmonyPatches
{
    [HarmonyPatch]
    public static class MetalGatePatch
    {
        [HarmonyPatch(typeof(MetalGateHazard), nameof(MetalGateHazard.OnPickupDetected))]
        [HarmonyPrefix]
        public static bool PickupPrefix(MetalGateHazard __instance, ItemPickupBase pickupBase)
        {
            if (!MetalDetector.TryGetInstance(__instance, out var instance) || instance == null)
                return true;

            if (pickupBase.TryGetTemplate<ItemBase>(out var item) && item.HasFlag(instance.ItemTriggers))
                instance.PlayAlarm();

            return false;
        }

        [HarmonyPatch(typeof(MetalGateHazard), nameof(MetalGateHazard.OnPlayerDetected))]
        [HarmonyPrefix]
        public static bool PlayerPrefix(MetalGateHazard __instance, ReferenceHub hub)
        {
            if (!MetalDetector.TryGetInstance(__instance, out var instance) || instance == null)
                return true;

            Team team = hub.GetTeam();
            RoleTypeId roleTypeId = hub.GetRoleId();
            if (instance.TriggerOnDisguisedRoles)
            {
                if (hub.roleManager.CurrentRole is Scp3114Role { Disguised: not false } scp3114Role)
                {
                    roleTypeId = scp3114Role.CurIdentity.StolenRole;
                    team = roleTypeId.GetTeam();
                }

                if (hub.roleManager.CurrentRole is Scp953Role { FullyDisguised: not false } scp953Role && scp953Role.CurDisguiseProcess.Target is Scp953RoleDisguise scp953RoleDisguise)
                {
                    roleTypeId = scp953RoleDisguise.TargetRole;
                    team = roleTypeId.GetTeam();
                }
            }

            if (instance.TriggerTeams.Contains(team))
            {
                instance.PlayAlarm();
                return false;
            }

            if (instance.TriggerRoles.Contains(roleTypeId))
            {
                instance.PlayAlarm();
                return false;
            }

            foreach (ItemBase value in hub.inventory.UserInventory.Items.Values)
            {
                if (value.HasFlag(instance.ItemTriggers))
                {
                    instance.PlayAlarm();
                    return false;
                }
            }

            if (instance.TriggerOnAmmo)
            {
                foreach (ushort value2 in hub.inventory.UserInventory.ReserveAmmo.Values)
                {
                    if (value2 > 0)
                    {
                        instance.PlayAlarm();
                        break;
                    }
                }
            }

            return false;
        }

        [HarmonyPatch(typeof(MetalGateHazard), nameof(MetalGateHazard.OnTriggerEnter))]
        [HarmonyPostfix]
        public static void EnterPostfix(MetalGateHazard __instance, Collider collider)
        {
            if (!MetalDetector.TryGetInstance(__instance, out var instance) || instance == null)
                return;

            instance.InvokeEntered(collider);
        }

        [HarmonyPatch(typeof(MetalGateHazard), nameof(MetalGateHazard.OnTriggerEnter))]
        [HarmonyPrefix]
        public static void EnterPrefix(MetalGateHazard __instance, Collider collider)
        {
            if (!MetalDetector.TryGetInstance(__instance, out var instance) || instance == null)
                return;

            instance.InvokeEntering(collider);
        }
    }
}