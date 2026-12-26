using System.Numerics;
using System.Runtime.InteropServices;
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

    public override bool IsFocused
    {
        get => NativeWindow.IsKeyWindow;
        set
        {
            if (value)
                NativeWindow.MakeKeyAndOrderFront(null);
        }
    }
    
    private bool IsHeaderless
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
    
    private bool IsBorderless
    {
        get => NativeWindow.StyleMask.HasFlag(NSWindowStyle.Borderless);
        set
        {
            if (value)
                NativeWindow.StyleMask |= NSWindowStyle.Borderless;
            else
                NativeWindow.StyleMask &= ~NSWindowStyle.Borderless;
        }
    }

    public override Header Header { 
        get;
        set
        {
            field = value;
            switch (field)
            {
                default:
                case Header.System:
                    IsBorderless = false;
                    IsHeaderless = false;
                    break;
                case Header.Recreated:
                    IsBorderless = false;
                    IsHeaderless = true;
                    break;
                case Header.Disabled:
                    IsBorderless = true;
                    IsHeaderless = true;
                    break;
            }
        }
    }

    public override bool NeedMaximizeButtonRect => false;
    public override bool NeedSystemButtonsCreate => false;

    public override Thickness SystemButtonsSize
    {
        get
        {
            var zoomButton = NativeWindow.StandardWindowButton(NSWindowButton.ZoomButton);

            return new Thickness(right: (float)(zoomButton.Frame.Left + zoomButton.Frame.Width),
                                bottom: (float)(zoomButton.Frame.Top + zoomButton.Frame.Height));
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

    public override Thickness SafeInsets => Thickness.Zero;

    public override IWindowContext WindowContext { get; }

    private NSWindowStyle _oldNsWindowStyle;

    private MacWindowingApp _app;
    private MacDisplayLink _displayLink;

    public override bool IsAnimationRunning
    {
        get => OnAnimationFrame != null;
        set
        {
            if (value && OnAnimationFrame != null)
                _displayLink.Start();
            else
                _displayLink.Stop();
        }
    }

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
        
        var contentView = new InputView(frame);
        NativeWindow.ContentView = contentView;
        NativeWindow.AcceptsMouseMovedEvents = true;
        NativeWindow.MakeFirstResponder(contentView);

        contentView.OnClick += (e) => OnClick?.Invoke(e);
        contentView.OnKeyboard += (e) => OnKeyboard?.Invoke(e);
        contentView.OnMouseMove += (vec) => OnMouseMove?.Invoke(vec);
        contentView.OnScroll += (vec) => OnScroll?.Invoke(vec);
        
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
        
        IsVisible = true;
        NativeWindow.MakeKeyAndOrderFront(null);
        _displayLink = new MacDisplayLink(NativeWindow, OnAnimationFrame);
        
        WindowContext.Resize(Size.X.Floor(), Size.Y.Floor(), ScaleFactor);
    }

    public override void Close()
    {
        NativeWindow.Close();
    }
    
    private void Redraw()
    {
        _dirty = false;
        if (OnRedraw == null) return;
        WindowContext.Frame(OnRedraw.Invoke);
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