// -----------------------------------------------------------------------
// <copyright file="InteractableTrigger.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using LabApi.Features.Wrappers;
using MEC;
// using SecretLabNAudio.Core;
// using SecretLabNAudio.Core.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Blocks;
using ThaumielMapEditor.API.Blocks.Definitions;
using ThaumielMapEditor.API.Components.Tools.Helpers;
using ThaumielMapEditor.API.Data;
using ThaumielMapEditor.API.Enums;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Helpers.BlockParser;
using ThaumielMapEditor.API.Serialization;
using ThaumielMapEditor.Commands;
using ThaumielMapEditor.HarmonyPatches;
using static AdminToys.InvisibleInteractableToy;
using static ThaumielMapEditor.API.Components.Tools.Helpers.RunCommand;
using LabWarhead = LabApi.Features.Wrappers.Warhead;
using Warhead = ThaumielMapEditor.API.Components.Tools.Helpers.Warhead;
using YamlDotNet.Serialization;
using DrawableLine;
using ThaumielMapEditor.API.Extensions;
using InteractableDef = ThaumielMapEditor.API.Blocks.Definitions.Interactable;

namespace ThaumielMapEditor.API.Components.Tools
{
    [GitBookPage("Components/Tools/InteractableTrigger")]
    public class InteractableTrigger : ToolBase
    {
        [YamlMember(Alias = "Bounds")]
        [BinaryProperty(Name = "Bounds")]
        public Vector3 Bounds { get; set; }

        [YamlMember(Alias = "InteractionTime")]
        [BinaryProperty(Name = "InteractionTime")]
        public float InteractionTime { get; set; }

        [YamlMember(Alias = "Shape")]
        [BinaryProperty(Name = "Shape")]
        public ColliderShape Shape { get; set; }

        [YamlMember(Alias = "OnInteracted")]
        [BinaryProperty(Name = "OnInteracted")]
        public Classes OnInteracted { get; set; } = new();

        [YamlMember(Alias = "OnInteractionDenied")]
        [BinaryProperty(Name = "OnInteractionDenied")]
        public Classes OnInteractionDenied { get; set; } = new();

        [YamlMember(Alias = "OnSpawned")]
        [BinaryProperty(Name = "OnSpawned")]
        public Classes OnSpawned { get; set; } = new();

        [YamlMember(Alias = "OnDestroyed")]
        [BinaryProperty(Name = "OnDestroyed")]
        public Classes OnDestroyed { get; set; } = new();

        [YamlMember(Alias = "Permission")]
        [BinaryProperty(Name = "Permission")]
        public Permission Permissions { get; set; } = new();

#pragma warning disable CS8618
        public InteractableDef.Server Interactable;
#pragma warning restore CS8618

        public override ToolType Type => ToolType.InteractableTrigger;

        public override void Init(ServerObject obj, SchematicData schem, Dictionary<string, object> properties)
        {
            base.Init(obj, schem, properties);
            Interactable = new()
            {
                Rotation = obj.Object!.transform.localRotation,
                Shape = Shape,
                Scale = Bounds,
                IsLocked = false,
                InteractionDuration = InteractionTime,
                Permissions = Permissions.KeycardPermissions,
                AllowedRoles = Permissions.AllowedRoles
            };

            Interactable.SpawnObject(schem);
            Interactable.Object?.transform.SetParent(obj.Object?.transform, false);
            Interactable.Object?.transform.localPosition = Vector3.zero;
            InteractableDef.Server.OnInteracted += Interacted;
            InteractableDef.Server.OnSearched += Interacted;
            InteractToyValidatePatch.OnDenied += Denied;
            ExecuteLifecycleBlocks(OnSpawned, EventType.OnSpawned, "spawn");
        }

        protected override void OnDestroy()
        {
            InteractableDef.Server.OnInteracted -= Interacted;
            InteractableDef.Server.OnSearched -= Interacted;
            InteractToyValidatePatch.OnDenied -= Denied;
            if (OnInteracted.Blocky is { Count: > 0 })
            {
                foreach (BlockyPayload blocky in OnInteracted.Blocky)
                {
                    if (blocky == null)
                        continue;

                    try
                    {
                        Schematic?.Executor?.Execute(ArgumentsParser.Load(blocky), null!, EventType.OnDestroyed);
                    }
                    catch (Exception ex)
                    {
                        LogManager.Error($"InteractableTrigger OnInteracted cleanup failed: {ex.Message}");
                    }
                }
            }

            if (OnInteractionDenied.Blocky is { Count: > 0 })
            {
                foreach (BlockyPayload blocky in OnInteractionDenied.Blocky)
                {
                    if (blocky == null)
                        continue;

                    try
                    {
                        Schematic?.Executor?.Execute(ArgumentsParser.Load(blocky), null, EventType.OnDestroyed);
                    }
                    catch (Exception ex)
                    {
                        LogManager.Error($"InteractableTrigger OnDenied cleanup failed: {ex.Message}");
                    }
                }
            }

            ExecuteLifecycleBlocks(OnSpawned, EventType.OnDestroyed, "OnSpawned cleanup");
            ExecuteLifecycleBlocks(OnDestroyed, EventType.OnDestroyed, "OnDestroyed cleanup");

            try
            {
                if (Interactable != null && Schematic != null)
                    Interactable.DestroyObject(Schematic);
            }
            catch (Exception ex)
            {
                LogManager.Error($"Failed to destroy ghost interactable: {ex.Message}");
            }

            base.OnDestroy();
        }

        private void Denied(InteractableDef.Server obj, Player player)
        {
            if (obj != Interactable)
                return;

            HandleAnimation(OnInteractionDenied, player);
            HandleEffect(OnInteractionDenied, player);
            HandleCommand(OnInteractionDenied, player);
            HandleAudio(OnInteractionDenied, player);
            HandleWarhead(OnInteractionDenied, player);
            HandleCassie(OnInteractionDenied, player);
            HandleBlocks(OnInteractionDenied, player, EventType.OnInteractionDenied);
        }

        public void Interacted(InteractableDef.Server obj, Player player)
        {
            if (obj != Interactable)
                return;

            HandleAnimation(OnInteracted, player);
            HandleEffect(OnInteracted, player);
            HandleCommand(OnInteracted, player);
            HandleAudio(OnInteracted, player);
            HandleWarhead(OnInteracted, player);
            HandleCassie(OnInteracted, player);
            HandleBlocks(OnInteracted, player, EventType.OnInteraction);
        }

        private void HandleBlocks(Classes classes, Player player, EventType eventType)
        {
            foreach (BlockyPayload blocky in classes.Blocky)
            {
                ScriptProgram blocks = ArgumentsParser.Load(blocky);
                Schematic?.Executor?.Execute(blocks, player, eventType);
            }
        }

        private void ExecuteLifecycleBlocks(Classes classes, EventType eventType, string context)
        {
            if (classes?.Blocky is not { Count: > 0 })
                return;

            foreach (BlockyPayload blocky in classes.Blocky)
            {
                if (blocky == null)
                    continue;

                try
                {
                    Schematic?.Executor?.Execute(ArgumentsParser.Load(blocky), null!, eventType);
                }
                catch (Exception ex)
                {
                    LogManager.Error($"InteractableTrigger {context} failed: {ex.Message}");
                }
            }
        }

        private void HandleCassie(Classes classes, Player player)
        {
            foreach (SendCassieMessage message in classes.SendCassieMessage)
            {
                message.ValidateLines();
                Announcer.Message(message.Message, message.CustomSubtitles, message.PlayBackground, message.Priority, message.GlitchScale);
            }
        }

        private void HandleWarhead(Classes classes, Player player)
        {
            foreach (Warhead warhead in classes.Warhead)
            {
                switch (warhead.Action)
                {
                    case WarheadAction.Start:
                        LabWarhead.Start(suppressSubtitles: warhead.SuppressSubtitles, activator: player);
                        break;

                    case WarheadAction.Stop:
                        LabWarhead.Stop(activator: player);
                        break;
                    
                    case WarheadAction.Detonate:
                        LabWarhead.Detonate();
                        break;

                    case WarheadAction.Lock:
                        LabWarhead.IsLocked = true;
                        break;

                    case WarheadAction.Unlock:
                        LabWarhead.IsLocked = false;
                        break;

                    case WarheadAction.Disable:
                        LabWarhead.LeverStatus = false;
                        break;

                    case WarheadAction.Enable:
                        LabWarhead.LeverStatus = true;
                        break;
                }
            }
        }

        private void HandleAnimation(Classes classes, Player player)
        {
            foreach (PlayAnimation play in classes.PlayAnimation)
            {
                Schematic?.AnimationController.Play(play.ResolvedAnimationName);
            }
        }

        private void HandleEffect(Classes classes, Player player)
        {
            foreach (GiveEffect give in classes.GiveEffect)
            {
                if (!player.TryGetEffect(give.Effect.ToString(), out var effectBase))
                {
                    LogManager.Warn($"Invalid EffectType {give.Effect} for player {player.DisplayName} - {player.PlayerId}");
                    continue;
                }

                player.AddEffectCache(effectBase);
                player.EnableEffect(effectBase, (byte)give.Intensity, give.Duration, true);
            }

            foreach (RemoveEffect remove in classes.RemoveEffect)
            {
                if (!player.TryGetEffect(remove.Effect.ToString(), out var effectBase))
                {
                    LogManager.Warn($"Invalid EffectType {remove.Effect} for player {player.DisplayName} - {player.PlayerId}");
                    continue;
                }

                player.DisableEffect(effectBase);
                if (player.TryGetFromEffectCache(effectBase, out var effect) && effect != null)
                {
                    Timing.CallDelayed(Timing.WaitForOneFrame, () =>
                    {
                        player.EnableEffect(effect, effect._intensity, effect._duration);
                    });
                }
            }
        }

        private void HandleCommand(Classes classes, Player player)
        {
            foreach (RunCommand command in classes.RunCommand)
            {
                string commandText = command.Command
                    .Replace("%id%", player.PlayerId.ToString())
                    .Replace("%name%", player.DisplayName)
                    .Replace("%userid%", player.UserId)
                    .Replace("%role%", player.Role.ToString())
                    .Replace("%health%", player.Health.ToString())
                    .Replace("%maxhealth%", player.MaxHealth.ToString())
                    .Replace("%room%", player.Room?.Name.ToString())
                    .Replace("%position%", player.Position.ToString().Trim('(', ')'));

                switch (command.Type)
                {
                    case CommandType.Client:
                        Server.RunCommand($".{commandText}", new SilentCommandSender());
                        break;
                    
                    case CommandType.Console:
                        Server.RunCommand($"{commandText}", new SilentCommandSender());
                        break;
                    
                    case CommandType.RemoteAdmin:
                        Server.RunCommand($"/{commandText}", new SilentCommandSender());
                        break;
                }
            }
        }

        private void HandleAudio(Classes classes, Player player)
        {
/*
            string? audioPath = Main.Instance?.Config?.AudioPath;
            foreach (PlayAudio play in classes.PlayAudio)
            {
                if (string.IsNullOrEmpty(play.Path))
                    continue;

                if (play.Path.Contains(".."))
                {
                    LogManager.Warn($"Blocked audio path traversal attempt: '{play.Path}'.");
                    continue;
                }

                AudioPlayer audioPlayer = AudioPlayer.CreateDefault(parent: transform);
                audioPlayer.WithMinDistance(play.MinDistance);
                audioPlayer.WithMaxDistance(play.MaxDistance);
                audioPlayer.WithSpatial(play.IsSpatial);
                try
                {
                    if (IsLocalFile(play.Path) && !string.IsNullOrEmpty(audioPath))
                    {
                        audioPlayer.UseFile(Path.Combine(audioPath, play.Path), volume: play.Volume);
                    }
                    else if (!IsLocalFile(play.Path))
                    {
                        audioPlayer.UseFile(play.Path, volume: play.Volume);
                    }
                    else
                        LogManager.Warn($"AudioPath is not configured; skipping local audio '{play.Path}'.");
                }
                catch (Exception ex)
                {
                    LogManager.Error($"Failed to play audio '{play.Path}': {ex.Message}");
                }
            }
*/
        }

        public void DrawLines()
        {
            if (Interactable?.Base?._collider == null)
                return;

            DrawableLines.GenerateBounds(Interactable.Base._collider.bounds);
        }
    }
}