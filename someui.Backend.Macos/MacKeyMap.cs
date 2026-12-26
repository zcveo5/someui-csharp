using AppKit;

namespace someui.Backend.Macos;

internal static class MacKeyMap
{
    public static KeyModifiers MapModifiers(NSEventModifierMask flags)
    {
        var mods = KeyModifiers.None;
        if (flags.HasFlag(NSEventModifierMask.ShiftKeyMask)) mods |= KeyModifiers.Shift;
        if (flags.HasFlag(NSEventModifierMask.ControlKeyMask)) mods |= KeyModifiers.Control;
        if (flags.HasFlag(NSEventModifierMask.AlternateKeyMask)) mods |= KeyModifiers.Alt;
        if (flags.HasFlag(NSEventModifierMask.CommandKeyMask)) mods |= KeyModifiers.Super;
        return mods;
    }

    public static Key MapKey(ushort keyCode) => keyCode switch
    {
        // Letters (macOS ANSI virtual key codes)
        0x00 => Key.A, 0x0B => Key.B, 0x08 => Key.C, 0x02 => Key.D,
        0x0E => Key.E, 0x03 => Key.F, 0x05 => Key.G, 0x04 => Key.H,
        0x22 => Key.I, 0x26 => Key.J, 0x28 => Key.K, 0x25 => Key.L,
        0x2E => Key.M, 0x2D => Key.N, 0x1F => Key.O, 0x23 => Key.P,
        0x0C => Key.Q, 0x0F => Key.R, 0x01 => Key.S, 0x11 => Key.T,
        0x20 => Key.U, 0x09 => Key.V, 0x0D => Key.W, 0x07 => Key.X,
        0x10 => Key.Y, 0x06 => Key.Z,

        // Digits
        0x1D => Key.D0, 0x12 => Key.D1, 0x13 => Key.D2, 0x14 => Key.D3, 0x15 => Key.D4,
        0x17 => Key.D5, 0x16 => Key.D6, 0x1A => Key.D7, 0x1C => Key.D8, 0x19 => Key.D9,

        // Control & editing
        0x24 => Key.Enter,
        0x4C => Key.Enter, // Numpad Enter
        0x30 => Key.Tab,
        0x31 => Key.Space,
        0x33 => Key.Backspace,
        0x75 => Key.Delete,
        0x35 => Key.Escape,

        // Navigation
        0x7B => Key.Left,
        0x7C => Key.Right,
        0x7D => Key.Down,
        0x7E => Key.Up,
        0x73 => Key.Home,
        0x77 => Key.End,
        0x74 => Key.PageUp,
        0x79 => Key.PageDown,

        // Modifiers (for FlagsChanged)
        0x38 => Key.LeftShift,
        0x3C => Key.RightShift,
        0x3B => Key.LeftControl,
        0x3E => Key.RightControl,
        0x3A => Key.LeftAlt,
        0x3D => Key.RightAlt,
        0x37 => Key.LeftSuper,
        0x36 => Key.RightSuper,
        0x39 => Key.CapsLock,

        // Function keys
        0x7A => Key.F1,  0x78 => Key.F2,  0x63 => Key.F3,  0x76 => Key.F4,
        0x60 => Key.F5,  0x61 => Key.F6,  0x62 => Key.F7,  0x64 => Key.F8,
        0x65 => Key.F9,  0x6D => Key.F10, 0x67 => Key.F11, 0x6F => Key.F12,

        // Punctuation
        0x1B => Key.Minus,
        0x18 => Key.Equal,
        0x21 => Key.LeftBracket,
        0x1E => Key.RightBracket,
        0x29 => Key.Semicolon,
        0x27 => Key.Quote,
        0x32 => Key.Backquote,
        0x2B => Key.Comma,
        0x2F => Key.Period,
        0x2C => Key.Slash,
        0x2A => Key.Backslash,

        _ => Key.Unknown
    };
}