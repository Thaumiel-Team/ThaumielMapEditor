// -----------------------------------------------------------------------
// <copyright file="ToolGunUI.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using DisplayKit.Elements;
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
        private DisplayElement SelectionRow { get; set; }
        private DisplayText SelectionType { get; set; }
        private DisplayText SelectionName { get; set; }
        private DisplayElement PositionRow { get; set; }
        private DisplayText PositionValue { get; set; }
        private DisplayElement SpawnRow { get; set; }
        private DisplayText SpawnType { get; set; }
        private DisplayText SpawnVariant { get; set; }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

        private const float FontSize = 22f;
        private const int MaxNameLength = 64;
        private const float CanvasLeftPercent = 2f;
        private const float CanvasTopPercent = 10f;

        private DisplayCanvas? Canvas { get; set; }
        private bool SelectionIsNone { get; set; }
        private bool UpdateNeeded { get; set; } = true;

        private Vector3 PrevPos { get; set; }
        private Quaternion PrevRot { get; set; }
        private Room? PrevRoom { get; set; }
        private ObjectType PrevType { get; set; }
        private ServerObject? PrevSelectedServer { get; set; }
        private ClientObject? PrevSelectedClient { get; set; }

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

            DisplayElement container = Canvas
                .AddElement()
                .PositionAbsolute()
                .PlaceTopLeft(Length.Percent(CanvasTopPercent), Length.Percent(CanvasLeftPercent))
                .FlexColumn();

            RoomRow = container.AddElement().FlexRow();
            RoomRow.AddText("Room Local Pos - ", Color.white, FontSize);
            RoomValue = RoomRow.AddText(string.Empty, Color.yellow, FontSize);

            SelectionRow = container.AddElement().FlexRow();
            SelectionRow.AddText("Selected ", Color.white, FontSize);
            SelectionType = SelectionRow.AddText(string.Empty, Color.yellow, FontSize);
            SelectionName = SelectionRow.AddText(string.Empty, Color.yellow, FontSize);

            PositionRow = container.AddElement().FlexRow();
            PositionRow.AddText("Pos - ", Color.white, FontSize);
            PositionValue = PositionRow.AddText(string.Empty, Color.yellow, FontSize);

            SpawnRow = container.AddElement().FlexRow();
            SpawnRow.AddText("Spawning Type - ", Color.white, FontSize);
            SpawnType = SpawnRow.AddText(string.Empty, Color.yellow, FontSize);
            SpawnVariant = SpawnRow.AddText(string.Empty, Color.yellow, FontSize);

            SelectionIsNone = false;
            RefreshCanvas();
            Canvas.Spawn(Player);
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
            RoomRow.WithDisplayStyle(hasRoom);

            if (hasRoom)
                SetText(RoomValue, PrevRoom!.LocalPosition(PrevPos).ToString());
        }

        private void RefreshSelection()
        {
            if (Settings.SelectedServer is { } server)
            {
                SetSelectionType($"[Server] {server.ObjectType}", none: false);

                string name = string.IsNullOrEmpty(server.Name) ? $"net {server.NetId}" : ToolGunMenu.SanitizeDisplayText(server.Name, MaxNameLength);
                SetText(SelectionName, string.IsNullOrEmpty(name) ? string.Empty : $" {name}");
                PositionRow.WithDisplayStyle(true);
                SetText(PositionValue, FormatPosition(server.Position));
            }
            else if (Settings.SelectedClient is { } client)
            {
                string name = client switch
                {
                    Primitive.Client prim when !string.IsNullOrEmpty(prim.Name) => ToolGunMenu.SanitizeDisplayText(prim.Name, MaxNameLength),
                    Capybara.Client capy when !string.IsNullOrEmpty(capy.Name) => ToolGunMenu.SanitizeDisplayText(capy.Name, MaxNameLength),
                    ClutterDef.Client clutter when !string.IsNullOrEmpty(clutter.Name) => ToolGunMenu.SanitizeDisplayText(clutter.Name, MaxNameLength),
                    CullingParent.Client culling when !string.IsNullOrEmpty(culling.Name) => ToolGunMenu.SanitizeDisplayText(culling.Name, MaxNameLength),
                    TextToyDef.Client text => $"Text_{text.ObjectId}",
                    LightDef.Client => $"Light_{client.ObjectId}",
                    _ => $"id {client.ObjectId}",
                };

                SetSelectionType($"[Client] {client.ObjectType}", none: false);

                if (string.IsNullOrEmpty(name))
                    name = $"id {client.ObjectId}";

                SetText(SelectionName, $" {name}");
                PositionRow.WithDisplayStyle(true);
                SetText(PositionValue, FormatPosition(client.Position));
            }
            else
            {
                SetSelectionType("none", none: true);
                SetText(SelectionName, string.Empty);
                PositionRow.WithDisplayStyle(false);
            }
        }

        private void RefreshSpawnType()
        {
            SetText(SpawnType, Settings.SelectedObjectType.ToString());
            SetText(SpawnVariant, Settings.SpawnVariantLabel());
        }

        private void SetSelectionType(string value, bool none)
        {
            SetText(SelectionType, value);

            if (SelectionIsNone == none)
                return;

            SelectionIsNone = none;
            SelectionType.Text.Color(none ? Color.grey : Color.yellow);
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

            return $"{FormatFloat(position.x)}, {FormatFloat(position.y)}, {FormatFloat(position.z)} ({FormatFloat(distance)}m)";
        }

        private static void SetText(DisplayText text, string value)
        {
            if (text.Content != value)
                text.Content = value;
        }

        private static string FormatFloat(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? "---" : value.ToString("F1");
    }
}