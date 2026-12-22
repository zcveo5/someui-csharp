using System;
using System.Numerics;
using SkiaSharp;
using someui.Drawing;
using someui.DrawSurface;

namespace someui;

public enum MouseButton : int
{
    Left = 0
}

public record KeyboardEvent(bool IsPress, char? Char, string? SpecialName);
public record ClickEvent(Vector2 Position, int Button, bool IsPress);

public abstract class WindowBackend : IDisposable
{
    // --- Events (Platform -> Window) ---
    public Action<Vector2>? OnResize;
    public Action<Vector2>? OnMove;
    public Action<Vector2>? OnMouseMove;
    public Action<Vector2>? OnScroll;
    public Action<KeyboardEvent>? OnKeyboard;
    public Action<ClickEvent>? OnClick;
    public Action<SKSurface>? OnRedraw;
    public Action? OnClose;
    public Action<bool>? OnFocusChanged;

    // --- State (Window <-> Platform) ---
    public abstract string Title { get; set; }
    public abstract Vector2 Position { get; set; }
    public abstract Vector2 Size { get; set; }
    public abstract float ScaleFactor { get; }
    public abstract bool IsVisible { get; set; }
    public abstract bool IsHeaderless { get; set; }
    public abstract bool IsResizeable { get; set; }
    public abstract bool IsFocused { get; }
    public abstract IWindowContext WindowContext { get; }

    // --- Actions (Window -> Platform) ---
    public abstract void Invalidate();
    public abstract void Close();
    public abstract void Dispose();
}