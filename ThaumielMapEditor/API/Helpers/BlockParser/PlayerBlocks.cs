// -----------------------------------------------------------------------
// <copyright file="PlayerBlocks.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Linq;
using System.Reflection;
using HarmonyLib;
using InventorySystem.Items;
using LabApi.Features.Wrappers;
using PlayerRoles;
using ThaumielMapEditor.API.Blocks;
using UnityEngine;

namespace ThaumielMapEditor.API.Helpers.BlockParser
{
    public class PlayerGetPropertyBlock : BlockBase
    {
        public string Property { get; set; } = string.Empty;

        public override object? ReturnExecute()
            => GetProperty(ResolveTarget());

        public override object? ReturnExecute(object obj)
            => GetProperty(ResolveTarget(obj));

        private object GetProperty(object? obj)
        {
            if (obj is not Player player)
            {
                LogManager.Warn("obj is not a Player.");
                return null!;
            }

            if (string.IsNullOrEmpty(Property))
                return null!;

#pragma warning disable CS8603
            return Property switch
            {
                "Rotation" => player.Rotation,
                "LookRotation" => player.LookRotation,
                "Scale" => player.Scale,
                "Position" => player.Position,
                "Gravity" => player.Gravity,
                "Velocity" => player.Velocity,
                "Role" => player.Role,
                "RoleBase" => player.RoleBase,
                "Team" => player.Team,
                "Faction" => player.Faction,
                "PlayerId" => player.PlayerId,
                "NetworkId" => player.NetworkId,
                "LifeId" => player.LifeId,
                "UnitId" => player.UnitId,
                "Name" => player.Nickname,
                "DisplayName" => player.DisplayName,
                "LogName" => player.LogName,
                "UserID" => player.UserId,
                "UserId" => player.UserId,
                "CustomInfo" => player.CustomInfo,
                "InfoArea" => player.InfoArea,
                "GameObject" => player.GameObject,
                "ReferenceHub" => player.ReferenceHub,
                "ReadyList" => Player.ReadyList,
                "Health" => player.Health,
                "MaxHealth" => player.MaxHealth,
                "ArtificialHealth" => player.ArtificialHealth,
                "MaxArtificialHealth" => player.MaxArtificialHealth,
                "HumeShield" => player.HumeShield,
                "MaxHumeShield" => player.MaxHumeShield,
                "HumeShieldRegenRate" => player.HumeShieldRegenRate,
                "HumeShieldRegenCooldown" => player.HumeShieldRegenCooldown,
                "StaminaRemaining" => player.StaminaRemaining,
                "Emotion" => player.Emotion,
                "GroupColor" => player.GroupColor,
                "GroupName" => player.GroupName,
                "UserGroup" => player.UserGroup,
                "PermissionsGroupName" => player.PermissionsGroupName,
                "RemoteAdminAccess" => player.RemoteAdminAccess,
                "DoNotTrack" => player.DoNotTrack,
                "IsAlive" => player.IsAlive,
                "IsNpc" => player.IsNpc,
                "IsHost" => player.IsHost,
                "IsPlayer" => player.IsPlayer,
                "IsDummy" => player.IsDummy,
                "IsDestroyed" => player.IsDestroyed,
                "IsReady" => player.IsReady,
                "IsOverwatchEnabled" => player.IsOverwatchEnabled,
                "IsSpectatable" => player.IsSpectatable,
                "IsInventoryFull" => player.IsInventoryFull,
                "IsWithoutItems" => player.IsWithoutItems,
                "IsOutOfAmmo" => player.IsOutOfAmmo,
                "IsDisarmed" => player.IsDisarmed,
                "IsMuted" => player.IsMuted,
                "IsIntercomMuted" => player.IsIntercomMuted,
                "IsUsingRadio" => player.IsUsingRadio,
                "IsSpeaking" => player.IsSpeaking,
                "IsGlobalModerator" => player.IsGlobalModerator,
                "IsNorthwoodStaff" => player.IsNorthwoodStaff,
                "IsTMEContributer" => !string.IsNullOrEmpty(player.UserId) && CreditHelper.Credits.ContainsKey(CreditHelper.ParseId(player)),
                "IsBypassEnabled" => player.IsBypassEnabled,
                "IsGodModeEnabled" => player.IsGodModeEnabled,
                "IsNoclipEnabled" => player.IsNoclipEnabled,
                "HasReservedSlot" => player.HasReservedSlot,
                "IsSCP" => player.IsSCP,
                "IsHuman" => player.IsHuman,
                "IsNTF" => player.IsNTF,
                "IsChaos" => player.IsChaos,
                "IsTutorial" => player.IsTutorial,
                "DisarmedBy" => player.DisarmedBy,
                "CurrentlySpectating" => player.CurrentlySpectating,
                "CurrentSpectators" => player.CurrentSpectators,
                "CurrentItem" => player.CurrentItem,
                "ActiveEffects" => player.ActiveEffects,
                "Room" => player.Room,
                "Zone" => player.Zone,
                "Items" => player.Items,
                "Ammo" => player.Ammo,
                _ => LogUnknownProperty(Property)
            };
#pragma warning restore CS8603
        }

        private static object LogUnknownProperty(string property)
        {
            LogManager.Warn($"Unknown property '{property}'.");
            return null!;
        }
    }

    // Unused
    public class PlayerSetPropertyBlock : BlockBase
    {
        public string Property { get; set; } = string.Empty;
        public object? Value { get; set; }

        public override void Execute(Player player)
        {
            PropertyInfo property = AccessTools.Property(typeof(Player), Property);
            if (!property.CanWrite)
            {
                LogManager.Warn($"Tried to write to a read only property on player {player.DisplayName}");
                return;
            }

            property.SetValue(player, Value);
        }
    }

    public class PlayerListBlock : BlockBase
    {
        public override object? ReturnExecute()
            => Player.ReadyList;
    }

    public class PlayerGetByColliderBlock : BlockBase
    {
        public object? Collider { get; set; }

        public override object? ReturnExecute() => ReturnExecute(null!);

        public override object? ReturnExecute(object obj)
        {
            object? target = Collider is BlockBase block ? block.ReturnExecute() : Collider ?? obj;

            if (target is Player player)
                return player;

            if (target is ServerObject serverObject && serverObject.Object != null)
            {
                Collider collider = serverObject.Object.GetComponent<Collider>();
                if (collider != null)
                {
                    Bounds bounds = collider.bounds;

                    foreach (Player candidate in Player.ReadyList)
                    {
                        if (candidate.IsAlive && bounds.Contains(candidate.Position))
                            return candidate;
                    }
                }
            }

            return null;
        }
    }

    public class PlayerSetGravityBlock : BlockBase
    {
        public float X { get; set; }
        public float Y { get; set; } = -19.86f;
        public float Z { get; set; }

        public override void Execute(Player player)
        {
            player.Gravity = new Vector3(X, Y, Z);
            LogManager.Debug($"Set gravity for player '{player.DisplayName}' to ({X}, {Y}, {Z}).");
        }
    }

    public class PlayerSetScaleBlock : BlockBase
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public override void Execute(Player player)
        {
            player.Scale = new Vector3(X, Y, Z);
            LogManager.Debug($"Set scale of player '{player.DisplayName}' to ({X}, {Y}, {Z}).");
        }
    }

    public class PlayerGetByIdBlock : BlockBase
    {
        public int PlayerId { get; set; }

        public override object? ReturnExecute() => ReturnExecute(null!);

        public override object? ReturnExecute(object obj)
        {
            Player? player = Player.Get(PlayerId);
            if (player == null)
            {
                LogManager.Warn($"No player found with id '{PlayerId}'.");
                return null!;
            }

            return player;
        }
    }

    public class PlayerGetByUserIdBlock : BlockBase
    {
        public string UserId { get; set; } = string.Empty;

        public override object? ReturnExecute() => ReturnExecute(null!);

        public override object? ReturnExecute(object obj)
        {
            Player? player = Player.Get(UserId);
            if (player == null)
            {
                LogManager.Warn($"No player found with user id '{UserId}'.");
                return null!;
            }

            return player;
        }
    }

    public class PlayerSetRoleBlock : BlockBase
    {
        public RoleTypeId Role { get; set; }
        public bool KeepPosition { get; set; } = true;

        public override void Execute(Player player)
        {
            LogManager.Debug($"Setting role for player '{player.DisplayName}' to '{Role}'. KeepPosition={KeepPosition}.");
            player.SetRole(Role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
        }
    }

    public class PlayerGiveItemBlock : BlockBase
    {
        public ItemType Item { get; set; }
        public int Amount { get; set; } = 1;
        public bool DropIfFull { get; set; } = true;

        public override void Execute(Player player)
        {
            for (int i = 0; i < Amount; i++)
            {
                if (player.IsInventoryFull)
                {
                    if (!DropIfFull)
                    {
                        LogManager.Debug($"Inventory full for '{player.DisplayName}', skipping remaining {Amount - i} item(s).");
                        break;
                    }

                    Pickup.Create(Item, player.Position)?.Spawn();
                    LogManager.Debug($"Inventory full for '{player.DisplayName}', dropped '{Item}' instead.");
                    continue;
                }

                player.AddItem(Item);
            }
        }
    }

    public class PlayerRemoveItemBlock : BlockBase
    {
        public ItemType Item { get; set; }

        public override void Execute(Player player)
        {
            Item? item = player.Items.Where(i => i.Type == Item).FirstOrDefault();
            if (item != null)
            {
                player.RemoveItem(item);
            }
            else
                LogManager.Warn($"Player '{player.DisplayName}' does not have item '{Item}'.");
        }
    }

    public class PlayerSetHealthBlock : BlockBase
    {
        public string HealthType { get; set; } = string.Empty;
        public float Value { get; set; }

        public override void Execute(Player player)
        {
            switch (HealthType)
            {
                case "health":
                    player.Health = Value;
                    break;

                case "max_health":
                    player.MaxHealth = Value;
                    break;

                case "artificial_health":
                    player.ArtificialHealth = Value;
                    break;

                case "max_artificial_health":
                    player.MaxArtificialHealth = Value;
                    break;

                case "hume_shield":
                    player.HumeShield = Value;
                    break;

                case "max_hume_shield":
                    player.MaxHumeShield = Value;
                    break;

                case "hume_shield_regen_rate":
                    player.HumeShieldRegenRate = Value;
                    break;
                    
                case "hume_shield_regen_cooldown":
                    player.HumeShieldRegenCooldown = Value;
                    break;

                default:
                    LogManager.Warn($"Unknown health type '{HealthType}'.");
                    break;
            }

            LogManager.Debug($"Set '{HealthType}' to '{Value}' for player '{player.DisplayName}'.");
        }
    }

    public class PlayerSetGroupBlock : BlockBase
    {
        public string GroupType { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;

        public override void Execute(Player player)
        {
            switch (GroupType)
            {
                case "name":
                    player.GroupName = Value;
                    break;
                    
                case "color":
                    player.GroupColor = Value;
                    break;

                default:
                    LogManager.Warn($"Unknown group type '{GroupType}'.");
                    break;
            }

            LogManager.Debug($"Set group '{GroupType}' to '{Value}' for player '{player.DisplayName}'.");
        }
    }

    public class PlayerSendHintBlock : BlockBase
    {
        public string Message { get; set; } = string.Empty;
        public float Duration { get; set; } = 5f;
        public override void Execute(Player player)
        {
            player.SendHint(Message, Duration);
            LogManager.Debug($"Sent hint to player '{player.DisplayName}': '{Message}' (Duration: {Duration}s).");
        }
    }

    public class PlayerSendBroadcastBlock : BlockBase
    {
        public string Message { get; set; } = string.Empty;
        public ushort Duration { get; set; } = 5;
        public override void Execute(Player player)
        {
            player.SendBroadcast(Message, Duration);
            LogManager.Debug($"Sent broadcast to player '{player.DisplayName}': '{Message}' (Duration: {Duration}s).");
        }
    }

    public class PlayerGivePlayerEffectBlock : BlockBase
    {
        public string Effect { get; set; } = string.Empty;
        public byte Intensity { get; set; } = 1;
        public float Duration { get; set; } = 5f;
        public bool AddDuration { get; set; }

        public override void Execute(Player player)
        {
            if (string.IsNullOrEmpty(Effect))
            {
                LogManager.Warn("Effect name is empty.");
                return;
            }

            if (!player.TryGetEffect(Effect, out var effectBase))
            {
                LogManager.Warn($"Unknown effect '{Effect}'.");
                return;
            }

            LogManager.Debug($"Giving effect '{Effect}' intensity={Intensity} duration={Duration} addDuration={AddDuration} to '{player.DisplayName}'.");
            player.EnableEffect(effectBase, Intensity, Duration, AddDuration);
        }
    }

    public class PlayerRemovePlayerEffectBlock : BlockBase
    {
        public string Effect { get; set; } = string.Empty;

        public override void Execute(Player player)
        {
            if (string.IsNullOrEmpty(Effect))
            {
                LogManager.Warn("Effect name is empty.");
                return;
            }

            if (!player.TryGetEffect(Effect, out var effectBase))
            {
                LogManager.Warn($"Unknown effect '{Effect}'.");
                return;
            }

            LogManager.Debug($"Removing effect '{Effect}' from '{player.DisplayName}'.");
            player.DisableEffect(effectBase);
        }
    }
}