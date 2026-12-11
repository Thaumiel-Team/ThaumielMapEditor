// -----------------------------------------------------------------------
// <copyright file="LightSettings.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;
using UnityEngine;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{
#pragma warning disable CS0618 // Type or member is obsolete

    public class LightShapeSetting : EnumDropdownSetting<LightShape>
#pragma warning restore CS0618 // Type or member is obsolete
    {
        public static int SettingId => Main.Instance.Config.LightShapeSettingId;

        public LightShapeSetting() : base(SettingId, "Light Shape")
        {
        }

        public override CustomHeader Header => ToolGunHeaders.Light;

        protected override bool CanView(Player player) => ToolGunMenu.IsEquipped(player) && ToolGunMenu.IsModifierMenu(player) && ToolGunMenu.TryGetLight(player, out _, out var client) && client != null;

        protected override CustomSetting CreateDuplicate() => new LightShapeSetting();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner == null)
                return;

            if (!ToolGunMenu.TryGetLight(KnownOwner, out _, out var client) || client == null)
                return;

            Base.DefaultOptionIndex = IndexOf(client.Shape);
        }

        protected override void HandleSettingUpdate()
        {
            if (LastUpdateType == SettingResponseType.Initial)
                return;

            if (KnownOwner == null)
                return;

            if (!ToolGunMenu.TryGetLight(KnownOwner, out _, out var client) || client == null)
                return;

            client.Shape = Values[ValidatedSelectedIndex];
        }
    }

    public class LightInnerSpotAngleSetting : CustomSliderSetting
    {
        public static int SettingId => Main.Instance.Config.LightInnerSpotAngleSettingId;

        public LightInnerSpotAngleSetting() : base(SettingId, "Inner Spot Angle", 0f, 179f)
        {
        }

        public override CustomHeader Header => ToolGunHeaders.Light;

        protected override bool CanView(Player player) => ToolGunMenu.IsEquipped(player) && ToolGunMenu.IsModifierMenu(player) && ToolGunMenu.TryGetLight(player, out _, out var client) && client != null;

        protected override CustomSetting CreateDuplicate() => new LightInnerSpotAngleSetting();

        protected override void PersonalizeSetting()
        {
            if (KnownOwner == null)
                return;

            if (!ToolGunMenu.TryGetLight(KnownOwner, out _, out var client) || client == null)
                return;

            DefaultValue = ToolGunMenu.Clamp(client.InnerSpotAngle, 0f, 179f);
        }

        protected override void HandleSettingUpdate()
        {
            if (LastUpdateType == SettingResponseType.Initial)
                return;

            if (KnownOwner == null)
                return;

            if (!ToolGunMenu.TryGetLight(KnownOwner, out _, out var client) || client == null)
                return;

            client.InnerSpotAngle = SelectedValueFloat;
        }
    }
}