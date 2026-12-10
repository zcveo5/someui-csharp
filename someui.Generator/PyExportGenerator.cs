#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace someui.Generator;

[Generator]
public class PyExportGenerator : IIncrementalGenerator
{
    private const string AttributeSource = """
        #nullable enable
        using System;

        namespace someui.Interop
        {
            [AttributeUsage(AttributeTargets.Method)]
            public sealed class PyExportAttribute : Attribute
            {
                public string? EntryPoint { get; }
                public PyExportAttribute(string? entryPoint = null) => EntryPoint = entryPoint;
            }

            [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Method)]
            public sealed class PyStrAttribute : Attribute
            {
            }
        }
        """;

    private sealed class ParamSpec
    {
        public string Name = "";
        public string NativeType = "";
        public string MetaType = "";
    }

    private sealed class MethodExportSpec
    {
        public string EntryPoint = "";
        public string ExportMethodName = "";
        public bool IsStatic;
        public string ContainingTypeFullName = "";
        public string OwnerName = "";
        public string MethodName = "";
        public List<ParamSpec> Parameters = new();
        public string ReturnNativeType = "void";
        public string ReturnMetaType = "None";
        public bool IsVoid;
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(ctx =>
            ctx.AddSource("PyExportAttribute.g.cs", SourceText.From(AttributeSource, Encoding.UTF8)));

        var methods = context.SyntaxProvider.ForAttributeWithMetadataName(
            "someui.Interop.PyExportAttribute",
            predicate: static (node, _) => node is MethodDeclarationSyntax,
            transform: static (ctx, _) => ctx.TargetSymbol as IMethodSymbol
        ).Where(static m => m is not null).Collect();

        context.RegisterSourceOutput(methods, static (spc, items) =>
        {
            if (items.IsDefaultOrEmpty) return;
            var specs = BuildSpecs(items!);
            if (specs.Count == 0) return;
            var source = GenerateCode(specs);
            spc.AddSource("PyExports.g.cs", SourceText.From(source, Encoding.UTF8));
        });
    }

    private static bool HasPyStr(ISymbol sym) =>
        sym.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "someui.Interop.PyStrAttribute");

    private static bool LooksLikeStringName(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains("title")
            || lower.Contains("text")
            || lower.Contains("str")
            || lower.Contains("name")
            || lower.Contains("label");
    }

    private static List<MethodExportSpec> BuildSpecs(ImmutableArray<IMethodSymbol?> methods)
    {
        var specs = new List<MethodExportSpec>();
        var seenEntries = new HashSet<string>(StringComparer.Ordinal);
        var seenExportNames = new HashSet<string>(StringComparer.Ordinal);

        string MakeUnique(string baseName, HashSet<string> set)
        {
            if (set.Add(baseName)) return baseName;
            int i = 2;
            while (!set.Add($"{baseName}_{i}")) i++;
            return $"{baseName}_{i}";
        }

        foreach (var m in methods)
        {
            if (m is null || m.IsGenericMethod || m.ContainingType.IsGenericType) continue;

            var attr = m.GetAttributes()
                .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "someui.Interop.PyExportAttribute");
            if (attr is null) continue;

            var customEntry = attr.ConstructorArguments.FirstOrDefault().Value as string;
            var defaultEntry = $"{m.ContainingType.Name}_{m.Name}";
            var entryPoint = MakeUnique(
                !string.IsNullOrWhiteSpace(customEntry) ? customEntry! : defaultEntry,
                seenEntries);

            bool forceStrOut = HasPyStr(m) || LooksLikeStringName(m.Name);
            if (!TryMapReturn(m.ReturnType, forceStrOut, out var retNative, out var retMeta, out var isVoid))
                continue;

            var paramList = new List<ParamSpec>();
            bool ok = true;
            foreach (var p in m.Parameters)
            {
                bool forceStrIn = HasPyStr(p) || LooksLikeStringName(p.Name);
                if (!TryMapParam(p.Type, forceStrIn, out var pNative, out var pMeta))
                {
                    ok = false;
                    break;
                }
                paramList.Add(new ParamSpec
                {
                    Name = p.Name,
                    NativeType = pNative,
                    MetaType = pMeta
                });
            }
            if (!ok) continue;

            var cleanName = new string(entryPoint.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            var exportMethodName = MakeUnique($"Export_{cleanName}", seenExportNames);

            specs.Add(new MethodExportSpec
            {
                EntryPoint = entryPoint,
                ExportMethodName = exportMethodName,
                IsStatic = m.IsStatic,
                ContainingTypeFullName = m.ContainingType.ToDisplayString(),
                OwnerName = m.ContainingType.Name,
                MethodName = m.Name,
                Parameters = paramList,
                ReturnNativeType = retNative,
                ReturnMetaType = retMeta,
                IsVoid = isVoid
            });
        }

        return specs;
    }

    private static bool TryMapParam(ITypeSymbol type, bool isStrIn, out string nativeType, out string metaType)
    {
        nativeType = "";
        metaType = "";
        if (type is ITypeParameterSymbol) return false;

        var full = type.ToDisplayString();
        switch (full)
        {
            case "bool":
                nativeType = "byte";
                metaType = "bool";
                return true;
            case "int":
            case "System.Int32":
                nativeType = "int";
                metaType = "int";
                return true;
            case "long":
            case "System.Int64":
                nativeType = "long";
                metaType = "long";
                return true;
            case "float":
            case "System.Single":
                nativeType = "float";
                metaType = "float";
                return true;
            case "double":
            case "System.Double":
                nativeType = "double";
                metaType = "double";
                return true;
            case "byte":
            case "System.Byte":
                nativeType = "byte";
                metaType = "uint8";
                return true;
            case "System.IntPtr":
            case "nint":
                nativeType = "IntPtr";
                metaType = isStrIn ? "str_in" : "IntPtr";
                return true;
            case "System.UIntPtr":
            case "nuint":
                nativeType = "nuint";
                metaType = "nuint";
                return true;
            case "byte*":
                nativeType = "byte*";
                metaType = isStrIn ? "str_in" : "byte_ptr";
                return true;
        }

        if (type.TypeKind == TypeKind.Struct && type.IsUnmanagedType)
        {
            nativeType = full;
            metaType = type.Name;
            return true;
        }

        return false;
    }

    private static bool TryMapReturn(ITypeSymbol retType, bool isStrOut, out string nativeType, out string metaType, out bool isVoid)
    {
        nativeType = "void";
        metaType = "None";
        isVoid = false;
        if (retType is ITypeParameterSymbol) return false;

        if (retType.SpecialType == SpecialType.System_Void)
        {
            isVoid = true;
            nativeType = "void";
            metaType = "None";
            return true;
        }

        var full = retType.ToDisplayString();
        switch (full)
        {
            case "bool":
                nativeType = "byte";
                metaType = "bool";
                return true;
            case "int":
            case "System.Int32":
                nativeType = "int";
                metaType = "int";
                return true;
            case "long":
            case "System.Int64":
                nativeType = "long";
                metaType = "long";
                return true;
            case "float":
            case "System.Single":
                nativeType = "float";
                metaType = "float";
                return true;
            case "double":
            case "System.Double":
                nativeType = "double";
                metaType = "double";
                return true;
            case "byte":
            case "System.Byte":
                nativeType = "byte";
                metaType = "uint8";
                return true;
            case "System.IntPtr":
            case "nint":
                nativeType = "IntPtr";
                metaType = isStrOut ? "str_out" : "IntPtr";
                return true;
            case "System.UIntPtr":
            case "nuint":
                nativeType = "nuint";
                metaType = "nuint";
                return true;
            case "byte*":
                nativeType = "byte*";
                metaType = isStrOut ? "str_out" : "byte_ptr";
                return true;
        }

        if (retType.TypeKind == TypeKind.Struct && retType.IsUnmanagedType)
        {
            nativeType = full;
            metaType = retType.Name;
            return true;
        }

        return false;
    }

    private static string EscapeJson(string s) =>
        s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string GenerateCode(List<MethodExportSpec> specs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Runtime.CompilerServices;");
        sb.AppendLine("using System.Runtime.InteropServices;");
        sb.AppendLine();
        sb.AppendLine("namespace someui.Interop.Generated");
        sb.AppendLine("{");
        sb.AppendLine("    public static unsafe class NativeExports");
        sb.AppendLine("    {");

        var manifestEntries = new List<string>();

        foreach (var spec in specs)
        {
            var sigParams = new List<string>();
            var callArgs = new List<string>();
            var metaParams = new List<string>();

            if (!spec.IsStatic)
            {
                sigParams.Add("IntPtr self");
                metaParams.Add("{\"name\":\"self\",\"type\":\"IntPtr\"}");
            }

            for (int i = 0; i < spec.Parameters.Count; i++)
            {
                var p = spec.Parameters[i];
                var argName = $"arg{i}";
                sigParams.Add($"{p.NativeType} {argName}");
                callArgs.Add(p.MetaType == "bool" ? $"{argName} != 0" : argName);
                metaParams.Add($"{{\"name\":\"{EscapeJson(p.Name)}\",\"type\":\"{EscapeJson(p.MetaType)}\"}}");
            }

            sb.AppendLine($"        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)], EntryPoint = \"{EscapeJson(spec.EntryPoint)}\")]");
            sb.AppendLine($"        public static {spec.ReturnNativeType} {spec.ExportMethodName}({string.Join(", ", sigParams)})");
            sb.AppendLine("        {");

            string targetCall;
            if (spec.IsStatic)
            {
                targetCall = $"{spec.ContainingTypeFullName}.{spec.MethodName}({string.Join(", ", callArgs)})";
            }
            else
            {
                sb.AppendLine($"            var instance = ({spec.ContainingTypeFullName})GCHandle.FromIntPtr(self).Target!;");
                targetCall = $"instance.{spec.MethodName}({string.Join(", ", callArgs)})";
            }

            if (spec.IsVoid)
                sb.AppendLine($"            {targetCall};");
            else if (spec.ReturnMetaType == "bool")
                sb.AppendLine($"            return (byte)({targetCall} ? 1 : 0);");
            else
                sb.AppendLine($"            return {targetCall};");

            sb.AppendLine("        }");
            sb.AppendLine();

            manifestEntries.Add(
                $"    {{\"entry\":\"{EscapeJson(spec.EntryPoint)}\",\"owner\":\"{EscapeJson(spec.OwnerName)}\",\"method\":\"{EscapeJson(spec.MethodName)}\",\"static\":{(spec.IsStatic ? "true" : "false")},\"params\":[{string.Join(",", metaParams)}],\"ret\":\"{EscapeJson(spec.ReturnMetaType)}\"}}");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");
        sb.AppendLine("/* PY_MANIFEST_START");
        sb.AppendLine("[");
        sb.AppendLine(string.Join(",\n", manifestEntries));
        sb.AppendLine("]");
        sb.AppendLine("PY_MANIFEST_END */");

        return sb.ToString();
    }
}