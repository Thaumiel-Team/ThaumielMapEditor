// -----------------------------------------------------------------------
// <copyright file="RagdollSettings.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;
using ThaumielMapEditor.API.Blocks.Definitions;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{
    public class RagdollInfo : CustomTextAreaSetting
    {
        public static int SettingId => Main.Instance.Config.RagdollInfoId;

        public RagdollInfo() : base(SettingId, string.Empty)
        {
        }

        public override CustomHeader Header => ToolGunHeaders.Ragdoll;

        protected override bool CanView(Player player) => ObjectSettingsHelper.CanViewServer<RagdollSpawner.Server>(player);

        protected override CustomSetting CreateDuplicate() => new RagdollInfo();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out RagdollSpawner.Server? ragdoll) && ragdoll != null)
                Content = $"Ragdoll Spawner ({ragdoll.RoleType}, {ragdoll.SpawnChance}%)";
        }

        protected override void HandleSettingUpdate()
        {
        }
    }
}