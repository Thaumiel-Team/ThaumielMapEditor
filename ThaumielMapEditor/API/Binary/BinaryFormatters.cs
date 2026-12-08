// -----------------------------------------------------------------------
// <copyright file="BinaryFormatters.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using MessagePack;
using MessagePack.Formatters;
using UnityEngine;

namespace ThaumielMapEditor.API.Binary
{
    internal sealed class BinaryFormatterResolver : IFormatterResolver
    {
        public static readonly BinaryFormatterResolver Instance = new();

        private BinaryFormatterResolver()
        {
        }

        public IMessagePackFormatter<T>? GetFormatter<T>() => FormatterCache<T>.Formatter;

        private static class FormatterCache<T>
        {
            public static readonly IMessagePackFormatter<T>? Formatter = Resolve();

            private static IMessagePackFormatter<T>? Resolve()
            {
                Type type = typeof(T);

                if (type == typeof(object))
                    return (IMessagePackFormatter<T>)(object)ObjectFormatter.Instance;

                if (type == typeof(Vector2))
                    return (IMessagePackFormatter<T>)(object)Vector2Formatter.Instance;

                if (type == typeof(Vector3))
                    return (IMessagePackFormatter<T>)(object)Vector3Formatter.Instance;

                if (type == typeof(Vector4))
                    return (IMessagePackFormatter<T>)(object)Vector4Formatter.Instance;

                if (type == typeof(Quaternion))
                    return (IMessagePackFormatter<T>)(object)QuaternionFormatter.Instance;

                if (type == typeof(Color))
                    return (IMessagePackFormatter<T>)(object)ColorFormatter.Instance;

                if (type == typeof(Color32))
                    return (IMessagePackFormatter<T>)(object)Color32Formatter.Instance;

                return null;
            }
        }
    }

    internal sealed class ObjectFormatter : IMessagePackFormatter<object?>
    {
        public static readonly ObjectFormatter Instance = new();

        private ObjectFormatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, object? value, MessagePackSerializerOptions options) =>
            BinaryObjectCodec.Write(ref writer, value, options);

        public object? Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options) =>
            BinaryObjectCodec.Read(ref reader, options);
    }

    internal sealed class Vector2Formatter : IMessagePackFormatter<Vector2>
    {
        public static readonly Vector2Formatter Instance = new();

        private Vector2Formatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Vector2 value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(2);
            writer.Write(value.x);
            writer.Write(value.y);
        }

        public Vector2 Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;

            for (int i = 2; i < count; i++)
                reader.Skip();

            return new Vector2(x, y);
        }
    }

    internal sealed class Vector3Formatter : IMessagePackFormatter<Vector3>
    {
        public static readonly Vector3Formatter Instance = new();

        private Vector3Formatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Vector3 value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(3);
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        public Vector3 Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;
            float z = count > 2 ? reader.ReadSingle() : 0f;

            for (int i = 3; i < count; i++)
                reader.Skip();

            return new Vector3(x, y, z);
        }
    }

    internal sealed class Vector4Formatter : IMessagePackFormatter<Vector4>
    {
        public static readonly Vector4Formatter Instance = new();

        private Vector4Formatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Vector4 value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(4);
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        public Vector4 Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;
            float z = count > 2 ? reader.ReadSingle() : 0f;
            float w = count > 3 ? reader.ReadSingle() : 0f;

            for (int i = 4; i < count; i++)
                reader.Skip();

            return new Vector4(x, y, z, w);
        }
    }

    internal sealed class QuaternionFormatter : IMessagePackFormatter<Quaternion>
    {
        public static readonly QuaternionFormatter Instance = new();

        private QuaternionFormatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Quaternion value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(4);
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        public Quaternion Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;
            float z = count > 2 ? reader.ReadSingle() : 0f;
            float w = count > 3 ? reader.ReadSingle() : 1f;

            for (int i = 4; i < count; i++)
                reader.Skip();

            return new Quaternion(x, y, z, w);
        }
    }

    internal sealed class ColorFormatter : IMessagePackFormatter<Color>
    {
        public static readonly ColorFormatter Instance = new();

        private ColorFormatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Color value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(4);
            writer.Write(value.r);
            writer.Write(value.g);
            writer.Write(value.b);
            writer.Write(value.a);
        }

        public Color Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            float r = count > 0 ? reader.ReadSingle() : 0f;
            float g = count > 1 ? reader.ReadSingle() : 0f;
            float b = count > 2 ? reader.ReadSingle() : 0f;
            float a = count > 3 ? reader.ReadSingle() : 1f;

            for (int i = 4; i < count; i++)
                reader.Skip();

            return new Color(r, g, b, a);
        }
    }

    internal sealed class Color32Formatter : IMessagePackFormatter<Color32>
    {
        public static readonly Color32Formatter Instance = new();

        private Color32Formatter()
        {
        }

        public void Serialize(ref MessagePackWriter writer, Color32 value, MessagePackSerializerOptions options)
        {
            writer.WriteArrayHeader(4);
            writer.Write(value.r);
            writer.Write(value.g);
            writer.Write(value.b);
            writer.Write(value.a);
        }

        public Color32 Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            int count = reader.ReadArrayHeader();
            byte r = count > 0 ? reader.ReadByte() : (byte)0;
            byte g = count > 1 ? reader.ReadByte() : (byte)0;
            byte b = count > 2 ? reader.ReadByte() : (byte)0;
            byte a = count > 3 ? reader.ReadByte() : (byte)255;

            for (int i = 4; i < count; i++)
                reader.Skip();

            return new Color32(r, g, b, a);
        }
    }
}