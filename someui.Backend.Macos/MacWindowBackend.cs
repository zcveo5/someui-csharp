using System.Numerics;
using AppKit;
using CoreGraphics;
using Foundation;
using someui;
using someui.Drawing;

namespace someui.Backend.Macos;

public static class Ext
{
    extension(Vector2 vector2)
    {
        public CGSize ToCgSize() => new (vector2.X, vector2.Y);
        public CGPoint ToCgPoint() => new (vector2.X, vector2.Y);
    }

    extension(float f)
    {
        public int Floor() => (int)MathF.Floor(f);
    }
}

public sealed class MacWindowBackend : WindowBackend
{
    public NSWindow NativeWindow { get; }

    public override string Title
    {
        get => NativeWindow.Title;
        set => NativeWindow.Title = value;
    }
    
    public override Vector2 Position
    {
        get => new((float)NativeWindow.Frame.X, (float)(NativeWindow.Frame.Y + NativeWindow.Frame.Height));
        set => NativeWindow.SetFrameTopLeftPoint(value.ToCgPoint());
    }

    public override Vector2 Size
    {
        get
        {
            var size = NativeWindow.ContentView?.Frame.Size ?? NativeWindow.Frame.Size;
            return new Vector2((float)size.Width, (float)size.Height);
        }
        set => NativeWindow.SetContentSize(value.ToCgSize());
    }

    public override float ScaleFactor => (float)NativeWindow.BackingScaleFactor;

    public override bool IsVisible
    {
        get => NativeWindow.IsVisible;
        set => NativeWindow.IsVisible = value;
    }

    public override bool IsFocused => NativeWindow.IsKeyWindow;
    
    public override bool IsHeaderless
    {
        get;
        set
        {
            field = value;
            NativeWindow.StyleMask = field ? _oldNsWindowStyle | NSWindowStyle.FullSizeContentView : _oldNsWindowStyle;
            NativeWindow.TitlebarAppearsTransparent = field;
            NativeWindow.TitleVisibility = field ? NSWindowTitleVisibility.Hidden : NSWindowTitleVisibility.Visible;
        }
    }

    public override bool IsResizeable
    {
        get => NativeWindow.StyleMask.HasFlag(NSWindowStyle.Resizable);
        set
        {
            if (value)
                NativeWindow.StyleMask |= NSWindowStyle.Resizable;
            else
                NativeWindow.StyleMask &= ~NSWindowStyle.Resizable;
        }
    }

    public override IWindowContext WindowContext { get; }

    private NSWindowStyle _oldNsWindowStyle;

    private MacWindowingApp _app;

    public MacWindowBackend(MacWindowingApp app, WindowOptions options, Action<MacWindowBackend> onClosed)
    {
        _app = app;
        var frame = new CGRect(0, 0, options.Width, options.Height);
        var style = NSWindowStyle.Titled |
                    NSWindowStyle.Closable |
                    NSWindowStyle.Miniaturizable |
                    NSWindowStyle.Resizable;

        NativeWindow = new NSWindow(frame, style, NSBackingStore.Buffered, deferCreation: false)
        {
            Title = options.Title
        };
        
        NativeWindow.DidResize += (e, args) => OnResize?.Invoke(Size);
        NativeWindow.DidMove += (e, args) => OnMove?.Invoke(Position);
        NativeWindow.WillClose += (e, args) => onClosed(this);
        NativeWindow.Center();

        _oldNsWindowStyle = NativeWindow.StyleMask;
        WindowContext = app.GetSharedContext().CreateContext(this);
        OnResize += (vec) =>
        {
            WindowContext.Resize(vec.X.Floor(), vec.Y.Floor(), ScaleFactor);
        };
        OnResize += (vec) => Redraw();
        ;
        IsVisible = true;
        NativeWindow.MakeKeyAndOrderFront(null);
    }

    public override void Close()
    {
        NativeWindow.Close();
    }
    
    private void Redraw() 
    {
        if (OnRedraw == null) return;
        WindowContext.Frame(OnRedraw);
    }

    private bool _dirty;

    public override void Invalidate()
    {
        if (_dirty) return;
        _dirty = true;
        _app.Post(Redraw);
    }

    public override void Dispose()
    {
        NativeWindow.Delegate = null;
        NativeWindow.Close();
        NativeWindow.Dispose();
    }
}