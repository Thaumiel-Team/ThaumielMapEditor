// -----------------------------------------------------------------------
// <copyright file="PickupExtensions.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Helpers;
using UnityEngine;

namespace ThaumielMapEditor.API.Extensions
{
    public static class PickupExtensions
    {
        public static bool TryFreeze(this Pickup pickup)
        {
            if (pickup == null)
            {
                LogManager.Warn("TryFreeze called with a null pickup.");
                return false;
            }

            if (pickup.PhysicsModule is not PickupStandardPhysics physics)
            {
                LogManager.Warn($"Pickup {pickup.Base.name} does not use PickupStandardPhysics.");
                return false;
            }

            if (physics._freezingMode == PickupStandardPhysics.FreezingMode.NeverFreeze)
            {
                LogManager.Warn($"Pickup {pickup.Base.name} uses NeverFreeze and cannot be frozen.");
                return false;
            }

            physics.Rb.linearVelocity = Vector3.zero;
            physics.Rb.angularVelocity = Vector3.zero;
            physics.Rb.isKinematic = true;

            physics._serverEverDecelerated = true;
            physics.ServerSetSyncData(physics._serverWriteRigidbody);

            LogManager.Debug($"Froze pickup {pickup.Base.name}.");
            return true;
        }

        public static bool TryUnfreeze(this Pickup pickup)
        {
            if (pickup == null)
            {
                LogManager.Warn("TryUnfreeze called with a null pickup.");
                return false;
            }

            if (pickup.PhysicsModule is not PickupStandardPhysics physics)
            {
                LogManager.Warn($"Pickup {pickup.Base.name} does not use PickupStandardPhysics.");
                return false;
            }

            physics.Rb.isKinematic = false;
            physics._serverEverDecelerated = false;
            physics.ServerSetSyncData(physics._serverWriteRigidbody);

            LogManager.Debug($"Unfroze pickup {pickup.Base.name}.");
            return true;
        }
    }
}