// -----------------------------------------------------------------------
// <copyright file="WorkstationSettings.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;
using WorkstationDef = ThaumielMapEditor.API.Blocks.Definitions.Workstation;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{
    public class WorkstationInfo : CustomTextAreaSetting
    {
        public static int SettingId => Main.Instance.Config.WorkstationInfoId;

        public WorkstationInfo() : base(SettingId, string.Empty)
        {
        }

        public override CustomHeader Header => ToolGunHeaders.Workstation;

        protected override bool CanView(Player player) => ObjectSettingsHelper.CanViewServer<WorkstationDef.Server>(player);

        protected override CustomSetting CreateDuplicate() => new WorkstationInfo();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out WorkstationDef.Server? workstation) && workstation != null)
                Content = $"Workstation Settings (Interactions: {(workstation.AllowInteractions ? "Allowed" : "Blocked")})";
        }

        protected override void HandleSettingUpdate()
        {
        }
    }
}