// -----------------------------------------------------------------------
// <copyright file="ToolGunUI.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using DisplayKit.Elements;
using DisplayKit.Enums;
using LabApi.Features.Extensions.DisplayKit;
using LabApi.Features.Wrappers;
using ThaumielMapEditor.API.Blocks;
using ThaumielMapEditor.API.Blocks.Definitions;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.ToolGun.Utilities.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using static ThaumielMapEditor.API.Extensions.RoomExtensions;
using LightDef = ThaumielMapEditor.API.Blocks.Definitions.Light;
using TextToyDef = ThaumielMapEditor.API.Blocks.Definitions.TextToy;
using ClutterDef = ThaumielMapEditor.API.Blocks.Definitions.Clutter;

namespace ThaumielMapEditor.ToolGun.Utilities
{
    public class ToolGunUI : MonoBehaviour
    {
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public Player Player { get; set; }
        public ToolGun ToolGun { get; set; }
        public ToolGunSettings Settings { get; set; }
        private DisplayElement RoomRow { get; set; }
        private DisplayText RoomValue { get; set; }
        private DisplayElement PositionRow { get; set; }
        private DisplayText PositionValue { get; set; }
        private DisplayElement SelectionBadge { get; set; }
        private DisplayText SelectionBadgeText { get; set; }
        private DisplayText SelectionType { get; set; }
        private DisplayText SelectionName { get; set; }
        private DisplayElement SpawnVariantRow { get; set; }
        private DisplayText SpawnType { get; set; }
        private DisplayText SpawnVariant { get; set; }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

        private const float FontSize = 18f;
        private const float LabelFontSize = 12f;
        private const float SectionFontSize = 11f;
        private const float HeaderFontSize = 20f;
        private const float BadgeFontSize = 11f;
        private const float LabelWidth = 84f;
        private const int MaxNameLength = 64;
        private const float CanvasLeftPercent = 2f;
        private const float CanvasTopPercent = 10f;

        private static readonly Color PanelColor = new(0.055f, 0.065f, 0.085f, 0.88f);
        private static readonly Color PanelBorderColor = new(0.32f, 0.36f, 0.44f, 0.65f);
        private static readonly Color AccentColor = new(1f, 0.79f, 0.24f, 1f);
        private static readonly Color LabelColor = new(0.61f, 0.67f, 0.77f, 1f);
        private static readonly Color ValueColor = new(0.95f, 0.97f, 1f, 1f);
        private static readonly Color SecondaryValueColor = new(0.78f, 0.83f, 0.91f, 1f);
        private static readonly Color MutedValueColor = new(0.53f, 0.58f, 0.67f, 1f);
        private static readonly Color SectionTitleColor = new(0.86f, 0.90f, 0.96f, 0.95f);
        private static readonly Color DividerColor = new(0.42f, 0.47f, 0.56f, 0.38f);
        private static readonly Color ServerBadgeBackground = new(0.22f, 0.48f, 0.92f, 0.35f);
        private static readonly Color ServerBadgeText = new(0.68f, 0.84f, 1f, 1f);
        private static readonly Color ClientBadgeBackground = new(0.18f, 0.68f, 0.48f, 0.35f);
        private static readonly Color ClientBadgeText = new(0.68f, 0.96f, 0.82f, 1f);
        private static readonly Color NoneBadgeBackground = new(0.42f, 0.46f, 0.53f, 0.35f);
        private static readonly Color NoneBadgeText = new(0.72f, 0.75f, 0.81f, 1f);

        private DisplayCanvas? Canvas { get; set; }
        private SelectionKind? DisplayedSelectionKind { get; set; }
        private bool? DisplayedHasRoom { get; set; }
        private bool? DisplayedHasVariant { get; set; }
        private bool UpdateNeeded { get; set; } = true;

        private Vector3 PrevPos { get; set; }
        private Quaternion PrevRot { get; set; }
        private Room? PrevRoom { get; set; }
        private ObjectType PrevType { get; set; }
        private ServerObject? PrevSelectedServer { get; set; }
        private ClientObject? PrevSelectedClient { get; set; }

        private enum SelectionKind
        {
            None,
            Server,
            Client,
        }

        public void Init(Player player, ToolGun toolgun, ToolGunSettings settings)
        {
            Player = player;
            ToolGun = toolgun;
            Settings = settings;
            PrevPos = player.Position;
            PrevRot = player.Rotation;
            PrevRoom = player.Room;
            PrevType = settings.SelectedObjectType;
            PrevSelectedServer = settings.SelectedServer;
            PrevSelectedClient = settings.SelectedClient;
            UpdateNeeded = true;
            BuildCanvas();
        }

        private void OnDisable()
        {
            DestroyCanvas();
        }

        private void OnDestroy()
        {
            DestroyCanvas();
        }

        private void Update()
        {
            if (Player.CurrentItem == null)
                return;

            if (!Player.IsAlive)
                return;

            if (!UpdateNeeded)
                UpdateNeeded = Player.Position != PrevPos || Player.Rotation != PrevRot || Player.Room != PrevRoom || Settings.SelectedObjectType != PrevType || Settings.SelectedServer != PrevSelectedServer || Settings.SelectedClient != PrevSelectedClient;

            if (!UpdateNeeded)
                return;

            UpdateNeeded = false;
            PrevPos = Player.Position;
            PrevRot = Player.Rotation;
            PrevRoom = Player.Room;
            PrevType = Settings.SelectedObjectType;
            PrevSelectedServer = Settings.SelectedServer;
            PrevSelectedClient = Settings.SelectedClient;
            RefreshCanvas();
        }

        private void BuildCanvas()
        {
            DestroyCanvas();

            Canvas = DisplayCanvas.CreateFullscreen();

            DisplayElement panel = Canvas
                .AddElement()
                .PositionAbsolute()
                .PlaceTopLeft(Length.Percent(CanvasTopPercent), Length.Percent(CanvasLeftPercent))
                .FlexColumn()
                .WithWidth(Length.Percent(30f))
                .WithMinWidth(360f)
                .WithMaxWidth(560f)
                .WithPadding(14f, 16f)
                .WithBackground(PanelColor)
                .WithBorder(1f, PanelBorderColor)
                .WithBorderLeft(3f, AccentColor)
                .WithBorderRadius(6f);

            BuildHeader(panel);

            AddSectionHeader(panel, "SELECTION", false);

            DisplayElement targetRow = AddRow(panel, "TARGET");
            DisplayElement targetValue = targetRow.AddElement()
                .FlexRow()
                .AlignItemsCenter()
                .WithFlexGrow(1f)
                .WithFlexShrink(1f)
                .WithOverflow(Overflow.Hidden);

            SelectionBadge = targetValue.AddElement()
                .FlexRow()
                .AlignItemsCenter()
                .WithPadding(1f, 6f)
                .WithBorderRadius(3f)
                .WithMarginRight(6f)
                .WithBackground(NoneBadgeBackground)
                .WithFlexShrink(0f);

            SelectionBadgeText = SelectionBadge.AddText("NONE", NoneBadgeText, BadgeFontSize, FontType.RobotoBold).WithLetterSpacing(0.5f);
            SelectionType = targetValue.AddText(string.Empty, ValueColor, FontSize, FontType.RobotoMedium).WithFlexShrink(0f);
            SelectionName = targetValue.AddText(string.Empty, AccentColor, FontSize, FontType.RobotoRegular)
                .WithMarginLeft(5f)
                .WithFlexShrink(1f)
                .WithTextWrap(WhiteSpace.NoWrap)
                .WithTextOverflow(TextOverflow.Ellipsis);

            PositionRow = AddRow(panel, "POSITION");
            PositionValue = AddRowValue(PositionRow, FontType.RobotoMonoRegular, ValueColor);

            RoomRow = AddRow(panel, "ROOM");
            RoomValue = AddRowValue(RoomRow, FontType.RobotoMonoRegular, SecondaryValueColor);

            AddSectionHeader(panel, "SPAWNING", true);

            DisplayElement spawnTypeRow = AddRow(panel, "TYPE");
            SpawnType = AddRowValue(spawnTypeRow, FontType.RobotoMedium, AccentColor);

            SpawnVariantRow = AddRow(panel, "VARIANT");
            SpawnVariant = AddRowValue(SpawnVariantRow, FontType.RobotoMonoRegular, SecondaryValueColor);

            DisplayedSelectionKind = null;
            DisplayedHasRoom = null;
            DisplayedHasVariant = null;
            UpdateNeeded = true;

            RefreshCanvas();
            Canvas.Spawn(Player);
        }

        private static void BuildHeader(DisplayElement panel)
        {
            DisplayElement header = panel.AddElement()
                .FlexRow()
                .AlignItemsCenter()
                .WithMarginBottom(7f);

            header.AddElement()
                .WithWidth(4f)
                .WithHeight(18f)
                .WithMarginRight(8f)
                .WithBackground(AccentColor)
                .WithBorderRadius(2f)
                .WithFlexShrink(0f);

            header.AddText("TOOLGUN", AccentColor, HeaderFontSize, FontType.RobotoBold)
                .WithLetterSpacing(1.1f)
                .WithFlexShrink(0f);

            header.AddElement()
                .WithFlexGrow(1f);

            panel.AddElement()
                .WithHeight(1f)
                .WithBackground(DividerColor)
                .WithMarginBottom(9f);
        }

        private static void AddSectionHeader(DisplayElement panel, string title, bool spaced)
        {
            DisplayElement row = panel.AddElement()
                .FlexRow()
                .AlignItemsCenter()
                .WithMarginBottom(6f);

            if (spaced)
                row = row.WithMarginTop(8f);

            row.AddText(title, SectionTitleColor, SectionFontSize, FontType.RobotoBold)
                .WithLetterSpacing(1.2f)
                .WithFlexShrink(0f);

            row.AddElement()
                .WithHeight(1f)
                .WithMarginLeft(8f)
                .WithBackground(DividerColor);
        }

        private static DisplayElement AddRow(DisplayElement parent, string label)
        {
            DisplayElement row = parent.AddElement()
                .FlexRow()
                .AlignItemsCenter()
                .WithMarginBottom(4f);

            row.AddText(label, LabelColor, LabelFontSize, FontType.RobotoMedium)
                .WithWidth(LabelWidth)
                .WithLetterSpacing(0.4f)
                .WithFlexShrink(0f);

            return row;
        }

        private static DisplayText AddRowValue(DisplayElement row, FontType font, Color color)
        {
            return row.AddText(string.Empty, color, FontSize, font)
                .WithFlexGrow(1f)
                .WithFlexShrink(1f)
                .WithTextWrap(WhiteSpace.NoWrap)
                .WithTextOverflow(TextOverflow.Ellipsis)
                .WithOverflow(Overflow.Hidden);
        }

        private void DestroyCanvas()
        {
            if (Canvas == null)
                return;

            Canvas.Destroy();
            Canvas = null;
        }

        private void RefreshCanvas()
        {
            if (Canvas == null)
                return;

            RefreshRoom();
            RefreshSelection();
            RefreshSpawnType();
        }

        private void RefreshRoom()
        {
            bool hasRoom = PrevRoom != null;

            if (DisplayedHasRoom != hasRoom)
            {
                DisplayedHasRoom = hasRoom;
                RoomRow.WithDisplayStyle(hasRoom);
            }

            if (hasRoom)
                SetText(RoomValue, FormatVector(PrevRoom!.LocalPosition(PrevPos)));
        }

        private void RefreshSelection()
        {
            SelectionKind kind;
            string badge;
            string type;
            string name;

            if (Settings.SelectedServer is { } server)
            {
                kind = SelectionKind.Server;
                badge = "SERVER";
                type = server.ObjectType.ToString();
                name = string.IsNullOrEmpty(server.Name)
                    ? $"net {server.NetId}"
                    : ToolGunMenu.SanitizeDisplayText(server.Name, MaxNameLength);

                if (string.IsNullOrEmpty(name))
                    name = $"net {server.NetId}";

                SetText(PositionValue, FormatPosition(server.Position));
            }
            else if (Settings.SelectedClient is { } client)
            {
                kind = SelectionKind.Client;
                badge = "CLIENT";
                type = client.ObjectType.ToString();
                name = client switch
                {
                    Primitive.Client prim when !string.IsNullOrEmpty(prim.Name) => ToolGunMenu.SanitizeDisplayText(prim.Name, MaxNameLength),
                    Capybara.Client capy when !string.IsNullOrEmpty(capy.Name) => ToolGunMenu.SanitizeDisplayText(capy.Name, MaxNameLength),
                    ClutterDef.Client clutter when !string.IsNullOrEmpty(clutter.Name) => ToolGunMenu.SanitizeDisplayText(clutter.Name, MaxNameLength),
                    CullingParent.Client culling when !string.IsNullOrEmpty(culling.Name) => ToolGunMenu.SanitizeDisplayText(culling.Name, MaxNameLength),
                    TextToyDef.Client text => $"Text_{text.ObjectId}",
                    LightDef.Client => $"Light_{client.ObjectId}",
                    _ => $"id {client.ObjectId}",
                };

                if (string.IsNullOrEmpty(name))
                    name = $"id {client.ObjectId}";

                SetText(PositionValue, FormatPosition(client.Position));
            }
            else
            {
                kind = SelectionKind.None;
                badge = "NONE";
                type = "No target selected";
                name = string.Empty;
            }

            ApplySelectionKind(kind);
            SetText(SelectionBadgeText, badge);
            SetText(SelectionType, type);
            SetText(SelectionName, name);
        }

        private void ApplySelectionKind(SelectionKind kind)
        {
            if (DisplayedSelectionKind == kind)
                return;

            DisplayedSelectionKind = kind;
            PositionRow.WithDisplayStyle(kind != SelectionKind.None);

            switch (kind)
            {
                case SelectionKind.Server:
                    SelectionBadge.WithBackground(ServerBadgeBackground);
                    SelectionBadgeText.WithTextColor(ServerBadgeText);
                    SelectionType.WithTextColor(ValueColor);
                    break;

                case SelectionKind.Client:
                    SelectionBadge.WithBackground(ClientBadgeBackground);
                    SelectionBadgeText.WithTextColor(ClientBadgeText);
                    SelectionType.WithTextColor(ValueColor);
                    break;

                default:
                    SelectionBadge.WithBackground(NoneBadgeBackground);
                    SelectionBadgeText.WithTextColor(NoneBadgeText);
                    SelectionType.WithTextColor(MutedValueColor);
                    break;
            }
        }

        private void RefreshSpawnType()
        {
            SetText(SpawnType, Settings.SelectedObjectType.ToString());

            string variant = Settings.SpawnVariantLabel().Trim(' ', '(', ')');
            bool hasVariant = !string.IsNullOrEmpty(variant);

            if (DisplayedHasVariant != hasVariant)
            {
                DisplayedHasVariant = hasVariant;
                SpawnVariantRow.WithDisplayStyle(hasVariant);
            }

            if (hasVariant)
                SetText(SpawnVariant, variant);
        }

        private string FormatPosition(Vector3 position)
        {
            float distance;

            try
            {
                distance = Vector3.Distance(Player.Position, position);
            }
            catch
            {
                distance = float.NaN;
            }

            return $"{FormatVector(position)}  \u00B7  {FormatFloat(distance)} m";
        }

        private static string FormatVector(Vector3 value) =>
            $"{FormatFloat(value.x)}, {FormatFloat(value.y)}, {FormatFloat(value.z)}";

        private static void SetText(DisplayText text, string value)
        {
            if (text.Content != value)
                text.Content = value;
        }

        private static string FormatFloat(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? "---" : value.ToString("F1");
    }
}