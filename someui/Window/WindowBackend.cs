using System;
using System.Drawing;
using System.Numerics;
using SkiaSharp;
using someui.Drawing;

namespace someui;

public enum MouseButton : int
{
    Left = 0,
    Right = 1
}

[Flags]
public enum KeyModifiers
{
    None    = 0,
    Shift   = 1 << 0,
    Control = 1 << 1,
    Alt     = 1 << 2,   // Option on macOS
    Super   = 1 << 3    // Command on macOS, Win key on Windows
}

public enum Key
{
    Unknown = 0,

    // Letters
    A, B, C, D, E, F, G, H, I, J, K, L, M,
    N, O, P, Q, R, S, T, U, V, W, X, Y, Z,

    // Digits
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,

    // Control & editing
    Enter,
    Tab,
    Space,
    Backspace,
    Delete,
    Escape,

    // Navigation
    Left, Right, Up, Down,
    Home, End, PageUp, PageDown,

    // Modifiers (for FlagsChanged / raw press tracking)
    LeftShift, RightShift,
    LeftControl, RightControl,
    LeftAlt, RightAlt,
    LeftSuper, RightSuper,
    CapsLock,

    // Function keys
    F1, F2, F3, F4, F5, F6,
    F7, F8, F9, F10, F11, F12,

    // Common punctuation
    Minus, Equal, LeftBracket, RightBracket,
    Semicolon, Quote, Backquote, Comma, Period, Slash, Backslash
}

public enum Header
{
    System = 0,
    Recreated = 1,
    Disabled = 2
}

public record KeyboardEvent(bool IsPress, string? Char = null, Key Key = Key.Unknown, KeyModifiers KeyModifiers = KeyModifiers.None, string? SpecialName = null);
public record ClickEvent(Vector2 Position, MouseButton Button, bool IsPress);

public abstract class WindowBackend : IDisposable
{
    // --- Events (Platform -> Window) ---
    public Action<Vector2>? OnResize;
    public Action<Vector2>? OnMove;
    public Action<Vector2>? OnMouseMove;
    public Action<Vector2>? OnScroll;
    public Action<KeyboardEvent>? OnKeyboard;
    public Action<ClickEvent>? OnClick;
    public Action<Vector2, float>? OnZoom;

    public Action<SKSurface>? OnRedraw;
    public Action? OnClose;
    public Action<bool>? OnFocusChanged;
    public Action<float>? OnAnimationFrame;

    public Action<Thickness>? OnSafeInsetsChange;
    
    public abstract bool NeedSystemButtonsCreate { get; }
    public abstract bool NeedMaximizeButtonRect { get; }
    public abstract Thickness SystemButtonsSize { get; }

    // --- State (Window <-> Platform) ---
    public abstract string Title { get; set; }
    public abstract Vector2 Position { get; set; }
    public abstract Vector2 Size { get; set; }
    public abstract float ScaleFactor { get; }
    public abstract bool IsVisible { get; set; }
    public abstract bool IsResizeable { get; set; }
    public abstract Header Header { get; set; }
    public abstract bool IsAnimationRunning { get; set; }
    public abstract bool IsFocused { get; set; }
    public abstract IWindowContext WindowContext { get; }
    public abstract Thickness SafeInsets { get; }

    // --- Actions (Window -> Platform) ---
    public virtual void SetMaximizeButtonRect(RectangleF rectangleF) {}
    
    public abstract void Invalidate();
    public abstract void Close();
    public abstract void Dispose();
}