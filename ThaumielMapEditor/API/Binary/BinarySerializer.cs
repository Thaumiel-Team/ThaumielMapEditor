// -----------------------------------------------------------------------
// <copyright file="BinarySerializer.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using MessagePack;
using MessagePack.Resolvers;
using ThaumielMapEditor.API.Helpers;
using ThaumielMapEditor.API.Serialization;

namespace ThaumielMapEditor.API.Binary
{
    public static class BinarySerializer
    {
        private const uint Magic = 0x314B504Du;

        private const uint LegacyMagic = 0x314E4942u;

        private const int FormatVersion = 1;

        private static readonly MessagePackSerializerOptions Options =
            MessagePackSerializerOptions.Standard
                .WithResolver(CompositeResolver.Create(
                [
                    BinaryFormatterResolver.Instance,
                    StandardResolver.Instance,
                    ContractlessStandardResolver.Instance,
                ]))
                .WithSecurity(MessagePackSecurity.UntrustedData);

        public static void Refresh()
        {
            BinaryTypeNames.Refresh();
            LegacyBinarySerializer.Refresh();
        }

        public static byte[] Serialize<T>(T? value) => SerializeValue(value, typeof(T));

        public static byte[] Serialize(object? value) => SerializeValue(value, value?.GetType() ?? typeof(object));

        public static void Serialize<T>(Stream stream, T? value)
        {
            byte[] bytes = Serialize(value);
            stream.Write(bytes, 0, bytes.Length);
        }

        public static void Serialize<T>(BinaryWriter writer, T? value)
        {
            byte[] bytes = Serialize(value);
            writer.Write(bytes);
        }

        public static void WritePayload<T>(BinaryWriter writer, T? value)
            => writer.Write(SerializePayload(value, typeof(T)));

        public static void SerializeToFile<T>(string path, T? value)
        {
            string? directoryName = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directoryName))
                Directory.CreateDirectory(directoryName);

            File.WriteAllBytes(path, Serialize(value));
        }

        public static T? Deserialize<T>(byte[] bytes) => (T?)Deserialize(bytes, typeof(T));

        public static T? Deserialize<T>(Stream stream) => (T?)Deserialize(ReadRemaining(stream), typeof(T));

        public static T? Deserialize<T>(BinaryReader reader) => (T?)Deserialize(ReadRemaining(reader.BaseStream), typeof(T));

        public static object? Deserialize(byte[] bytes, Type type)
        {
            if (bytes is null || bytes.Length < 4)
            {
                LogManager.Warn("Truncated bin file (missing header).");
                return null;
            }

            uint magic = ReadMagic(bytes);
            if (magic == LegacyMagic)
                return LegacyBinarySerializer.Deserialize(bytes, type);

            if (magic != Magic)
            {
                LogManager.Warn($"Invalid bin file (bad magic 0x{magic:X8}).");
                return null;
            }

            if (bytes.Length < 8)
            {
                LogManager.Warn("Truncated bin file (missing version).");
                return null;
            }

            int version = bytes[4] | (bytes[5] << 8) | (bytes[6] << 16) | (bytes[7] << 24);
            if (version != FormatVersion)
                LogManager.Warn($"Unsupported bin version: {version}.");

            ReadOnlyMemory<byte> payload = new(bytes, 8, bytes.Length - 8);
            return DeserializePayload(payload, type);
        }

        public static T? ReadPayload<T>(BinaryReader reader) =>
            (T?)DeserializePayload(new ReadOnlyMemory<byte>(ReadRemaining(reader.BaseStream)), typeof(T));

        public static bool IsLegacyFormat(byte[] bytes) =>
            bytes is { Length: >= 4 } && ReadMagic(bytes) == LegacyMagic;

        public static T? DeserializeFromFile<T>(string path)
        {
            if (!File.Exists(path))
            {
                LogManager.Warn($"File not found at: {path}");
                return default;
            }

            return Deserialize<T>(File.ReadAllBytes(path));
        }

        public static bool TryDeserializeFromFile<T>(string path, out T? value)
        {
            value = default;
            try
            {
                if (!File.Exists(path))
                    return false;

                value = Deserialize<T>(File.ReadAllBytes(path));
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] SerializeValue(object? value, Type declaredType)
        {
            using MemoryStream memoryStream = new();

            using (BinaryWriter writer = new(memoryStream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(Magic);
                writer.Write(FormatVersion);
            }

            byte[] payload = SerializePayload(value, declaredType);
            memoryStream.Write(payload, 0, payload.Length);
            return memoryStream.ToArray();
        }

        private static byte[] SerializePayload(object? value, Type declaredType)
        {
            if (value is SerializableSchematic schematic)
                return MessagePackSerializer.Serialize(BinaryFormat.ToPacked(schematic), Options);

            if (value is SerializableMap map)
                return MessagePackSerializer.Serialize(BinaryFormat.ToPacked(map), Options);

            if (value is null)
                return [0xC0];

            Type type = declaredType;

            if (type == typeof(object) || type.IsInterface || type.IsAbstract || !type.IsInstanceOfType(value))
                type = value.GetType();

            return MessagePackSerializer.Serialize(type, value, Options);
        }

        private static object? DeserializePayload(ReadOnlyMemory<byte> payload, Type type)
        {
            if (payload.Length == 0 || (payload.Length == 1 && payload.Span[0] == 0xC0))
                return null;

            if (type == typeof(SerializableSchematic))
                return BinaryFormat.FromPacked(MessagePackSerializer.Deserialize<PackedSchematic>(payload, Options));

            if (type == typeof(SerializableMap))
                return BinaryFormat.FromPacked(MessagePackSerializer.Deserialize<PackedMap>(payload, Options));

            return MessagePackSerializer.Deserialize(type, payload, Options);
        }

        private static uint ReadMagic(byte[] bytes) =>
            (uint)(bytes[0] | (bytes[1] << 8) | (bytes[2] << 16) | (bytes[3] << 24));

        private static byte[] ReadRemaining(Stream stream)
        {
            using MemoryStream memoryStream = new();
            stream.CopyTo(memoryStream);
            return memoryStream.ToArray();
        }
    }
}