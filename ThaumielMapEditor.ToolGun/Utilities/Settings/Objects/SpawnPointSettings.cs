// -----------------------------------------------------------------------
// <copyright file="SpawnPointSettings.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;
using ThaumielMapEditor.API.Blocks.Definitions;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{
    public class SpawnPointInfo : CustomTextAreaSetting
    {
        public static int SettingId => Main.Instance.Config.SpawnPointInfoId;

        public SpawnPointInfo() : base(SettingId, string.Empty)
        {
        }

        public override CustomHeader Header => ToolGunHeaders.SpawnPoint;

        protected override bool CanView(Player player) => ObjectSettingsHelper.CanViewServer<PlayerSpawnPoint.Server>(player);

        protected override CustomSetting CreateDuplicate() => new SpawnPointInfo();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out PlayerSpawnPoint.Server? spawn) && spawn != null)
                Content = $"Spawn Point (Chance: {spawn.Chance}%, Roles: {spawn.AllowedRoles.Count})";
        }

        protected override void HandleSettingUpdate()
        {
        }
    }
}