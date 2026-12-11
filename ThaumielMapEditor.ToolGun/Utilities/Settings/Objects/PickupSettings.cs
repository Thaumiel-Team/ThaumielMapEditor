// -----------------------------------------------------------------------
// <copyright file="PickupSettings.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;
using PickupDef = ThaumielMapEditor.API.Blocks.Definitions.Pickup;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{
    public class PickupInfo : CustomTextAreaSetting
    {
        public static int SettingId => Main.Instance.Config.PickupInfoId;

        public PickupInfo() : base(SettingId, string.Empty)
        {
        }

        public override CustomHeader Header => ToolGunHeaders.Pickup;

        protected override bool CanView(Player player) => ObjectSettingsHelper.CanViewServer<PickupDef.Server>(player);

        protected override CustomSetting CreateDuplicate() => new PickupInfo();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out PickupDef.Server? pickup) && pickup != null)
                Content = $"Pickup Settings ({pickup.ItemToSpawn})";
        }

        protected override void HandleSettingUpdate()
        {
        }
    }
}