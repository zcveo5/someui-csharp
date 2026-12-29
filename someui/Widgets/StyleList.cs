using SkiaSharp;

namespace someui.Widgets;

public struct WidgetStyle
{
    public string[]? FontChain = null;
    public float? FontSize = null;
    public SKColor? Foreground = null;
    public SKColor? Background = null;
    public float? CorderRadius = null;
    public SKColor? Accent = null;
    
    public WidgetStyle() { }
}

public struct ResolvedStyle
{
    public string[] FontChain;
    public float FontSize;
    public SKColor Foreground;
    public SKColor Background;
    public float CornerRadius;
    public SKColor Accent;
}

public static class Theme
{
    public static ResolvedStyle Default = new()
    {
        FontChain = ["Inter", "Segoe UI", "Default"],
        FontSize = 14f,
        Foreground = SKColors.White,
        Background = SKColors.Gray,
        CornerRadius = 1f,
        Accent = SKColors.CornflowerBlue
    };
}