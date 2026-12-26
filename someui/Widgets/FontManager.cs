using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using SkiaSharp;

namespace someui.Widget.Widgets;

public static class FontManager
{
    public static Dictionary<string, SKTypeface> TypefaceCache { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Необязательные директории на диске для поиска {name}.ttf. По умолчанию пусто.
    /// </summary>
    public static List<string> FontLookup { get; } = new();

    private static bool OverrideToDefault = false;
    
    /// <summary>
    /// Сопоставление ключа шрифта (например "Inter-Regular" или "Inter") с LogicalName / ResourceName в сборке.
    /// </summary>
    public static Dictionary<string, string> EmbeddedResources { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Inter"] = "Fonts.Inter.Regular",
        ["Inter-Italic"] = "Fonts.Inter.Italic",
        ["Inter-Medium"] = "Fonts.Inter.Medium",
        ["Inter-Regular"] = "Fonts.Inter.Regular",
        ["Inter-Bold"] = "Fonts.Inter.Bold",
        ["JetBrainsMono"] = "Fonts.JetBrainsMono.Regular",
        ["JetBrainsMono-Regular"] = "Fonts.JetBrainsMono.Regular",
        ["JetBrainsMono-Medium"] = "Fonts.JetBrainsMono.Medium",
        ["JetBrainsMono-Bold"] = "Fonts.JetBrainsMono.Bold",
        ["JetBrainsMono-Italic"] = "Fonts.JetBrainsMono.Italic",
    };

    public static void Find(
        string familyName,
        out SKTypeface? value,
        bool checkCache = true,
        SKFontStyle? style = null)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(familyName))
            return;

        if (checkCache && TypefaceCache.TryGetValue(familyName, out var cached))
        {
            value = cached;
            return;
        }

        // 1. Вшитые ресурсы сборки
        value = TryLoadFromAssembly(familyName);

        // 2. Директории на диске — только если явно добавлены в FontLookup
        if (value == null && FontLookup.Count > 0)
        {
            foreach (var dir in FontLookup)
            {
                if (string.IsNullOrWhiteSpace(dir))
                    continue;

                var pth = Path.Combine(dir, $"{familyName}.ttf");
                if (!File.Exists(pth))
                    continue;

                var loaded = SKTypeface.FromFile(pth);
                if (loaded != null)
                {
                    value = loaded;
                    break;
                }
            }
        }

        // 3. Системные шрифты
        value ??= TryLoadFromSystem(familyName, style ?? SKFontStyle.Normal);

        if (value == null)
            return;

        if (checkCache)
            TypefaceCache[familyName] = value;
    }

    public static SKTypeface GetFromFamilyName(string familyName, SKFontStyle? style = null, bool throwNotFound = false)
    {
        if (OverrideToDefault || familyName == "Default") return SKTypeface.Default;
        
        Find(familyName, out var found, checkCache: true, style: style);

        if (found == null && throwNotFound)
            throw new KeyNotFoundException(familyName);
        
        return found ?? SKTypeface.Default;
    }
    
    /// <summary>
    /// Returns first found typeface that is not SKTypeface.Default. Similar to CSS font-family
    /// If all was not found, returns SKTypeface.Default
    /// </summary>
    /// <param name="fontChain">The font chain</param>
    /// <returns>A Typeface</returns>
    public static SKTypeface GetFromFamilyNameFromChain(IEnumerable<string> fontChain)
    {
        if (OverrideToDefault) return SKTypeface.Default;

        foreach (var familyName in fontChain)
        {
            try
            {
                var tf = GetFromFamilyName(familyName, throwNotFound: true);
                return tf;
            }
            catch (KeyNotFoundException)
            { }
        }

        return SKTypeface.Default;
    }

    private static SKTypeface? TryLoadFromAssembly(string key)
    {
        if (!EmbeddedResources.TryGetValue(key, out var resourceName) || string.IsNullOrWhiteSpace(resourceName))
            return null;

        var assembly = typeof(FontManager).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            return null;

        using var ms = new MemoryStream((int)stream.Length);
        stream.CopyTo(ms);
        ms.Position = 0;

        return SKTypeface.FromStream(ms);
    }

    private static SKTypeface? TryLoadFromSystem(string familyName, SKFontStyle style)
    {
        var fontMgr = SKFontManager.Default;
        var matched = fontMgr.MatchFamily(familyName, style);
        if (matched != null)
            return matched;

        // Если передали "Inter-Bold", а в системе шрифт зарегистрирован как семейство "Inter"
        int dashIdx = familyName.IndexOf('-');
        if (dashIdx > 0)
        {
            var baseFamily = familyName[..dashIdx];
            var suffix = familyName[(dashIdx + 1)..];
            var inferredStyle = InferStyleFromSuffix(suffix, style);
            return fontMgr.MatchFamily(baseFamily, inferredStyle);
        }

        return null;
    }

    private static SKFontStyle InferStyleFromSuffix(string suffix, SKFontStyle fallback)
    {
        var weight = suffix.Contains("Bold", StringComparison.OrdinalIgnoreCase)
            ? 700
            : suffix.Contains("Medium", StringComparison.OrdinalIgnoreCase)
                ? 500
                : fallback.Weight;

        var slant = suffix.Contains("Italic", StringComparison.OrdinalIgnoreCase)
            ? SKFontStyleSlant.Italic
            : fallback.Slant;

        return new SKFontStyle(weight, fallback.Width, slant);
    }
}