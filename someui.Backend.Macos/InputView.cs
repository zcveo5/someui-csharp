using System.Numerics;
using AppKit;
using CoreGraphics;
using Foundation;

namespace someui.Backend.Macos;

internal sealed class InputView(CGRect frame) : NSView(frame)
{
    public override bool IsFlipped => true;

    public event Action<Vector2>? OnMouseMove;
    public event Action<ClickEvent>? OnClick;
    public event Action<Vector2>? OnScroll;
    public event Action<KeyboardEvent>? OnKeyboard;

    private NSTrackingArea? _trackingArea;

    public override bool AcceptsFirstResponder() => true;

    public override void UpdateTrackingAreas()
    {
        if (_trackingArea != null)
            RemoveTrackingArea(_trackingArea);

        _trackingArea = new NSTrackingArea(
            Bounds,
            NSTrackingAreaOptions.MouseMoved |
            NSTrackingAreaOptions.ActiveInKeyWindow |
            NSTrackingAreaOptions.InVisibleRect,
            this,
            null);

        AddTrackingArea(_trackingArea);
        base.UpdateTrackingAreas();
    }

    private Vector2 GetLocalPos(NSEvent theEvent)
    {
        // Because IsFlipped is true, this is already in top-left logical points
        var p = ConvertPointFromView(theEvent.LocationInWindow, null);
        return new Vector2((float)p.X, (float)p.Y);
    }

    // --- Mouse ---
    public override void MouseMoved(NSEvent theEvent)
        => OnMouseMove?.Invoke(GetLocalPos(theEvent));

    public override void MouseDragged(NSEvent theEvent)
        => OnMouseMove?.Invoke(GetLocalPos(theEvent));

    public override void RightMouseDragged(NSEvent theEvent)
        => OnMouseMove?.Invoke(GetLocalPos(theEvent));

    public override void MouseDown(NSEvent theEvent)
        => OnClick?.Invoke(new ClickEvent(GetLocalPos(theEvent), MouseButton.Left, true));

    public override void MouseUp(NSEvent theEvent)
        => OnClick?.Invoke(new ClickEvent(GetLocalPos(theEvent), MouseButton.Left, false));

    public override void RightMouseDown(NSEvent theEvent)
        => OnClick?.Invoke(new ClickEvent(GetLocalPos(theEvent), MouseButton.Right, true));

    public override void RightMouseUp(NSEvent theEvent)
        => OnClick?.Invoke(new ClickEvent(GetLocalPos(theEvent), MouseButton.Right, false));

    //public override void OtherMouseDown(NSEvent theEvent)
    //    => OnMouseDown?.Invoke(GetLocalPos(theEvent), (int)theEvent.ButtonNumber);
    //
    //public oOnClick?.Invoke(new ClickEvent(GetLocalPos(theEvent), 0, true));verride void OtherMouseUp(NSEvent theEvent)
    //    => OnMouseUp?.Invoke(GetLocalPos(theEvent), (int)theEvent.ButtonNumber);

    // --- Scroll / Trackpad ---
    public override void ScrollWheel(NSEvent theEvent)
    {
        // HasPreciseScrollingDeltas is true on trackpads / Magic Mouse
        var dx = (float)(theEvent.HasPreciseScrollingDeltas
            ? theEvent.ScrollingDeltaX
            : theEvent.DeltaX * 10);
        var dy = (float)(theEvent.HasPreciseScrollingDeltas
            ? theEvent.ScrollingDeltaY
            : theEvent.DeltaY * 10);

        OnScroll?.Invoke(new Vector2(dx, dy));
    }

    // --- Keyboard ---
    public override void KeyDown(NSEvent theEvent)
    {
        // CharactersIgnoringModifiers gives the base key; Characters gives typed text
        OnKeyboard?.Invoke(new KeyboardEvent(true, 
            theEvent.Characters,
            MacKeyMap.MapKey(theEvent.KeyCode),
            MacKeyMap.MapModifiers(theEvent.ModifierFlags)));
    }

    public override void KeyUp(NSEvent theEvent)
    {
        OnKeyboard?.Invoke(new KeyboardEvent(true, 
            theEvent.Characters,
            MacKeyMap.MapKey(theEvent.KeyCode),
            MacKeyMap.MapModifiers(theEvent.ModifierFlags)));
    }

    // Shift, Ctrl, Alt/Option, Command do NOT fire KeyDown/KeyUp on macOS
    public override void FlagsChanged(NSEvent theEvent)
    {
        var key = MacKeyMap.MapKey(theEvent.KeyCode);
        var mods = MacKeyMap.MapModifiers(theEvent.ModifierFlags);

        var isPress = theEvent.KeyCode switch
        {
            0x38 or 0x3C => mods.HasFlag(KeyModifiers.Shift),   // Left / Right Shift
            0x3B or 0x3E => mods.HasFlag(KeyModifiers.Control), // Left / Right Ctrl
            0x3A or 0x3D => mods.HasFlag(KeyModifiers.Alt),     // Left / Right Option
            0x37 or 0x36 => mods.HasFlag(KeyModifiers.Super),   // Left / Right Command
            0x39         => theEvent.ModifierFlags.HasFlag(NSEventModifierMask.AlphaShiftKeyMask), // CapsLock
            _            => false
        };

        OnKeyboard?.Invoke(new KeyboardEvent(
            IsPress: isPress,
            Key: key,
            KeyModifiers: mods,
            Char: null));
    }
}