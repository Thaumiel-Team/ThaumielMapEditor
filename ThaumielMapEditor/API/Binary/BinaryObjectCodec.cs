// -----------------------------------------------------------------------
// <copyright file="BinaryObjectCodec.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using MessagePack;
using ThaumielMapEditor.API.Binary.Attributes;
using ThaumielMapEditor.API.Enums;
using UnityEngine;
using YamlDotNet.Serialization;

namespace ThaumielMapEditor.API.Binary
{
    internal static class BinaryObjectCodec
    {
        private enum ObjectTag : byte
        {
            Null = 0,
            Bool = 1,
            Byte = 2,
            SByte = 3,
            Int16 = 4,
            UInt16 = 5,
            Int32 = 6,
            UInt32 = 7,
            Int64 = 8,
            UInt64 = 9,
            Single = 10,
            Double = 11,
            Decimal = 12,
            Char = 13,
            String = 14,
            Bytes = 15,
            Guid = 16,
            DateTime = 17,
            DateTimeOffset = 18,
            TimeSpan = 19,
            Uri = 20,
            Version = 21,
            EnumInt64 = 22,
            EnumUInt64 = 23,
            Vector2 = 24,
            Vector3 = 25,
            Vector4 = 26,
            Quaternion = 27,
            Color = 28,
            Color32 = 29,
            Collection = 30,
            Map = 31,
            Reflected = 32,
            Text = 33,
        }

        private sealed class ReflectedMember
        {
            public string Name = string.Empty;
            public Type Type = typeof(object);
            public PropertyInfo? Property;
            public FieldInfo? Field;
        }

        private sealed class ReflectedPlan
        {
            public ReflectedMember[] Members = [];
            public Dictionary<string, ReflectedMember> ByName = new(StringComparer.OrdinalIgnoreCase);
        }

        private static readonly ConcurrentDictionary<Type, ReflectedPlan> PlanCache = new();

        static BinaryObjectCodec()
        {
            Register(typeof(object), "Object");
            Register(typeof(string), "String");
            Register(typeof(bool), "Boolean");
            Register(typeof(byte), "Byte");
            Register(typeof(sbyte), "SByte");
            Register(typeof(short), "Int16");
            Register(typeof(ushort), "UInt16");
            Register(typeof(int), "Int32");
            Register(typeof(uint), "UInt32");
            Register(typeof(long), "Int64");
            Register(typeof(ulong), "UInt64");
            Register(typeof(float), "Single");
            Register(typeof(double), "Double");
            Register(typeof(decimal), "Decimal");
            Register(typeof(char), "Char");
            Register(typeof(Guid), "Guid");
            Register(typeof(DateTime), "DateTime");
            Register(typeof(DateTimeOffset), "DateTimeOffset");
            Register(typeof(TimeSpan), "TimeSpan");
            Register(typeof(Uri), "Uri");
            Register(typeof(Version), "Version");
            Register(typeof(Vector2), "Vector2");
            Register(typeof(Vector3), "Vector3");
            Register(typeof(Vector4), "Vector4");
            Register(typeof(Quaternion), "Quaternion");
            Register(typeof(Color), "Color");
            Register(typeof(Color32), "Color32");
            Register(typeof(List<>), "List`1");
            Register(typeof(Dictionary<,>), "Dictionary`2");
            Register(typeof(HashSet<>), "HashSet`1");
            Register(typeof(ObjectType), "ObjectType");
        }

        private static void Register(Type type, string alias) => BinaryTypeNames.Register(type, alias);

        public static void Write(ref MessagePackWriter writer, object? value, MessagePackSerializerOptions options)
        {
            if (value is null)
            {
                writer.Write((int)ObjectTag.Null);
                return;
            }

            Type type = value.GetType();

            switch (value)
            {
                case bool boolValue:
                    writer.Write((int)ObjectTag.Bool);
                    writer.Write(boolValue);
                    return;

                case byte byteValue:
                    writer.Write((int)ObjectTag.Byte);
                    writer.Write(byteValue);
                    return;

                case sbyte sbyteValue:
                    writer.Write((int)ObjectTag.SByte);
                    writer.Write(sbyteValue);
                    return;

                case short shortValue:
                    writer.Write((int)ObjectTag.Int16);
                    writer.Write(shortValue);
                    return;

                case ushort ushortValue:
                    writer.Write((int)ObjectTag.UInt16);
                    writer.Write(ushortValue);
                    return;

                case int intValue:
                    writer.Write((int)ObjectTag.Int32);
                    writer.Write(intValue);
                    return;

                case uint uintValue:
                    writer.Write((int)ObjectTag.UInt32);
                    writer.Write(uintValue);
                    return;

                case long longValue:
                    writer.Write((int)ObjectTag.Int64);
                    writer.Write(longValue);
                    return;
                    
                case ulong ulongValue:
                    writer.Write((int)ObjectTag.UInt64);
                    writer.Write(ulongValue);
                    return;

                case float floatValue:
                    writer.Write((int)ObjectTag.Single);
                    writer.Write(floatValue);
                    return;

                case double doubleValue:
                    writer.Write((int)ObjectTag.Double);
                    writer.Write(doubleValue);
                    return;

                case decimal decimalValue:
                    writer.Write((int)ObjectTag.Decimal);
                    MessagePackSerializer.Serialize(typeof(decimal), ref writer, decimalValue, options);
                    return;

                case char charValue:
                    writer.Write((int)ObjectTag.Char);
                    writer.Write(charValue);
                    return;

                case string stringValue:
                    writer.Write((int)ObjectTag.String);
                    writer.Write(stringValue);
                    return;

                case byte[] bytes:
                    writer.Write((int)ObjectTag.Bytes);
                    writer.Write(bytes);
                    return;

                case Guid guid:
                    writer.Write((int)ObjectTag.Guid);
                    MessagePackSerializer.Serialize(typeof(Guid), ref writer, guid, options);
                    return;

                case DateTime dateTime:
                    writer.Write((int)ObjectTag.DateTime);
                    writer.Write(dateTime);
                    return;

                case DateTimeOffset dateTimeOffset:
                    writer.Write((int)ObjectTag.DateTimeOffset);
                    MessagePackSerializer.Serialize(typeof(DateTimeOffset), ref writer, dateTimeOffset, options);
                    return;

                case TimeSpan timeSpan:
                    writer.Write((int)ObjectTag.TimeSpan);
                    MessagePackSerializer.Serialize(typeof(TimeSpan), ref writer, timeSpan, options);
                    return;

                case Uri uri:
                    writer.Write((int)ObjectTag.Uri);
                    writer.Write(uri.ToString());
                    return;

                case Version version:
                    writer.Write((int)ObjectTag.Version);
                    writer.Write(version.ToString());
                    return;

                case Vector2 vector2:
                    writer.Write((int)ObjectTag.Vector2);
                    WriteComponents(ref writer, vector2.x, vector2.y);
                    return;

                case Vector3 vector3:
                    writer.Write((int)ObjectTag.Vector3);
                    WriteComponents(ref writer, vector3.x, vector3.y, vector3.z);
                    return;

                case Vector4 vector4:
                    writer.Write((int)ObjectTag.Vector4);
                    WriteComponents(ref writer, vector4.x, vector4.y, vector4.z, vector4.w);
                    return;

                case Quaternion quaternion:
                    writer.Write((int)ObjectTag.Quaternion);
                    WriteComponents(ref writer, quaternion.x, quaternion.y, quaternion.z, quaternion.w);
                    return;

                case Color color:
                    writer.Write((int)ObjectTag.Color);
                    WriteComponents(ref writer, color.r, color.g, color.b, color.a);
                    return;

                case Color32 color32:
                    writer.Write((int)ObjectTag.Color32);
                    WriteComponents(ref writer, color32.r / 255f, color32.g / 255f, color32.b / 255f, color32.a / 255f);
                    return;
            }

            if (type.IsEnum)
            {
                Type underlyingType = Enum.GetUnderlyingType(type);

                if (underlyingType == typeof(ulong))
                {
                    writer.Write((int)ObjectTag.EnumUInt64);
                    writer.Write(Convert.ToUInt64(value));
                    return;
                }

                if (underlyingType == typeof(uint))
                {
                    writer.Write((int)ObjectTag.EnumUInt64);
                    writer.Write(Convert.ToUInt64(value));
                    return;
                }

                writer.Write((int)ObjectTag.EnumInt64);
                writer.Write(Convert.ToInt64(value));
                return;
            }

            if (value is IDictionary dictionary)
            {
                WriteMap(ref writer, dictionary, type, options);
                return;
            }

            if (value is IEnumerable enumerable && value is not string)
            {
                WriteCollection(ref writer, enumerable, type, options);
                return;
            }

            WriteReflected(ref writer, value, type, options);
        }

        public static object? Read(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            ObjectTag tag = (ObjectTag)reader.ReadInt32();

            switch (tag)
            {
                case ObjectTag.Null:
                    return null;

                case ObjectTag.Bool:
                    return reader.ReadBoolean();

                case ObjectTag.Byte:
                    return reader.ReadByte();

                case ObjectTag.SByte:
                    return reader.ReadSByte();

                case ObjectTag.Int16:
                    return reader.ReadInt16();

                case ObjectTag.UInt16:
                    return reader.ReadUInt16();

                case ObjectTag.Int32:
                    return reader.ReadInt32();

                case ObjectTag.UInt32:
                    return reader.ReadUInt32();

                case ObjectTag.Int64:
                    return reader.ReadInt64();

                case ObjectTag.UInt64:
                    return reader.ReadUInt64();

                case ObjectTag.Single:
                    return reader.ReadSingle();
                    
                case ObjectTag.Double:
                    return reader.ReadDouble();

                case ObjectTag.Decimal:
                    return MessagePackSerializer.Deserialize<decimal>(ref reader, options);

                case ObjectTag.Char:
                    return reader.ReadChar();

                case ObjectTag.String:
                    return reader.ReadString();

                case ObjectTag.Bytes:
                    ReadOnlySequence<byte>? sequence = reader.ReadBytes();
                    return sequence.HasValue ? sequence.Value.ToArray() : [];
                    
                case ObjectTag.Guid:
                    return MessagePackSerializer.Deserialize<Guid>(ref reader, options);

                case ObjectTag.DateTime:
                    return reader.ReadDateTime();

                case ObjectTag.DateTimeOffset:
                    return MessagePackSerializer.Deserialize<DateTimeOffset>(ref reader, options);

                case ObjectTag.TimeSpan:
                    return MessagePackSerializer.Deserialize<TimeSpan>(ref reader, options);

                case ObjectTag.Uri:
                    return TryCreateUri(reader.ReadString());

                case ObjectTag.Version:
                    return TryParseVersion(reader.ReadString());

                case ObjectTag.EnumInt64:
                    return reader.ReadInt64();

                case ObjectTag.EnumUInt64:
                    return reader.ReadUInt64();

                case ObjectTag.Vector2:
                    return ReadVector2(ref reader);

                case ObjectTag.Vector3:
                    return ReadVector3(ref reader);

                case ObjectTag.Vector4:
                    return ReadVector4(ref reader);

                case ObjectTag.Quaternion:
                    return ReadQuaternion(ref reader);

                case ObjectTag.Color:
                    return ReadColor(ref reader);

                case ObjectTag.Color32:
                    return ReadColor32(ref reader);

                case ObjectTag.Collection:
                    return ReadCollection(ref reader, options);

                case ObjectTag.Map:
                    return ReadMap(ref reader, options);

                case ObjectTag.Reflected:
                    return ReadReflected(ref reader, options);

                case ObjectTag.Text:
                    return reader.ReadString();

                default:
                    reader.Skip();
                    return null;
            }
        }

        private static void WriteComponents(ref MessagePackWriter writer, params float[] components)
        {
            writer.WriteArrayHeader(components.Length);

            foreach (float component in components)
                writer.Write(component);
        }

        private static Vector2 ReadVector2(ref MessagePackReader reader)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;

            for (int i = 2; i < count; i++)
                reader.Skip();

            return new Vector2(x, y);
        }

        private static Vector3 ReadVector3(ref MessagePackReader reader)
        {
            int count = reader.ReadArrayHeader();
            float x = count > 0 ? reader.ReadSingle() : 0f;
            float y = count > 1 ? reader.ReadSingle() : 0f;
            float z = count > 2 ? reader.ReadSingle() : 0f;

            for (int i = 3; i < count; i++)
                reader.Skip();

            return new Vector3(x, y, z);
        }

        private static Vector4 ReadVector4(ref MessagePackReader reader)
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

        private static Quaternion ReadQuaternion(ref MessagePackReader reader)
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

        private static Color ReadColor(ref MessagePackReader reader)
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

        private static Color32 ReadColor32(ref MessagePackReader reader)
        {
            int count = reader.ReadArrayHeader();
            float r = count > 0 ? reader.ReadSingle() : 0f;
            float g = count > 1 ? reader.ReadSingle() : 0f;
            float b = count > 2 ? reader.ReadSingle() : 0f;
            float a = count > 3 ? reader.ReadSingle() : 1f;

            for (int i = 4; i < count; i++)
                reader.Skip();

            return new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(a));
        }

        private static byte ToByte(float value)
        {
            int rounded = (int)Math.Round(value * 255f);
            return rounded < 0 ? (byte)0 : rounded > 255 ? (byte)255 : (byte)rounded;
        }

        private static Uri? TryCreateUri(string? text) =>
            string.IsNullOrEmpty(text) ? null : new Uri(text, UriKind.RelativeOrAbsolute);

        private static Version? TryParseVersion(string? text) =>
            string.IsNullOrEmpty(text) ? null : Version.TryParse(text, out Version? version) ? version : null;

        private static void WriteCollection(ref MessagePackWriter writer, IEnumerable enumerable, Type type, MessagePackSerializerOptions options)
        {
            writer.Write((int)ObjectTag.Collection);
            writer.Write(BinaryTypeNames.GetName(type));

            if (enumerable is ICollection collection)
            {
                writer.WriteArrayHeader(collection.Count);

                foreach (object? item in collection)
                    Write(ref writer, item, options);

                return;
            }

            List<object?> items = enumerable.Cast<object?>().ToList();
            writer.WriteArrayHeader(items.Count);

            foreach (object? item in items)
                Write(ref writer, item, options);
        }

        private static object? ReadCollection(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            string? typeName = reader.ReadString();
            int count = reader.ReadArrayHeader();
            Type? type = typeName is null ? null : BinaryTypeNames.Resolve(typeName);
            Type? elementType = GetElementType(type);

            if (type is null || elementType is null)
            {
                for (int i = 0; i < count; i++)
                    Read(ref reader, options);

                return null;
            }

            Type listType = typeof(List<>).MakeGenericType(elementType);
            IList list = (IList)Activator.CreateInstance(listType)!;

            for (int i = 0; i < count; i++)
                list.Add(Coerce(Read(ref reader, options), elementType));

            if (type.IsArray)
            {
                Array array = Array.CreateInstance(elementType, list.Count);
                list.CopyTo(array, 0);
                return array;
            }

            if (type.IsInstanceOfType(list))
                return list;

            try
            {
                object? target = Activator.CreateInstance(type, nonPublic: true);
                if (target is IList targetList)
                {
                    foreach (object? item in list)
                        targetList.Add(item);

                    return targetList;
                }
            }
            catch
            {
                // Ignore and return the generic list.
            }

            return list;
        }

        private static void WriteMap(ref MessagePackWriter writer, IDictionary dictionary, Type type, MessagePackSerializerOptions options)
        {
            Type keyType = typeof(object);
            Type valueType = typeof(object);

            if (type.IsGenericType)
            {
                Type[] arguments = type.GetGenericArguments();
                if (arguments.Length == 2)
                {
                    keyType = arguments[0];
                    valueType = arguments[1];
                }
            }

            writer.Write((int)ObjectTag.Map);
            writer.Write(BinaryTypeNames.GetName(keyType));
            writer.Write(BinaryTypeNames.GetName(valueType));
            writer.WriteMapHeader(dictionary.Count);

            foreach (DictionaryEntry entry in dictionary)
            {
                Write(ref writer, entry.Key, options);
                Write(ref writer, entry.Value, options);
            }
        }

        private static object? ReadMap(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            string? keyTypeName = reader.ReadString();
            string? valueTypeName = reader.ReadString();
            int count = reader.ReadMapHeader();
            Type keyType = (keyTypeName is null ? null : BinaryTypeNames.Resolve(keyTypeName)) ?? typeof(object);
            Type valueType = (valueTypeName is null ? null : BinaryTypeNames.Resolve(valueTypeName)) ?? typeof(object);

            Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(keyType, valueType);
            IDictionary dictionary = (IDictionary)Activator.CreateInstance(dictionaryType)!;

            for (int i = 0; i < count; i++)
            {
                object? key = Coerce(Read(ref reader, options), keyType);
                object? value = Coerce(Read(ref reader, options), valueType);

                if (key is null)
                    continue;

                try
                {
                    dictionary[key] = value;
                }
                catch
                {
                    // Ignore keys that do not fit the decoded dictionary type.
                }
            }

            return dictionary;
        }

        private static void WriteReflected(ref MessagePackWriter writer, object value, Type type, MessagePackSerializerOptions options)
        {
            string typeName = BinaryTypeNames.GetName(type);

            if (BinaryTypeNames.Resolve(typeName) is null)
            {
                writer.Write((int)ObjectTag.Text);
                writer.Write(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                return;
            }

            ReflectedPlan plan = GetPlan(type);
            writer.Write((int)ObjectTag.Reflected);
            writer.Write(typeName);
            writer.WriteMapHeader(plan.Members.Length);

            foreach (ReflectedMember member in plan.Members)
            {
                writer.Write(member.Name);

                object? memberValue;
                try
                {
                    memberValue = member.Property is not null ? member.Property.GetValue(value) : member.Field!.GetValue(value);
                }
                catch
                {
                    memberValue = null;
                }

                Write(ref writer, memberValue, options);
            }
        }

        private static object? ReadReflected(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            string? typeName = reader.ReadString();
            int count = reader.ReadMapHeader();
            Type? type = typeName is null ? null : BinaryTypeNames.Resolve(typeName);

            if (type is null)
            {
                for (int i = 0; i < count; i++)
                {
                    reader.Skip();
                    Read(ref reader, options);
                }

                return null;
            }

            ReflectedPlan plan = GetPlan(type);
            object?[] values = new object?[count];
            string?[] names = new string?[count];

            for (int i = 0; i < count; i++)
            {
                names[i] = reader.ReadString();
                values[i] = Read(ref reader, options);
            }

            object? instance = CreateInstance(type);
            if (instance is null)
                return null;

            for (int i = 0; i < count; i++)
            {
                if (names[i] is null || !plan.ByName.TryGetValue(names[i]!, out ReflectedMember? member))
                    continue;

                object? converted = Coerce(values[i], member.Type);

                try
                {
                    if (member.Property is not null)
                    {
                        member.Property.SetValue(instance, converted);
                    }
                    else
                        member.Field!.SetValue(instance, converted);
                }
                catch
                {
                    // Ignore members that reject the decoded value.
                }
            }

            return instance;
        }

        private static object? CreateInstance(Type type)
        {
            try
            {
                if (type.IsValueType)
                    return Activator.CreateInstance(type);

                ConstructorInfo? constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                return constructor?.Invoke(null);
            }
            catch
            {
                return null;
            }
        }

        public static object? Coerce(object? value, Type target)
        {
            if (value is null)
                return target.IsValueType && Nullable.GetUnderlyingType(target) is null ? Activator.CreateInstance(target) : null;

            Type underlying = Nullable.GetUnderlyingType(target) ?? target;

            if (underlying.IsInstanceOfType(value))
                return value;

            if (underlying.IsEnum)
            {
                try
                {
                    Type enumUnderlying = Enum.GetUnderlyingType(underlying);
                    object numeric = Convert.ChangeType(value, enumUnderlying, CultureInfo.InvariantCulture);
                    return Enum.ToObject(underlying, numeric);
                }
                catch
                {
                    return Activator.CreateInstance(underlying);
                }
            }

            if (underlying == typeof(Guid) && value is string guidText)
                return Guid.TryParse(guidText, out Guid guid) ? guid : Guid.Empty;

            if (underlying == typeof(Uri) && value is string uriText)
                return TryCreateUri(uriText);

            if (underlying == typeof(Version) && value is string versionText)
                return TryParseVersion(versionText);

            if (underlying == typeof(Vector2) || underlying == typeof(Vector3) || underlying == typeof(Vector4) || underlying == typeof(Quaternion) || underlying == typeof(Color))
                return underlying.IsInstanceOfType(value) ? value : Activator.CreateInstance(underlying);

            try
            {
                return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
            }
            catch
            {
                return underlying.IsValueType ? Activator.CreateInstance(underlying) : null;
            }
        }

        private static Type? GetElementType(Type? type)
        {
            if (type is null)
                return null;

            if (type.IsArray)
                return type.GetElementType();

            if (type.IsGenericType)
            {
                Type[] arguments = type.GetGenericArguments();
                if (arguments.Length == 1)
                    return arguments[0];
            }

            foreach (Type interfaceType in type.GetInterfaces())
            {
                if (interfaceType.IsGenericType && interfaceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                    return interfaceType.GetGenericArguments()[0];
            }

            return null;
        }

        private static ReflectedPlan GetPlan(Type type) =>
            PlanCache.GetOrAdd(type, BuildPlan);

        private static ReflectedPlan BuildPlan(Type type)
        {
            List<ReflectedMember> members = [];
            Dictionary<string, ReflectedMember> byName = new(StringComparer.OrdinalIgnoreCase);

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length != 0 || !property.CanRead || property.GetMethod is null || property.GetMethod.IsStatic)
                    continue;

                if (ShouldIgnore(property) || IsUnsupportedMemberType(property.PropertyType))
                    continue;

                ReflectedMember member = new()
                {
                    Name = GetName(property),
                    Type = property.PropertyType,
                    Property = property,
                };

                members.Add(member);
                byName[member.Name] = member;
            }

            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsInitOnly || field.IsLiteral || field.IsStatic)
                    continue;

                if (ShouldIgnore(field) || IsUnsupportedMemberType(field.FieldType))
                    continue;

                ReflectedMember member = new()
                {
                    Name = GetName(field),
                    Type = field.FieldType,
                    Field = field,
                };

                members.Add(member);
                byName[member.Name] = member;
            }

            return new ReflectedPlan
            {
                Members = [.. members],
                ByName = byName,
            };
        }

        private static string GetName(MemberInfo member)
        {
            BinaryPropertyAttribute? attribute = member.GetCustomAttribute<BinaryPropertyAttribute>();
            if (!string.IsNullOrWhiteSpace(attribute?.Name))
                return attribute!.Name!;

            YamlMemberAttribute? alias = member.GetCustomAttribute<YamlMemberAttribute>();
            return alias?.Alias ?? member.Name;
        }

        private static bool ShouldIgnore(MemberInfo member) =>
            member.GetCustomAttribute<BinaryIgnoreAttribute>() is not null || member.GetCustomAttribute<YamlIgnoreAttribute>() is not null || HasAttributeNamed(member, "JsonIgnoreAttribute");

        private static bool HasAttributeNamed(MemberInfo member, string attributeName)
        {
            foreach (CustomAttributeData data in member.GetCustomAttributesData())
            {
                if (string.Equals(data.AttributeType.Name, attributeName, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static bool IsUnsupportedMemberType(Type type) =>
            typeof(UnityEngine.Object).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type) || typeof(MemberInfo).IsAssignableFrom(type);
    }
}