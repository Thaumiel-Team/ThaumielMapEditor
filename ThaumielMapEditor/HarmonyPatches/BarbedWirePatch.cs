// -----------------------------------------------------------------------
// <copyright file="BarbedWirePatch.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using HarmonyLib;
using Hazards;
using LabApi.Features.Wrappers;
using PlayerRoles.PlayableScps.Scp096;
using ThaumielMapEditor.API.Blocks.Definitions;
using UnityEngine;
using JailBase = InventorySystem.Items.Jailbird;
using BarbedWireEffect = CustomPlayerEffects.BarbedWire;

namespace ThaumielMapEditor.HarmonyPatches
{
    [HarmonyPatch]
    public static class BarbedWirePatch
    {
        [HarmonyPatch(typeof(BarbedWireHazard), nameof(BarbedWireHazard.OnTriggerStay))]
        public static bool Prefix(BarbedWireHazard __instance, Collider collider)
        {
            if (!Player.TryGet(collider.gameObject, out var player))
                return true;

            if (!BarbedWire.TryGetInstance(__instance, out var server) || server == null)
                return true;

            if (!server.AllowJailbirdPassThrough && player.CurrentItem is JailbirdItem jail && jail.IsCharging)
            {
                player.EnableEffect<BarbedWireEffect>(server.EffectIntensity, server.EffectDuration, server.AddEffectDuration);
                jail.Base.SendRpc(JailBase.JailbirdMessageType.ChargeFailed);
                return false;
            }

            if (!server.Allow096ChargePassThrough && player.RoleBase is Scp096Role role && role.StateController.AbilityState == Scp096AbilityState.Charging)
            {
                player.EnableEffect<BarbedWireEffect>(server.EffectIntensity, server.EffectDuration, server.AddEffectDuration);
                role.StateController.AbilityState = Scp096AbilityState.None;
                return false;
            }

            if (server.RoleWhiteList.Contains(player.Role))
                return false;

            return true;
        }
    }
}