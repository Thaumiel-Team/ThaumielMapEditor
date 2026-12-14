using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ThaumielMapEditor.Generators
{
    [Generator]
    public sealed class BlockyBlockGenerator : IIncrementalGenerator
    {
        private static readonly DiagnosticDescriptor EmptyName = new(
            "TME101",
            "Blocky block name is empty",
            "Member '{0}' has an empty Blocky block name",
            "BlockyBlocks",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static readonly DiagnosticDescriptor DuplicateBlock = new(
            "TME102",
            "Duplicate Blocky block",
            "Blocky block '{0}' is generated more than once and was skipped",
            "BlockyBlocks",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static readonly DiagnosticDescriptor UnsupportedMember = new(
            "TME103",
            "Unsupported Blocky member",
            "Member '{0}' cannot be turned into a Blocky block. {1}.",
            "BlockyBlocks",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static readonly DiagnosticDescriptor DuplicateClass = new(
            "TME104",
            "Duplicate Blocky block class",
            "Blocky block class '{0}' is generated more than once and was skipped",
            "BlockyBlocks",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<(Compilation Left, AnalyzerConfigOptionsProvider Right)> input = context.CompilationProvider.Combine(context.AnalyzerConfigOptionsProvider);
            context.RegisterSourceOutput(input, static (c, tuple) =>
            {
                tuple.Right.GlobalOptions.TryGetValue("build_property.UnityEnumsDir", out string? enumsDir);
                tuple.Right.GlobalOptions.TryGetValue("build_property.UnityBlockyDefsDir", out string? defsDir);
                Execute(c, tuple.Left, ParseUnityEnums(enumsDir), defsDir);
            });
        }

        private static IReadOnlyDictionary<string, string> ParseUnityEnums(string? directory)
        {
            Dictionary<string, string> enums = new(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                return enums;

            string[] files;

            try
            {
                files = Directory.GetFiles(directory, "*.cs");
            }
            catch (IOException)
            {
                return enums;
            }
            catch (UnauthorizedAccessException)
            {
                return enums;
            }

            foreach (string file in files)
            {
                string source;

                try
                {
                    source = File.ReadAllText(file);
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(source))
                    continue;

                string ns = "Assets.Scripts.Enums";
                Match namespaceMatch = Regex.Match(source, @"\bnamespace\s+([A-Za-z_][A-Za-z0-9_\.]*)");

                if (namespaceMatch.Success)
                    ns = namespaceMatch.Groups[1].Value;

                foreach (Match match in Regex.Matches(source, @"\benum\s+([A-Za-z_][A-Za-z0-9_]*)"))
                    enums[match.Groups[1].Value] = ns + "." + match.Groups[1].Value;
            }

            return enums;
        }

        private static void Execute(SourceProductionContext context, Compilation compilation, IReadOnlyDictionary<string, string> unityEnums, string? unityDefsDir)
        {
            INamedTypeSymbol? parser = compilation.Assembly.GetTypeByMetadataName("ThaumielMapEditor.API.Helpers.ArgumentsParser");

            if (parser == null || !parser.Locations.Any(static location => location.IsInSource))
                return;

            List<MemberSpec> members = [];
            Walk(compilation.Assembly.GlobalNamespace, members);

            HashSet<string> blockIds = new(StringComparer.Ordinal);
            HashSet<string> classNames = new(StringComparer.Ordinal);
            List<ParserEntry> entries = [];
            List<UnityBlock> unityBlocks = [];

            foreach (MemberSpec spec in members)
            {
                foreach (Generated candidate in Build(spec, context, unityEnums))
                {
                    if (!blockIds.Add(candidate.BlockId))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(DuplicateBlock, spec.Member.Locations.FirstOrDefault(), candidate.BlockId));
                        continue;
                    }

                    if (!classNames.Add(candidate.ClassName))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(DuplicateClass, spec.Member.Locations.FirstOrDefault(), candidate.ClassName));
                        continue;
                    }

                    context.AddSource(candidate.ClassName + ".g.cs", candidate.Code);
                    entries.Add(candidate.Entry);

                    if (candidate.Unity != null)
                        unityBlocks.Add(candidate.Unity);
                }
            }

            context.AddSource("GeneratedBlockyBlocks.g.cs", Registry(entries));

            if (unityBlocks.Count > 0 && !string.IsNullOrWhiteSpace(unityDefsDir) && Directory.Exists(unityDefsDir))
            {
                try
                {
                    File.WriteAllText(Path.Combine(unityDefsDir!, "GeneratedBlockyDefs.g.cs"), UnityRegistry(unityBlocks), new UTF8Encoding(false));
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        private static void Walk(INamespaceOrTypeSymbol container, List<MemberSpec> output)
        {
            foreach (ISymbol member in container.GetMembers())
            {
                if (member is INamespaceSymbol ns)
                {
                    Walk(ns, output);
                    continue;
                }

                if (member is not INamedTypeSymbol type)
                    continue;

                if (type.TypeKind is TypeKind.Class or TypeKind.Struct or TypeKind.Interface)
                {
                    foreach (ISymbol child in type.GetMembers())
                    {
                        if (child is IMethodSymbol method)
                        {
                            if (method.MethodKind == MethodKind.Ordinary && !method.IsImplicitlyDeclared)
                                Add(method, output);
                        }
                        else if (child is IPropertySymbol property)
                        {
                            if (!property.IsIndexer && !property.IsImplicitlyDeclared)
                                Add(property, output);
                        }
                        else if (child is IFieldSymbol field)
                        {
                            if (!field.IsImplicitlyDeclared && field.AssociatedSymbol == null && field.ContainingType.TypeKind != TypeKind.Enum)
                                Add(field, output);
                        }
                    }
                }

                Walk(type, output);
            }
        }

        private static void Add(ISymbol member, List<MemberSpec> output)
        {
            foreach (AttributeData attribute in member.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() == "ThaumielMapEditor.API.Attributes.BlockyBlockAttribute")
                {
                    output.Add(new MemberSpec(member, attribute));
                    return;
                }
            }
        }

        private static IEnumerable<Generated> Build(MemberSpec spec, SourceProductionContext context, IReadOnlyDictionary<string, string> unityEnums)
        {
            ISymbol member = spec.Member;
            INamedTypeSymbol type = member.ContainingType;

            if (type.TypeKind == TypeKind.Struct)
            {
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "Value type containers are not supported."));
                yield break;
            }

            if (!IsAccessible(type))
            {
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "The declaring type is not accessible from generated code."));
                yield break;
            }

            if (member is IMethodSymbol method)
            {
                if (!IsSupported(method, context, member))
                    yield break;

                if (!IsAccessible(method))
                {
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "The member is not accessible from generated code."));
                    yield break;
                }

                string name = ReadString(spec.Attribute, "Name") ?? string.Empty;

                if (string.IsNullOrWhiteSpace(name))
                {
                    context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                    yield break;
                }

                yield return BuildMethod(type, method, name, ParseAliases(spec.Attribute), spec.Attribute, unityEnums);
                yield break;
            }

            string baseName = ReadString(spec.Attribute, "Name") ?? string.Empty;
            string? getName = ReadString(spec.Attribute, "GetName");
            string? setName = ReadString(spec.Attribute, "SetName");
            bool generateGet = ReadBool(spec.Attribute, "GenerateGet", true);
            bool generateSet = ReadBool(spec.Attribute, "GenerateSet", true);

            if (string.IsNullOrWhiteSpace(baseName) && string.IsNullOrWhiteSpace(getName) && string.IsNullOrWhiteSpace(setName))
            {
                context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                yield break;
            }

            if (member is IPropertySymbol property)
            {
                if (property.ExplicitInterfaceImplementations.Length > 0)
                {
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "Explicit interface properties are not supported."));
                    yield break;
                }

                if (!IsSupportedType(property.Type, context, member))
                    yield break;

                bool generated = false;

                if (generateGet && property.GetMethod != null && IsAccessible(property.GetMethod))
                {
                    string id = getName ?? baseName + "_get";

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                    }
                    else
                    {
                        generated = true;
                        yield return BuildGetter(type, property, id, spec.Attribute);
                    }
                }

                if (generateSet && property.SetMethod != null && IsAccessible(property.SetMethod))
                {
                    string id = setName ?? baseName + "_set";

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                    }
                    else
                    {
                        generated = true;
                        yield return BuildSetter(type, property, id, spec.Attribute, unityEnums);
                    }
                }

                if (!generated)
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "No accessible getter or setter was found."));

                yield break;
            }

            if (member is IFieldSymbol field)
            {
                if (!IsSupportedType(field.Type, context, member))
                    yield break;

                if (!IsAccessible(field))
                {
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "The member is not accessible from generated code."));
                    yield break;
                }

                bool generated = false;

                if (generateGet)
                {
                    string id = getName ?? baseName + "_get";

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                    }
                    else
                    {
                        generated = true;
                        yield return BuildFieldGetter(type, field, id, spec.Attribute);
                    }
                }

                if (generateSet && !field.IsReadOnly && !field.IsConst)
                {
                    string id = setName ?? baseName + "_set";

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(EmptyName, member.Locations.FirstOrDefault(), member.Name));
                    }
                    else
                    {
                        generated = true;
                        yield return BuildFieldSetter(type, field, id, spec.Attribute, unityEnums);
                    }
                }

                if (!generated)
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "No accessible getter or setter was found."));

                yield break;
            }
        }

        private static bool IsSupported(IMethodSymbol method, SourceProductionContext context, ISymbol member)
        {
            if (method.IsGenericMethod)
            {
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "Generic methods are not supported."));
                return false;
            }

            if (method.ExplicitInterfaceImplementations.Length > 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "Explicit interface methods are not supported."));
                return false;
            }

            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (parameter.RefKind != RefKind.None)
                {
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "ref, out and in parameters are not supported."));
                    return false;
                }

                if (parameter.IsParams)
                {
                    context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, "params parameters are not supported."));
                    return false;
                }

                if (!IsSupportedType(parameter.Type, context, member))
                    return false;
            }

            if (!method.ReturnsVoid)
                return IsSupportedType(method.ReturnType, context, member);

            return true;
        }

        private static bool IsSupportedType(ITypeSymbol type, SourceProductionContext context, ISymbol member)
        {
            ITypeSymbol original = type;

            if (type is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                type = named.TypeArguments[0];

            if (type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || type.IsRefLikeType)
            {
                context.ReportDiagnostic(Diagnostic.Create(UnsupportedMember, member.Locations.FirstOrDefault(), member.Name, $"Type '{original.ToDisplayString()}' cannot be stored as a Blockly input."));
                return false;
            }

            return true;
        }

        private static bool IsAccessible(ISymbol symbol) =>
            symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

        private static bool IsAccessible(INamedTypeSymbol type)
        {
            for (INamedTypeSymbol? current = type; current != null; current = current.ContainingType)
            {
                if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
                    return false;
            }

            return true;
        }

        private static string? ReadString(AttributeData attribute, string name)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == name)
                    return argument.Value.Value as string;
            }

            if (attribute.AttributeConstructor is { } constructor)
            {
                for (int i = 0; i < constructor.Parameters.Length && i < attribute.ConstructorArguments.Length; i++)
                {
                    if (string.Equals(constructor.Parameters[i].Name, name, StringComparison.OrdinalIgnoreCase))
                        return attribute.ConstructorArguments[i].Value as string;
                }
            }

            return null;
        }

        private static bool ReadBool(AttributeData attribute, string name, bool fallback)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == name && argument.Value.Value is bool value)
                    return value;
            }

            return fallback;
        }

        private static Dictionary<string, List<string>> ParseAliases(AttributeData attribute)
        {
            Dictionary<string, List<string>> aliases = new(StringComparer.Ordinal);
            string? text = ReadString(attribute, "ParameterAliases");

            if (string.IsNullOrWhiteSpace(text))
                return aliases;

            foreach (string part in text!.Split(','))
            {
                string[] pair = part.Split('=');

                if (pair.Length != 2)
                    continue;

                string parameter = pair[0].Trim();
                string alias = pair[1].Trim();

                if (parameter.Length == 0 || alias.Length == 0)
                    continue;

                if (!aliases.TryGetValue(parameter, out List<string>? values))
                {
                    values = [];
                    aliases[parameter] = values;
                }

                values.Add(alias);
            }

            return aliases;
        }

        private static Generated BuildMethod(INamedTypeSymbol type, IMethodSymbol method, string blockId, Dictionary<string, List<string>> aliases, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            string className = ClassName(type, method, method.ReturnsVoid ? "Statement" : "Return");
            bool isStatic = method.IsStatic;
            string targetType = TypeName(type);
            string target = isStatic ? targetType : "target";

            List<ParameterSpec> parameters = [];
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                string parameterName = method.Parameters[i].Name;
                List<string> values = aliases.TryGetValue(parameterName, out List<string>? aliasesForParameter) ? aliasesForParameter : [];
                parameters.Add(new ParameterSpec(parameterName, $"Arg{i}_{Pascal(parameterName)}", values));
            }

            StringBuilder sb = new();
            WriteHeader(sb, className);

            foreach (ParameterSpec parameter in parameters)
            {
                sb.AppendLine($"        public object? {parameter.PropertyName} {{ get; set; }}");
                sb.AppendLine();
            }

            sb.AppendLine(method.ReturnsVoid ? "        public override void Execute()" : "        public override object? ReturnExecute()");
            sb.AppendLine("        {");

            if (!isStatic)
            {
                string resolve = method.ReturnsVoid
                    ? "ResolveTarget(BlockExecution.Current?.PendingObject)"
                    : "ResolveTarget()";
                sb.AppendLine($"            if ({resolve} is not {targetType} target)");
                sb.AppendLine(method.ReturnsVoid ? "                return;" : "                return null;");
                sb.AppendLine();
            }

            string arguments = string.Join(", ", method.Parameters.Select((parameter, index) =>
                Conversion(parameter.Type, parameters[index].PropertyName, DefaultLiteral(parameter), false)));

            if (method.ReturnsVoid)
            {
                sb.AppendLine($"            {target}.{method.Name}({arguments});");
            }
            else
                sb.AppendLine($"            return {target}.{method.Name}({arguments});");

            sb.AppendLine("        }");
            WriteFooter(sb);

            ParserEntry entry = new(blockId, className, isStatic ? null : Target(attribute, type), parameters);
            UnityBlock? unity = BuildUnityMethod(type, method, blockId, attribute, unityEnums);
            return new Generated(blockId, className, sb.ToString(), entry, unity);
        }

        private static Generated BuildGetter(INamedTypeSymbol type, IPropertySymbol property, string blockId, AttributeData attribute)
        {
            string className = ClassName(type, property, "Get");
            bool isStatic = property.GetMethod!.IsStatic;
            string targetType = TypeName(type);
            string target = isStatic ? targetType : "target";

            StringBuilder sb = new();
            WriteHeader(sb, className);
            sb.AppendLine("        public override object? ReturnExecute()");
            sb.AppendLine("        {");

            if (!isStatic)
            {
                sb.AppendLine($"            if (ResolveTarget() is not {targetType} target)");
                sb.AppendLine("                return null;");
                sb.AppendLine();
            }

            sb.AppendLine($"            return {target}.{property.Name};");
            sb.AppendLine("        }");
            WriteFooter(sb);

            ParserEntry entry = new(blockId, className, isStatic ? null : Target(attribute, type), []);
            UnityBlock? unity = BuildUnityGetter(type, property, blockId, attribute);
            return new Generated(blockId, className, sb.ToString(), entry, unity);
        }

        private static Generated BuildSetter(INamedTypeSymbol type, IPropertySymbol property, string blockId, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            string className = ClassName(type, property, "Set");
            bool isStatic = property.SetMethod!.IsStatic;
            string targetType = TypeName(type);
            string target = isStatic ? targetType : "target";
            string current = $"{target}.{property.Name}";
            string conversion = Conversion(property.Type, "Value", current, true);

            StringBuilder sb = new();
            WriteHeader(sb, className);
            sb.AppendLine("        public object? Value { get; set; }");
            sb.AppendLine();
            sb.AppendLine("        public override void Execute()");
            sb.AppendLine("        {");

            if (!isStatic)
            {
                sb.AppendLine($"            if (ResolveTarget(BlockExecution.Current?.PendingObject) is not {targetType} target)");
                sb.AppendLine("                return;");
                sb.AppendLine();
            }

            sb.AppendLine($"            {current} = {conversion};");
            sb.AppendLine("        }");
            WriteFooter(sb);

            ParserEntry entry = new(blockId, className, isStatic ? null : Target(attribute, type), [new ParameterSpec(Camel(property.Name), "Value")]);
            UnityBlock? unity = BuildUnitySetter(type, property, blockId, attribute, unityEnums);
            return new Generated(blockId, className, sb.ToString(), entry, unity);
        }

        private static Generated BuildFieldGetter(INamedTypeSymbol type, IFieldSymbol field, string blockId, AttributeData attribute)
        {
            string className = ClassName(type, field, "Get");
            bool isStatic = field.IsStatic;
            string targetType = TypeName(type);
            string target = isStatic ? targetType : "target";

            StringBuilder sb = new();
            WriteHeader(sb, className);
            sb.AppendLine("        public override object? ReturnExecute()");
            sb.AppendLine("        {");

            if (!isStatic)
            {
                sb.AppendLine($"            if (ResolveTarget() is not {targetType} target)");
                sb.AppendLine("                return null;");
                sb.AppendLine();
            }

            sb.AppendLine($"            return {target}.{field.Name};");
            sb.AppendLine("        }");
            WriteFooter(sb);

            ParserEntry entry = new(blockId, className, isStatic ? null : Target(attribute, type), []);
            UnityBlock? unity = BuildUnityGetter(type, field, blockId, attribute);
            return new Generated(blockId, className, sb.ToString(), entry, unity);
        }

        private static Generated BuildFieldSetter(INamedTypeSymbol type, IFieldSymbol field, string blockId, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            string className = ClassName(type, field, "Set");
            bool isStatic = field.IsStatic;
            string targetType = TypeName(type);
            string target = isStatic ? targetType : "target";
            string current = $"{target}.{field.Name}";
            string conversion = Conversion(field.Type, "Value", current, true);

            StringBuilder sb = new();
            WriteHeader(sb, className);
            sb.AppendLine("        public object? Value { get; set; }");
            sb.AppendLine();
            sb.AppendLine("        public override void Execute()");
            sb.AppendLine("        {");

            if (!isStatic)
            {
                sb.AppendLine($"            if (ResolveTarget(BlockExecution.Current?.PendingObject) is not {targetType} target)");
                sb.AppendLine("                return;");
                sb.AppendLine();
            }

            sb.AppendLine($"            {current} = {conversion};");
            sb.AppendLine("        }");
            WriteFooter(sb);

            ParserEntry entry = new(blockId, className, isStatic ? null : Target(attribute, type), [new ParameterSpec(Camel(field.Name), "Value")]);
            UnityBlock? unity = BuildUnitySetter(type, field, blockId, attribute, unityEnums);
            return new Generated(blockId, className, sb.ToString(), entry, unity);
        }

        private static string Conversion(ITypeSymbol type, string source, string current, bool forSetter)
        {
            bool nullable = type is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

            if (nullable && type is INamedTypeSymbol nullableType)
                type = nullableType.TypeArguments[0];

            string typeName = TypeName(type);
            string defaultExpr = current;

            if (nullable)
                defaultExpr = $"{current} ?? {DefaultValue(type)}";

            if (type.SpecialType == SpecialType.System_String)
            {
                if (forSetter && type.NullableAnnotation == NullableAnnotation.Annotated)
                    return $"ResolveTyped<string>({source}, {current} ?? string.Empty)";

                if (defaultExpr == "null")
                    defaultExpr = "string.Empty";

                return $"ResolveString({source}, {defaultExpr})";
            }

            switch (type.SpecialType)
            {
                case SpecialType.System_Boolean:
                    return $"ResolveBool({source}, {defaultExpr})";

                case SpecialType.System_Single:
                    return $"ResolveFloat({source}, {defaultExpr})";

                case SpecialType.System_Double:
                    return $"ResolveDouble({source}, {defaultExpr})";

                case SpecialType.System_Int32:
                    return $"ResolveInt({source}, {defaultExpr})";

                case SpecialType.System_Int64:
                    return $"ResolveLong({source}, {defaultExpr})";

                case SpecialType.System_Byte:
                    return $"(byte)ResolveInt({source}, {defaultExpr})";

                case SpecialType.System_SByte:
                    return $"(sbyte)ResolveInt({source}, {defaultExpr})";

                case SpecialType.System_Int16:
                    return $"(short)ResolveInt({source}, {defaultExpr})";

                case SpecialType.System_UInt16:
                    return $"(ushort)ResolveInt({source}, {defaultExpr})";

                case SpecialType.System_UInt32:
                    return $"(uint)ResolveLong({source}, {defaultExpr})";

                case SpecialType.System_Object:
                    return $"ResolveValue({source})";
            }

            if (type.TypeKind == TypeKind.Enum)
                return $"ResolveEnum<{typeName}>({source}, {defaultExpr})";

            if (typeName == "global::UnityEngine.Vector2")
                return $"ResolveVector2({source}, {defaultExpr})";

            if (typeName == "global::UnityEngine.Vector3")
                return $"ResolveVector3({source}, {defaultExpr})";

            return $"ResolveTyped<{typeName}>({source}, {defaultExpr})";
        }

        private static string DefaultLiteral(IParameterSymbol parameter)
        {
            ITypeSymbol type = UnwrapNullable(parameter.Type);

            if (!parameter.HasExplicitDefaultValue)
            {
                if (parameter.Type.IsReferenceType && parameter.Type.NullableAnnotation == NullableAnnotation.Annotated)
                    return "null";

                return DefaultValue(type);
            }

            object? value = parameter.ExplicitDefaultValue;

            if (value == null)
                return "null";

            return Literal(value, type);
        }

        private static string DefaultValue(ITypeSymbol type)
        {
            type = UnwrapNullable(type);

            return type.SpecialType switch
            {
                SpecialType.System_String => "string.Empty",
                SpecialType.System_Boolean => "false",
                SpecialType.System_Single => "0f",
                SpecialType.System_Double => "0d",
                SpecialType.System_Int32 => "0",
                SpecialType.System_Int64 => "0L",
                SpecialType.System_Byte => "(byte)0",
                SpecialType.System_SByte => "(sbyte)0",
                SpecialType.System_Int16 => "(short)0",
                SpecialType.System_UInt16 => "(ushort)0",
                SpecialType.System_UInt32 => "0u",
                SpecialType.System_UInt64 => "0UL",
                SpecialType.System_Decimal => "0m",
                SpecialType.System_Char => "'\\0'",
                _ => $"default({TypeName(type)})"
            };
        }

        private static string Literal(object value, ITypeSymbol type)
        {
            if (type.TypeKind == TypeKind.Enum)
                return $"({TypeName(type)})({Convert.ToInt64(value, CultureInfo.InvariantCulture)})";

            return type.SpecialType switch
            {
                SpecialType.System_String => SymbolDisplay.FormatLiteral((string)value, true),
                SpecialType.System_Boolean => (bool)value ? "true" : "false",
                SpecialType.System_Char => SymbolDisplay.FormatLiteral((char)value, true),
                SpecialType.System_Single => Convert.ToSingle(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture) + "f",
                SpecialType.System_Double => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture) + "d",
                SpecialType.System_Decimal => Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "m",
                SpecialType.System_Int64 => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "L",
                SpecialType.System_UInt32 => Convert.ToUInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "u",
                SpecialType.System_UInt64 => Convert.ToUInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + "UL",
                SpecialType.System_Byte => "(byte)" + Convert.ToByte(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_SByte => "(sbyte)" + Convert.ToSByte(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_Int16 => "(short)" + Convert.ToInt16(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_UInt16 => "(ushort)" + Convert.ToUInt16(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_Int32 => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                _ => $"default({TypeName(type)})"
            };
        }

        private static ITypeSymbol UnwrapNullable(ITypeSymbol type)
        {
            if (type is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                return named.TypeArguments[0];

            return type;
        }

        private static string ClassName(INamedTypeSymbol type, ISymbol member, string side)
        {
            string typeName = TypeName(type)
                .Replace("global::", string.Empty)
                .Replace('.', '_')
                .Replace('+', '_')
                .Replace('<', '_')
                .Replace('>', '_')
                .Replace(',', '_')
                .Replace(' ', '_')
                .Replace('`', '_');

            string signature = member is IMethodSymbol method
                ? "_" + string.Join("_", method.Parameters.Select(static parameter => Sanitize(parameter.Type.Name)))
                : string.Empty;

            return $"{typeName}_{member.Name}{signature}_{side}_Block";
        }

        private static string Sanitize(string value)
        {
            StringBuilder sb = new(value.Length);

            foreach (char c in value)
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');

            return sb.ToString();
        }

        private static string TargetKey(INamedTypeSymbol type)
        {
            INamedTypeSymbol outer = type;

            while (outer.ContainingType != null)
                outer = outer.ContainingType;

            return outer.Name;
        }

        private static string Target(AttributeData attribute, INamedTypeSymbol type) =>
            ReadString(attribute, "Target") ?? TargetKey(type);

        private static string TypeName(ITypeSymbol type) =>
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        private static string Pascal(string name) =>
            string.IsNullOrEmpty(name) ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        private static string Camel(string name) =>
            string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);

        private static void WriteHeader(StringBuilder sb, string className)
        {
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable enable");
            sb.AppendLine();
            sb.AppendLine("namespace ThaumielMapEditor.API.Helpers.BlockParser");
            sb.AppendLine("{");
            sb.AppendLine($"    public sealed class {className} : global::ThaumielMapEditor.API.Helpers.BlockParser.BlockBase");
            sb.AppendLine("    {");
        }

        private static void WriteFooter(StringBuilder sb)
        {
            sb.AppendLine("    }");
            sb.AppendLine("}");
        }

        private static string Registry(List<ParserEntry> entries)
        {
            StringBuilder sb = new();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable enable");
            sb.AppendLine();
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using ThaumielMapEditor.API.Extensions;");
            sb.AppendLine("using ThaumielMapEditor.API.Helpers.BlockParser;");
            sb.AppendLine();
            sb.AppendLine("namespace ThaumielMapEditor.API.Helpers");
            sb.AppendLine("{");
            sb.AppendLine("    public partial class ArgumentsParser");
            sb.AppendLine("    {");
            sb.AppendLine("        private static void AddGeneratedBlockParsers(Dictionary<string, Func<Dictionary<string, object>, object?>> parsers)");
            sb.AppendLine("        {");

            foreach (ParserEntry entry in entries)
            {
                string id = SymbolDisplay.FormatLiteral(entry.BlockId, true);

                if (entry.TargetKey == null && entry.Arguments.Count == 0)
                {
                    sb.AppendLine($"            parsers[{id}] = d => new {entry.ClassName}();");
                    continue;
                }

                sb.AppendLine($"            parsers[{id}] = d => new {entry.ClassName}");
                sb.AppendLine("            {");

                if (entry.TargetKey != null)
                    sb.AppendLine($"                Target = ParseValue(d.GetValueOrDefault({SymbolDisplay.FormatLiteral(entry.TargetKey, true)})),");

                foreach (ParameterSpec argument in entry.Arguments)
                {
                    string key = SymbolDisplay.FormatLiteral(argument.Key, true);

                    if (argument.Aliases.Count == 0)
                    {
                        sb.AppendLine($"                {argument.PropertyName} = ParseValue(d.GetValueOrDefault({key})),");
                    }
                    else
                    {
                        string aliases = string.Join(", ", argument.Aliases.Select(static alias => SymbolDisplay.FormatLiteral(alias, true)));
                        sb.AppendLine($"                {argument.PropertyName} = ParseValue(GetValueAny(d, {key}, {aliases})),");
                    }
                }

                sb.AppendLine("            };");
            }

            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        private static object? GetValueAny(Dictionary<string, object> values, string key, params string[] aliases)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (values.TryGetValue(key, out object? value) && value != null)");
            sb.AppendLine("                return value;");
            sb.AppendLine();
            sb.AppendLine("            foreach (string alias in aliases)");
            sb.AppendLine("            {");
            sb.AppendLine("                if (values.TryGetValue(alias, out value) && value != null)");
            sb.AppendLine("                    return value;");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return null;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static UnityBlock? BuildUnityMethod(INamedTypeSymbol type, IMethodSymbol method, string blockId, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            if (!ReadBool(attribute, "UnityGenerate", true))
                return null;

            string category = ReadString(attribute, "UnityCategory") ?? Target(attribute, type);
            string color = ReadString(attribute, "UnityColor") ?? ColorForCategory(category);
            string? tooltip = ReadString(attribute, "UnityTooltip") ?? Summary(method);
            string? explanation = ReadString(attribute, "UnityExplanation") ?? string.Empty;
            string message = ReadString(attribute, "UnityMessage") ?? DefaultMessage(category, method);
            bool output = !method.ReturnsVoid;
            string? outputType = output ? ReadString(attribute, "UnityOutputType") ?? MapOutputType(method.ReturnType) : null;
            string? targetKey = method.IsStatic ? null : Target(attribute, type);
            Dictionary<string, UnityArgument> overrides = ParseUnityArguments(attribute);
            List<UnityArgument> arguments = [];

            if (targetKey != null)
                arguments.Add(UnityArgument.Value(targetKey));

            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (overrides.TryGetValue(parameter.Name, out UnityArgument? spec))
                {
                    arguments.Add(spec);
                }
                else
                    arguments.Add(InferUnityArgument(parameter, unityEnums));
            }

            return new UnityBlock(blockId, category, color, tooltip, explanation, message, output, outputType, targetKey, arguments);
        }

        private static UnityBlock? BuildUnityGetter(INamedTypeSymbol type, IPropertySymbol property, string blockId, AttributeData attribute)
        {
            if (!ReadBool(attribute, "UnityGenerate", true))
                return null;

            string category = ReadString(attribute, "UnityCategory") ?? Target(attribute, type);
            string color = ReadString(attribute, "UnityColor") ?? ColorForCategory(category);
            string? tooltip = ReadString(attribute, "UnityTooltip") ?? Summary(property);
            string? explanation = ReadString(attribute, "UnityExplanation") ?? string.Empty;
            string message = ReadString(attribute, "UnityGetMessage") ?? ReadString(attribute, "UnityMessage") ?? $"Get {property.Name} of {category}: %1";
            string outputType = ReadString(attribute, "UnityOutputType") ?? MapOutputType(property.Type);
            string? targetKey = property.GetMethod!.IsStatic ? null : Target(attribute, type);
            List<UnityArgument> arguments = targetKey == null ? [] : [UnityArgument.Value(targetKey)];
            return new UnityBlock(blockId, category, color, tooltip, explanation, message, true, outputType, targetKey, arguments);
        }

        private static UnityBlock? BuildUnityGetter(INamedTypeSymbol type, IFieldSymbol field, string blockId, AttributeData attribute)
        {
            if (!ReadBool(attribute, "UnityGenerate", true))
                return null;

            string category = ReadString(attribute, "UnityCategory") ?? Target(attribute, type);
            string color = ReadString(attribute, "UnityColor") ?? ColorForCategory(category);
            string? tooltip = ReadString(attribute, "UnityTooltip") ?? Summary(field);
            string? explanation = ReadString(attribute, "UnityExplanation") ?? string.Empty;
            string message = ReadString(attribute, "UnityGetMessage") ?? ReadString(attribute, "UnityMessage") ?? $"Get {field.Name} of {category}: %1";
            string outputType = ReadString(attribute, "UnityOutputType") ?? MapOutputType(field.Type);
            string? targetKey = field.IsStatic ? null : Target(attribute, type);
            List<UnityArgument> arguments = targetKey == null ? [] : [UnityArgument.Value(targetKey)];
            return new UnityBlock(blockId, category, color, tooltip, explanation, message, true, outputType, targetKey, arguments);
        }

        private static UnityBlock? BuildUnitySetter(INamedTypeSymbol type, IPropertySymbol property, string blockId, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            if (!ReadBool(attribute, "UnityGenerate", true))
                return null;

            string category = ReadString(attribute, "UnityCategory") ?? Target(attribute, type);
            string color = ReadString(attribute, "UnityColor") ?? ColorForCategory(category);
            string? tooltip = ReadString(attribute, "UnityTooltip") ?? Summary(property);
            string? explanation = ReadString(attribute, "UnityExplanation") ?? string.Empty;
            string message = ReadString(attribute, "UnitySetMessage") ?? ReadString(attribute, "UnityMessage") ?? $"Set {property.Name} of {category}: %1 → %2";
            string? targetKey = property.SetMethod!.IsStatic ? null : Target(attribute, type);
            Dictionary<string, UnityArgument> overrides = ParseUnityArguments(attribute);
            List<UnityArgument> arguments = [];

            if (targetKey != null)
                arguments.Add(UnityArgument.Value(targetKey));

            string key = Camel(property.Name);
            arguments.Add(overrides.TryGetValue(key, out UnityArgument? spec) ? spec : InferUnityArgument(key, property.Type, null, unityEnums));
            return new UnityBlock(blockId, category, color, tooltip, explanation, message, false, null, targetKey, arguments);
        }

        private static UnityBlock? BuildUnitySetter(INamedTypeSymbol type, IFieldSymbol field, string blockId, AttributeData attribute, IReadOnlyDictionary<string, string> unityEnums)
        {
            if (!ReadBool(attribute, "UnityGenerate", true))
                return null;

            string category = ReadString(attribute, "UnityCategory") ?? Target(attribute, type);
            string color = ReadString(attribute, "UnityColor") ?? ColorForCategory(category);
            string? tooltip = ReadString(attribute, "UnityTooltip") ?? Summary(field);
            string? explanation = ReadString(attribute, "UnityExplanation") ?? string.Empty;
            string message = ReadString(attribute, "UnitySetMessage") ?? ReadString(attribute, "UnityMessage") ?? $"Set {field.Name} of {category}: %1 → %2";
            string? targetKey = field.IsStatic ? null : Target(attribute, type);
            Dictionary<string, UnityArgument> overrides = ParseUnityArguments(attribute);
            List<UnityArgument> arguments = [];

            if (targetKey != null)
                arguments.Add(UnityArgument.Value(targetKey));

            string key = Camel(field.Name);
            arguments.Add(overrides.TryGetValue(key, out UnityArgument? spec) ? spec : InferUnityArgument(key, field.Type, null, unityEnums));
            return new UnityBlock(blockId, category, color, tooltip, explanation, message, false, null, targetKey, arguments);
        }

        private static UnityArgument InferUnityArgument(IParameterSymbol parameter, IReadOnlyDictionary<string, string> unityEnums)
        {
            ITypeSymbol type = UnwrapNullable(parameter.Type);
            string? value = parameter.HasExplicitDefaultValue ? UnityLiteral(parameter.ExplicitDefaultValue, type) : null;
            return InferUnityArgument(parameter.Name, type, value, unityEnums);
        }

        private static UnityArgument InferUnityArgument(string name, ITypeSymbol type, string? value, IReadOnlyDictionary<string, string> unityEnums)
        {
            type = UnwrapNullable(type);

            if (type.SpecialType == SpecialType.System_Boolean)
                return UnityArgument.Checkbox(name, value ?? "false");

            if (type.SpecialType == SpecialType.System_String)
                return UnityArgument.Text(name, value ?? string.Empty);

            if (type.TypeKind == TypeKind.Enum)
            {
                if (unityEnums.TryGetValue(type.Name, out string? unityType))
                    return UnityArgument.Dropdown(name, unityType);

                return UnityArgument.DropdownLiteral(name, EnumOptionNames(type));
            }

            if (IsNumeric(type))
                return UnityArgument.Number(name, value ?? "0");

            return UnityArgument.Value(name, UnityTypeName(type));
        }

        private static string UnityTypeName(ITypeSymbol type) => TypeName(type) switch
        {
            "global::UnityEngine.Vector2" => "Vector2",
            "global::UnityEngine.Vector3" => "Vector3",
            "global::UnityEngine.Quaternion" => "Quaternion",
            "global::UnityEngine.Color" => "Color",
            _ => type.Name
        };

        private static List<string> EnumOptionNames(ITypeSymbol type)
        {
            bool flags = type.GetAttributes().Any(static attribute =>
                attribute.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
            List<(ulong Value, string Name)> options = [];

            foreach (ISymbol member in type.GetMembers())
            {
                if (member is not IFieldSymbol field || !field.HasConstantValue)
                    continue;

                ulong numeric = unchecked((ulong)Convert.ToInt64(field.ConstantValue, CultureInfo.InvariantCulture));

                if (flags && numeric != 0 && (numeric & (numeric - 1)) != 0)
                    continue;

                options.Add((numeric, field.Name));
            }

            if (flags)
                options = options.OrderBy(static option => option.Value).ToList();

            return options.Select(static option => option.Name).ToList();
        }

        private static bool IsNumeric(ITypeSymbol type) =>
            type.SpecialType is SpecialType.System_Single
                or SpecialType.System_Double
                or SpecialType.System_Int32
                or SpecialType.System_Int64
                or SpecialType.System_Byte
                or SpecialType.System_SByte
                or SpecialType.System_Int16
                or SpecialType.System_UInt16
                or SpecialType.System_UInt32
                or SpecialType.System_UInt64
                or SpecialType.System_Decimal;

        private static string UnityLiteral(object? value, ITypeSymbol type)
        {
            if (value == null)
                return type.SpecialType == SpecialType.System_String ? string.Empty : "null";

            return type.SpecialType switch
            {
                SpecialType.System_String => (string)value,
                SpecialType.System_Boolean => (bool)value ? "true" : "false",
                SpecialType.System_Single => Convert.ToSingle(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture),
                SpecialType.System_Double => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture),
                SpecialType.System_Decimal => Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_Int64 => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                SpecialType.System_UInt64 => Convert.ToUInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0"
            };
        }

        private static Dictionary<string, UnityArgument> ParseUnityArguments(AttributeData attribute)
        {
            Dictionary<string, UnityArgument> result = new(StringComparer.Ordinal);
            string? text = ReadString(attribute, "UnityArgs");

            if (string.IsNullOrWhiteSpace(text))
                return result;

            foreach (string part in text!.Split(','))
            {
                int equals = part.IndexOf('=');

                if (equals <= 0)
                    continue;

                string name = part.Substring(0, equals).Trim();
                string[] pieces = part.Substring(equals + 1).Split(':');
                string widget = pieces[0].Trim();

                if (name.Length == 0 || widget.Length == 0)
                    continue;

                List<string> values = pieces.Skip(1).Select(static value => value.Trim()).ToList();
                result[name] = new UnityArgument(name, widget, values);
            }

            return result;
        }

        private static string? Summary(ISymbol symbol)
        {
            string? xml = symbol.GetDocumentationCommentXml();

            if (string.IsNullOrWhiteSpace(xml))
                return null;

            try
            {
                XElement root = XElement.Parse("<root>" + xml + "</root>");
                XElement? summary = root.Descendants("summary").FirstOrDefault();
                return summary == null ? null : Normalize(summary.Value);
            }
            catch
            {
                return null;
            }
        }

        private static string Normalize(string value) =>
            string.Join(" ", value.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries));

        private static string DefaultMessage(string category, IMethodSymbol method)
        {
            StringBuilder sb = new();
            sb.Append(SplitName(method.Name));
            sb.Append(' ').Append(category).Append(": %1");

            for (int i = 0; i < method.Parameters.Length; i++)
                sb.Append($"  {method.Parameters[i].Name}: %{i + 2}");

            return sb.ToString();
        }

        private static string SplitName(string name)
        {
            StringBuilder sb = new();

            for (int i = 0; i < name.Length; i++)
            {
                char current = name[i];

                if (i > 0 && char.IsUpper(current) && !char.IsUpper(name[i - 1]))
                    sb.Append(' ');

                sb.Append(current);
            }

            return sb.ToString();
        }

        private static string MapOutputType(ITypeSymbol type)
        {
            type = UnwrapNullable(type);

            switch (type.SpecialType)
            {
                case SpecialType.System_Boolean:
                    return "Boolean";

                case SpecialType.System_String:
                    return "String";

                case SpecialType.System_Single:
                case SpecialType.System_Double:
                case SpecialType.System_Int32:
                case SpecialType.System_Int64:
                case SpecialType.System_Byte:
                case SpecialType.System_SByte:
                case SpecialType.System_Int16:
                case SpecialType.System_UInt16:
                case SpecialType.System_UInt32:
                case SpecialType.System_UInt64:
                case SpecialType.System_Decimal:
                    return "Number";
            }

            if (type.TypeKind == TypeKind.Enum)
                return "String";

            return TypeName(type) switch
            {
                "global::UnityEngine.Vector2" => "Vector2",
                "global::UnityEngine.Vector3" => "Vector3",
                "global::UnityEngine.Quaternion" => "Quaternion",
                _ => type.Name
            };
        }

        private static string ColorForCategory(string category) => category switch
        {
            "Primitive" => "#6A1B9A",
            "Speaker" => "#B71C1C",
            "Door" => "#f14f2a",
            "TextToy" => "#2E7D32",
            "Waypoint" => "#1565C0",
            "Tesla" => "#F9A825",
            "BarbedWire" => "#5D4037",
            "Camera" => "#00838F",
            "Capybara" => "#8D6E63",
            "Clutter" => "#795548",
            "CullingParent" => "#546E7A",
            "Generator" => "#F57F17",
            "Interactable" => "#7B1FA2",
            "Light" => "#FBC02D",
            "Locker" => "#455A64",
            "MetalDetector" => "#E64A19",
            "Phone" => "#1976D2",
            "Pickup" => "#388E3C",
            "PlayerSpawnPoint" => "#512DA8",
            "RagdollSpawner" => "#616161",
            "Target" => "#C62828",
            "Teleporter" => "#0277BD",
            "Workstation" => "#6D4C41",
            _ => "#607D8B"
        };

        private static string UnityRegistry(List<UnityBlock> blocks)
        {
            StringBuilder sb = new();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#if UNITY_EDITOR");
            sb.AppendLine("using Assets.Scripts.Networking.Blocky;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine();
            sb.AppendLine("namespace Assets.Scripts.Networking.Blocky.Definitions");
            sb.AppendLine("{");

            foreach (IGrouping<string, UnityBlock> group in blocks.GroupBy(static block => block.Category).OrderBy(static group => group.Key, StringComparer.Ordinal))
            {
                string className = Sanitize(group.Key) + "Defs";
                sb.AppendLine($"    public partial class {className}");
                sb.AppendLine("    {");
                sb.AppendLine("        private void RegisterGenerated()");
                sb.AppendLine("        {");

                foreach (UnityBlock block in group)
                {
                    sb.AppendLine("            BlocklyServer.RegisterBlock(new BlockDefinition");
                    sb.AppendLine("            {");
                    sb.AppendLine($"                Id = {Quote(block.BlockId)},");
                    sb.AppendLine($"                Category = {Quote(block.Category)},");
                    sb.AppendLine($"                Color = {Quote(block.Color)},");

                    if (!string.IsNullOrEmpty(block.Tooltip))
                        sb.AppendLine($"                Tooltip = {Quote(block.Tooltip!)},");

                    if (!string.IsNullOrEmpty(block.Explanation))
                        sb.AppendLine($"                Explanation = {Quote(block.Explanation!)},");

                    sb.AppendLine($"                Message = {Quote(block.Message)},");

                    if (block.Output)
                    {
                        sb.AppendLine($"                OutputType = {Quote(block.OutputType ?? "String")},");
                        sb.AppendLine("                Connections = BlockConnectionType.Output,");
                    }
                    else
                    {
                        sb.AppendLine("                Connections = BlockConnectionType.Previous | BlockConnectionType.Next,");
                    }

                    sb.AppendLine("                Args = new List<Dictionary<string, object>>");
                    sb.AppendLine("                {");

                    foreach (UnityArgument argument in block.Arguments)
                        sb.AppendLine($"                    {UnityArgumentCode(argument)},");

                    sb.AppendLine("                }");
                    sb.AppendLine("            });");
                }

                sb.AppendLine("        }");
                sb.AppendLine("    }");
            }

            sb.AppendLine("}");
            sb.AppendLine("#endif");
            return sb.ToString();
        }

        private static string UnityArgumentCode(UnityArgument argument)
        {
            switch (argument.Widget)
            {
                case "Checkbox":
                    string check = argument.Values.Count > 0 && argument.Values[0].Length > 0 ? argument.Values[0] : "false";
                    return $"BlockArg.Checkbox({Quote(argument.Name)}, {check})";

                case "Text":
                    string text = argument.Values.Count > 0 ? argument.Values[0] : string.Empty;
                    return $"BlockArg.TextField({Quote(argument.Name)}, {Quote(text)})";

                case "Number":
                    string value = argument.Values.Count > 0 && argument.Values[0].Length > 0 ? argument.Values[0] : "0";

                    if (argument.Values.Count > 2 && (argument.Values[1].Length > 0 || argument.Values[2].Length > 0))
                    {
                        string min = argument.Values[1].Length > 0 ? argument.Values[1] : "null";
                        string max = argument.Values[2].Length > 0 ? argument.Values[2] : "null";
                        return $"BlockArg.NumberField({Quote(argument.Name)}, {value}, {min}, {max})";
                    }

                    return $"BlockArg.NumberField({Quote(argument.Name)}, {value})";

                case "Dropdown":
                    string optionType = argument.Values.Count > 0 && argument.Values[0].Length > 0 ? argument.Values[0] : "string";
                    return $"BlockArg.Dropdown({Quote(argument.Name)}, EnumOptions<{optionType}>())";

                case "DropdownLiteral":
                    if (argument.Values.Count == 0)
                        return $"BlockArg.TextField({Quote(argument.Name)}, \"\")";

                    return $"BlockArg.Dropdown({Quote(argument.Name)}, {string.Join(", ", argument.Values.Select(static value => $"({Quote(value)}, {Quote(value)})"))})";

                case "Value":
                    if (argument.Values.Count > 0 && argument.Values[0].Length > 0)
                        return $"BlockArg.Value({Quote(argument.Name)}, {Quote(argument.Values[0])})";

                    return $"BlockArg.Value({Quote(argument.Name)})";

                default:
                    return $"BlockArg.Value({Quote(argument.Name)})";
            }
        }

        private static string Quote(string value) => SymbolDisplay.FormatLiteral(value, true);

        private sealed class UnityBlock
        {
            public UnityBlock(string blockId, string category, string color, string? tooltip, string? explanation, string message, bool output, string? outputType, string? targetKey, List<UnityArgument> arguments)
            {
                BlockId = blockId;
                Category = category;
                Color = color;
                Tooltip = tooltip;
                Explanation = explanation;
                Message = message;
                Output = output;
                OutputType = outputType;
                TargetKey = targetKey;
                Arguments = arguments;
            }

            public string BlockId { get; }

            public string Category { get; }

            public string Color { get; }

            public string? Tooltip { get; }

            public string? Explanation { get; }

            public string Message { get; }

            public bool Output { get; }

            public string? OutputType { get; }

            public string? TargetKey { get; }

            public List<UnityArgument> Arguments { get; }
        }

        private sealed class UnityArgument
        {
            public UnityArgument(string name, string widget, List<string> values)
            {
                Name = name;
                Widget = widget;
                Values = values;
            }

            public string Name { get; }

            public string Widget { get; }

            public List<string> Values { get; }

            public static UnityArgument Value(string name) => new(name, "Value", []);

            public static UnityArgument Value(string name, string check) => new(name, "Value", [check]);

            public static UnityArgument Checkbox(string name, string value) => new(name, "Checkbox", [value]);

            public static UnityArgument Text(string name, string value) => new(name, "Text", [value]);

            public static UnityArgument Number(string name, string value) => new(name, "Number", [value]);

            public static UnityArgument Dropdown(string name, string type) => new(name, "Dropdown", [type]);

            public static UnityArgument DropdownLiteral(string name, List<string> options) => new(name, "DropdownLiteral", options);
        }

        private sealed class MemberSpec
        {
            public MemberSpec(ISymbol member, AttributeData attribute)
            {
                Member = member;
                Attribute = attribute;
            }

            public ISymbol Member { get; }

            public AttributeData Attribute { get; }
        }

        private sealed class ParserEntry
        {
            public ParserEntry(string blockId, string className, string? targetKey, List<ParameterSpec> arguments)
            {
                BlockId = blockId;
                ClassName = className;
                TargetKey = targetKey;
                Arguments = arguments;
            }

            public string BlockId { get; }

            public string ClassName { get; }

            public string? TargetKey { get; }

            public List<ParameterSpec> Arguments { get; }
        }

        private sealed class ParameterSpec
        {
            public ParameterSpec(string key, string propertyName, List<string>? aliases = null)
            {
                Key = key;
                PropertyName = propertyName;
                Aliases = aliases ?? [];
            }

            public string Key { get; }

            public string PropertyName { get; }

            public List<string> Aliases { get; }
        }

        private readonly struct Generated
        {
            public Generated(string blockId, string className, string code, ParserEntry entry, UnityBlock? unity)
            {
                BlockId = blockId;
                ClassName = className;
                Code = code;
                Entry = entry;
                Unity = unity;
            }

            public string BlockId { get; }

            public string ClassName { get; }

            public string Code { get; }

            public ParserEntry Entry { get; }

            public UnityBlock? Unity { get; }
        }
    }
}