using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace ThaumielMapEditor.Generators
{
    [Generator]
    public sealed class ToolGunSettingGenerator : IIncrementalGenerator
    {
        private static readonly string[] GroupOrder =
        [
            "Primitive",
            "Light",
            "TextToy",
            "Door",
            "Workstation",
            "Interactable",
            "Clutter",
            "Camera",
            "Waypoint",
            "Target",
            "Pickup",
            "Capybara",
            "RagdollSpawner",
            "Teleporter",
            "Speaker",
            "PlayerSpawnPoint",
            "CullingParent",
            "Generator",
            "Tesla",
            "Phone",
            "MetalDetector",
            "BarbedWire"
        ];

        private static readonly DiagnosticDescriptor UnsupportedType = new(
            "TME001",
            "Unsupported ToolGun setting type",
            "Property '{0}' has type '{1}' which cannot be turned into a ToolGun setting",
            "ToolGunSettings",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static readonly DiagnosticDescriptor DuplicateSetting = new(
            "TME002",
            "Duplicate ToolGun setting",
            "Setting '{0}' is generated more than once and was skipped",
            "ToolGunSettings",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterSourceOutput(context.CompilationProvider, (c, compilation) =>
            {
                IAssemblySymbol? main = compilation.SourceModule.ReferencedAssemblySymbols.FirstOrDefault(a => a.Name == "ThaumielMapEditor");
                if (main == null)
                    return;

                List<Entry> entries = [];
                Walk(main.GlobalNamespace, entries);
                entries = entries
                    .OrderBy(e => GroupIndex(e.Group))
                    .ThenBy(e => e.Group, StringComparer.Ordinal)
                    .ThenBy(e => e.Order)
                    .ToList();

                List<string> registry = [];
                HashSet<string> generated = new(StringComparer.Ordinal);
                foreach (Entry e in entries)
                {
                    foreach (Generated g in Build(e, c))
                    {
                        if (!generated.Add(g.ClassName))
                        {
                            c.ReportDiagnostic(Diagnostic.Create(DuplicateSetting, e.Property.Locations.FirstOrDefault(), g.ClassName));
                            continue;
                        }

                        c.AddSource(g.ClassName + ".g.cs", Wrap(g.Code));
                        registry.Add(g.ClassName);
                    }
                }

                c.AddSource("GeneratedSettings.g.cs", Registry(registry));
            });
        }

        private static int GroupIndex(string group)
        {
            int index = Array.IndexOf(GroupOrder, group);
            return index < 0 ? GroupOrder.Length : index;
        }

        private static void Walk(INamespaceOrTypeSymbol container, List<Entry> output)
        {
            foreach (ISymbol member in container.GetMembers())
            {
                if (member is INamespaceSymbol ns)
                {
                    Walk(ns, output);
                }
                else if (member is INamedTypeSymbol type)
                {
                    int order = 0;
                    foreach (IPropertySymbol prop in type.GetMembers().OfType<IPropertySymbol>())
                    {
                        foreach (AttributeData attr in prop.GetAttributes())
                        {
                            if (attr.AttributeClass?.ToDisplayString() != "ThaumielMapEditor.API.Attributes.ToolGunSettingAttribute")
                                continue;

                            output.Add(new Entry(prop, attr, order++));
                        }
                    }

                    Walk(type, output);
                }
            }
        }

        private static IEnumerable<Generated> Build(Entry e, SourceProductionContext context)
        {
            IPropertySymbol prop = e.Property;
            string label = (string)e.Attribute.ConstructorArguments[0].Value!;
            string group = e.Group;
            string? headerOverride = null;
            string key = prop.Name;
            string? flag = null;
            string? after = null;
            float min = 0f;
            float max = 0f;
            int maxLength = 128;

            foreach (KeyValuePair<string, TypedConstant> arg in e.Attribute.NamedArguments)
            {
                switch (arg.Key)
                {
                    case "Group":
                        group = (string?)arg.Value.Value ?? group;
                        break;

                    case "Header":
                        headerOverride = (string?)arg.Value.Value;
                        break;

                    case "Key":
                        key = (string?)arg.Value.Value ?? key;
                        break;

                    case "Flag":
                        flag = (string?)arg.Value.Value;
                        break;

                    case "AfterUpdate":
                        after = (string?)arg.Value.Value;
                        break;

                    case "Min":
                        min = Convert.ToSingle(arg.Value.Value, CultureInfo.InvariantCulture);
                        break;

                    case "Max":
                        max = Convert.ToSingle(arg.Value.Value, CultureInfo.InvariantCulture);
                        break;

                    case "MaxLength":
                        maxLength = Convert.ToInt32(arg.Value.Value, CultureInfo.InvariantCulture);
                        break;
                }
            }

            string server = prop.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string name = group + key;
            string header = headerOverride ?? group;
            string p = prop.Name;
            ITypeSymbol type = prop.Type;
            bool nullable = false;
            if (type is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                type = named.TypeArguments[0];
                nullable = true;
            }

            string typeName = type.ToDisplayString();

            if (type.SpecialType == SpecialType.System_String)
            {
                yield return Class(name, "CustomPlainTextSetting", group, header, server,
                    $"{Lit(label)}, {Lit(key.ToLowerInvariant() + "...")}",
                    $"Base.DefaultText = ToolGunMenu.SanitizeDisplayText(target.{p}, {maxLength});",
                    $"if (InputText != ToolGunMenu.SanitizeDisplayText(target.{p}, {maxLength}))\n                    target.{p} = InputText;",
                    after
                );
            }
            else if (flag != null && type.TypeKind == TypeKind.Enum)
            {
                string enumType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                yield return Class(name, "CustomTwoButtonSetting", group, header, server,
                    $"{Lit(label)}, \"Off\", \"On\"",
                    $"Base.DefaultIsB = (target.{p} & {enumType}.{flag}) != 0;",
                    $"var value = target.{p};\n                value = IsOptionB ? value | {enumType}.{flag} : value & ~{enumType}.{flag};\n                target.{p} = value;",
                    after
                );
            }
            else if (type.TypeKind == TypeKind.Enum)
            {
                string enumType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                yield return Class(name, $"EnumDropdownSetting<{enumType}>", group, header, server, Lit(label),
                    $"Base.DefaultOptionIndex = IndexOf(target.{p});",
                    $"target.{p} = Values[ValidatedSelectedIndex];",
                    after
                );
            }
            else if (type.SpecialType == SpecialType.System_Boolean)
            {
                yield return Class(name, "CustomTwoButtonSetting", group, header, server, $"{Lit(label)}, \"Off\", \"On\"",
                    $"Base.DefaultIsB = target.{p};",
                    $"target.{p} = IsOptionB;",
                    after
                );
            }
            else if (IsNumber(type))
            {
                string cast = Cast(type);
                string read = nullable ? $"target.{p} ?? {F(min)}" : $"target.{p}";
                string assignment = cast.Length == 0
                    ? $"target.{p} = SelectedValueFloat;"
                    : $"target.{p} = {cast}SelectedValueFloat;";

                yield return Slider(name, group, header, server, label, min, max,
                    $"DefaultValue = ToolGunMenu.Clamp({read}, {F(min)}, {F(max)});",
                    assignment,
                    after
                );
            }
            else if (typeName == "UnityEngine.Color")
            {
                yield return ColorSlider(name + "R", group, header, server, label + " R", p, "r", after);
                yield return ColorSlider(name + "G", group, header, server, label + " G", p, "g", after);
                yield return ColorSlider(name + "B", group, header, server, label + " B", p, "b", after);
            }
            else if (typeName == "UnityEngine.Vector2")
            {
                yield return VectorSlider(name + "Min", group, header, server, label + " Min", p, "x", min, max, after);
                yield return VectorSlider(name + "Max", group, header, server, label + " Max", p, "y", min, max, after);
            }
            else if (typeName == "UnityEngine.Vector3")
            {
                yield return VectorSlider(name + "X", group, header, server, label + " X", p, "x", min, max, after);
                yield return VectorSlider(name + "Y", group, header, server, label + " Y", p, "y", min, max, after);
                yield return VectorSlider(name + "Z", group, header, server, label + " Z", p, "z", min, max, after);
            }
            else
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedType, prop.Locations.FirstOrDefault(), prop.Name, typeName));
        }

        private static Generated ColorSlider(string name, string group, string header, string server, string label,
            string prop, string channel, string? after) =>
            Slider(name, group, header, server, label, 0f, 1f,
                $"DefaultValue = ToolGunMenu.Clamp(target.{prop}.{channel}, 0f, 1f);",
                $"var value = target.{prop};\n                value.{channel} = SelectedValueFloat;\n                target.{prop} = value;",
                after
            );

        private static Generated VectorSlider(string name, string group, string header, string server, string label,
            string prop, string axis, float min, float max, string? after) =>
            Slider(name, group, header, server, label, min, max,
                $"DefaultValue = ToolGunMenu.Clamp(target.{prop}.{axis}, {F(min)}, {F(max)});",
                $"var value = target.{prop};\n                value.{axis} = SelectedValueFloat;\n                target.{prop} = value;",
                after
            );

        private static Generated Slider(string name, string group, string header, string server, string label, float min, float max, string personalize, string update, string? after) =>
            Class(name, "CustomSliderSetting", group, header, server, $"{Lit(label)}, {F(min)}, {F(max)}", personalize, update, after);

        private static Generated Class(string name, string baseType, string group, string header, string server, string ctorArgs, string personalize, string update, string? after)
        {
            string extra = string.IsNullOrWhiteSpace(after) ? string.Empty : $"\n                {after}";
            string code = $@"
    public class {name}Setting : {baseType}
    {{
        public static int SettingId => Main.Instance.Config.{name}SettingId;

        public {name}Setting() : base(SettingId, {ctorArgs})
        {{
        }}

        public override CustomHeader Header => ToolGunHeaders.{header};

        protected override bool CanView(Player player) => ObjectSettingsHelper.CanViewServer<{server}>(player);

        protected override CustomSetting CreateDuplicate() => new {name}Setting();

        protected override void PersonalizeSetting()
        {{
            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out {server}? target) && target != null)
            {{
                {personalize}
            }}
        }}

        protected override void HandleSettingUpdate()
        {{
            if (LastUpdateType == SettingResponseType.Initial)
                return;

            if (KnownOwner != null && ObjectSettingsHelper.TryGetServer(KnownOwner, out {server}? target) && target != null)
            {{
                {update}{extra}
            }}
        }}
    }}
";
            return new Generated(name + "Setting", code);
        }

        private static string Wrap(string body) => @"// <auto-generated/>
#nullable enable
using LabApi.Features.Wrappers;
using SecretAPI.Features.UserSettings;

namespace ThaumielMapEditor.ToolGun.Utilities.Settings.Objects
{" + body + "}\n";

        private static string Registry(List<string> classes)
        {
            StringBuilder sb = new();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("using SecretAPI.Features.UserSettings;");
            sb.AppendLine("using ThaumielMapEditor.ToolGun.Utilities.Settings.Objects;");
            sb.AppendLine();
            sb.AppendLine("namespace ThaumielMapEditor.ToolGun.Utilities.Settings");
            sb.AppendLine("{");
            sb.AppendLine("    internal static class GeneratedSettings");
            sb.AppendLine("    {");
            sb.AppendLine("        public static CustomSetting[] Create() => new CustomSetting[]");
            sb.AppendLine("        {");
            foreach (string c in classes)
                sb.AppendLine($"            new {c}(),");
            sb.AppendLine("        };");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static bool IsNumber(ITypeSymbol type) => type.SpecialType is
            SpecialType.System_Single or
            SpecialType.System_Double or
            SpecialType.System_Int32 or
            SpecialType.System_UInt32 or
            SpecialType.System_Int16 or
            SpecialType.System_UInt16 or
            SpecialType.System_Byte or
            SpecialType.System_SByte or
            SpecialType.System_Int64 or
            SpecialType.System_UInt64;

        private static string Cast(ITypeSymbol type) => type.SpecialType switch
        {
            SpecialType.System_Int32 => "(int)",
            SpecialType.System_UInt32 => "(uint)",
            SpecialType.System_Int16 => "(short)",
            SpecialType.System_UInt16 => "(ushort)",
            SpecialType.System_Byte => "(byte)",
            SpecialType.System_SByte => "(sbyte)",
            SpecialType.System_Int64 => "(long)",
            SpecialType.System_UInt64 => "(ulong)",
            SpecialType.System_Double => "(double)",
            _ => string.Empty,
        };

        private static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture) + "f";

        private static string Lit(string s) => Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(s, true);

        private sealed class Entry
        {
            public Entry(IPropertySymbol property, AttributeData attribute, int order)
            {
                Property = property;
                Attribute = attribute;
                Order = order;
            }

            public IPropertySymbol Property { get; }
            public AttributeData Attribute { get; }
            public int Order { get; }

            public string Group => (Property.ContainingType.ContainingType ?? Property.ContainingType).Name;
        }

        private readonly struct Generated
        {
            public Generated(string className, string code)
            {
                ClassName = className;
                Code = code;
            }

            public string ClassName { get; }
            public string Code { get; }
        }
    }
}