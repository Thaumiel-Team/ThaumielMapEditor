// -----------------------------------------------------------------------
// <copyright file="PlayerExtensions.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using Mirror;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Struct;

namespace ThaumielMapEditor.API.Extensions
{
    [GitBookPage("Extensions/Player")]
    public static class PlayerExtensions
    {
        internal static Dictionary<Player, HashSet<StatusEffectBase>> EffectCache = [];

        public static void AddEffectCache(this Player player, StatusEffectBase effect)
        {
            if (!EffectCache.ContainsKey(player))
                EffectCache[player] = [];

            if (effect.IsEnabled)
                EffectCache[player].Add(effect);
        }

        public static bool RemoveEffectCache(this Player player, StatusEffectBase effect)
        {
            if (!EffectCache.ContainsKey(player))
            {
                EffectCache[player] = [];
                return false;
            }

            if (EffectCache.TryGetValue(player, out var effects) && effects.Contains(effect))
            {
                EffectCache[player].Remove(effect);
                return true;
            }

            return false;
        }

        public static bool TryGetFromEffectCache(this Player player, StatusEffectBase effect, out StatusEffectBase? outeffect)
        {
            outeffect = player.GetFromEffectCache(effect);
            return outeffect != null;
        }

        public static bool TryGetFromEffectCache(this Player player, string name, out StatusEffectBase? outeffect)
        {
            outeffect = player.GetFromEffectCache(name);
            return outeffect != null;
        }

        public static StatusEffectBase? GetFromEffectCache(this Player player, StatusEffectBase effect)
        {
            if (!EffectCache.TryGetValue(player, out var effects))
                return null;

            return effects.FirstOrDefault(e => e == effect);    
        }

        public static StatusEffectBase? GetFromEffectCache(this Player player, string name)
        {
            if (!EffectCache.TryGetValue(player, out var effects))
                return null;

            return effects.FirstOrDefault(e => e.name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static readonly ConcurrentDictionary<(Type Type, string FunctionName), CachedRpc> RpcCache = new();

        public static string GetLongFuncName(Type type, MethodInfo method) =>
            method.ReturnType.FullName + " " + type.FullName + "::" + method.Name + "(" + string.Join(",", from x in method.GetParameters() select x.ParameterType.FullName) + ")";

        private static CachedRpc? GetCachedRpc(Type type, string functionName)
        {
            if (RpcCache.TryGetValue((type, functionName), out CachedRpc cached))
                return cached;

            MethodInfo? method = type.GetMethod(functionName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null)
            {
                Logger.Error($"Method '{functionName}' not found on type '{type.FullName}'");
                return null;
            }

            string longFuncName = GetLongFuncName(type, method);
            ushort functionHash = (ushort)longFuncName.GetStableHashCode();
            cached = new CachedRpc(method, functionHash);
            RpcCache[(type, functionName)] = cached;
            return cached;
        }

        public static bool Write(Type type, object value, NetworkWriterPooled networkWriter)
        {
            FieldInfo field = typeof(Writer<>).MakeGenericType(type).GetField("write", BindingFlags.Static | BindingFlags.Public);
            if (field == null)
            {
                Logger.Warn($"Tried to write type: '{type}' but has no NetworkWriter.");
                return false;
            }

            if (field.GetValue(null) is not Delegate obj)
            {
                Logger.Warn($"Writer<{type}>.write is not a delegate.");
                return false;
            }

            obj.DynamicInvoke(networkWriter, value);
            return true;
        }

        /// <summary>
        /// Sends a fake RPC message to a <see cref="Player"/>
        /// </summary>
        /// <param name="player">The <see cref="Player"/> to send the RPC to</param>
        /// <param name="netId">The netid of the object that will be affected.</param>
        /// <param name="type">The <see cref="Type"/> of the RPC message.</param>
        /// <param name="functionName">The name of the RPC message method</param>
        /// <param name="componentIndex"></param>
        /// <param name="objects">The </param>
        public static void SendFakeRPC(this Player player, uint netId, Type type, string functionName, int componentIndex, params object[] objects)
        {
            CachedRpc? cached = GetCachedRpc(type, functionName);
            if (cached == null)
                return;

            using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
            foreach (object obj in objects)
            {
                if (!Write(obj.GetType(), obj, networkWriterPooled))
                {
                    LogManager.Error($"No NetworkWriter found for type {obj.GetType()}");
                    return;
                }
            }

            player.Connection.Send(new RpcMessage
            {
                netId = netId,
                componentIndex = (byte)componentIndex,
                functionHash = cached.Value.FunctionHash,
                payload = networkWriterPooled.ToArraySegment()
            });
        }
    }
}