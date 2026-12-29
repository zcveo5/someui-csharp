using System.Numerics;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using someui.Drawing;

namespace someui.Backend.GLFW;

public sealed class GlfwWindowBackend : WindowBackend
{
    public override string Title
    {
        get => SilkWindow.Title;
        set => SilkWindow.Title = value;
    }
    
    public override Vector2 Position
    {
        get => (Vector2)SilkWindow.Position;
        set => SilkWindow.Position = new Vector2D<int>((int)value.X, (int)value.Y);
    }

    public override Vector2 Size
    {
        get => (Vector2)SilkWindow.Size;
        set => SilkWindow.Size = new Vector2D<int>((int)value.X, (int)value.Y);
    }

    public override float ScaleFactor => (float)SilkWindow.FramebufferSize.X / SilkWindow.Size.X;

    public override bool IsVisible
    {
        get => SilkWindow.IsVisible;
        set => SilkWindow.IsVisible = value;
    }

    private bool _isFocused;

    public override bool IsFocused
    {
        get => _isFocused;
        set
        {
            if (value)
                SilkWindow.Focus();
        }
    }
    
    private bool IsBorderless
    {
        get => SilkWindow.WindowBorder is WindowBorder.Hidden;
        set
        {
            if (value)
                SilkWindow.WindowBorder = WindowBorder.Hidden;
            else
            {
                var isResizeable = IsResizeable;
                IsResizeable = isResizeable;
            }
        }
    }

    public override bool NeedMaximizeButtonRect => false;
    public override bool NeedSystemButtonsCreate => true;

    public override Header Header
    {
        get;
        set
        {
            field = value;
            switch (field)
            {
                default:
                case Header.System:
                    IsBorderless = false;
                    break;
                case Header.Recreated:
                case Header.Disabled:
                    IsBorderless = true;
                    break;
            }
        }
    }
    
    public override bool IsResizeable
    {
        get => SilkWindow.WindowBorder is WindowBorder.Resizable;
        set => SilkWindow.WindowBorder = value ? WindowBorder.Resizable : WindowBorder.Fixed;
    }

    public override Thickness SystemButtonsSize => Thickness.Zero;
    public override Thickness SafeInsets => Thickness.Zero;

    public override bool IsAnimationRunning { get; set; }
    
    public readonly IWindow SilkWindow;
    private readonly GlfwWindowingApp _app;
    public override IWindowContext WindowContext { get; }
    
    public GlfwWindowBackend(GlfwWindowingApp app, WindowOptions options)
    {
        _app = app;
        SilkWindow = Silk.NET.Windowing.Window.Create(new Silk.NET.Windowing.WindowOptions
        {
            Title = options.Title,
            Size = new Vector2D<int>(options.Width, options.Height),
            VSync = true,
            UpdatesPerSecond = 120,
            FramesPerSecond = 120
        });
        SilkWindow.Initialize();
        SilkWindow.IsVisible = true;
        SilkWindow.FocusChanged += s => _isFocused = s;
        WindowContext = app.GetSharedContext().CreateContext(this);

        SilkWindow.Resize += v =>
        {
            OnResize?.Invoke(new Vector2(v.X, v.Y));
            WindowContext.Resize((int)Size.X, (int)Size.Y, ScaleFactor);
            Invalidate();
        };
        SilkWindow.Move += v => OnMove?.Invoke(new Vector2(v.X, v.Y));
        
        app.RegisterWindow(this);
        
        WindowContext.Resize((int)Size.X, (int)Size.Y, ScaleFactor);
        
        var input = SilkWindow.CreateInput();

        Vector2 lastMouse = new (0, 0);
        
        foreach (var mouse in input.Mice)
        {
            mouse.MouseMove += (_, vec) =>
            {
                OnMouseMove?.Invoke(vec);
                lastMouse = vec;
            };
            mouse.MouseUp += (_, btn) => OnClick?.Invoke(new ClickEvent(lastMouse, (MouseButton)btn, false)); 
            mouse.MouseDown += (_, btn) => OnClick?.Invoke(new ClickEvent(lastMouse, (MouseButton)btn, true));
            mouse.Scroll += (_, wheel) => OnScroll?.Invoke(new Vector2(wheel.X, wheel.Y));
        }

        var mods = KeyModifiers.None;

        foreach (var keyboard in input.Keyboards)
        {
            keyboard.KeyDown += (_, silkKey, _) =>
            {
                var key = GlfwKeyMap.MapKey(silkKey);
                mods |= ToModifierFlag(key);
                OnKeyboard?.Invoke(new KeyboardEvent(IsPress: true, Key: key, KeyModifiers: mods));
            };

            keyboard.KeyUp += (_, silkKey, _) =>
            {
                var key = GlfwKeyMap.MapKey(silkKey);
                mods &= ~ToModifierFlag(key);
                OnKeyboard?.Invoke(new KeyboardEvent(IsPress: false, Key: key, KeyModifiers: mods));
            };

            keyboard.KeyChar += (_, chr) =>
            {
                OnKeyboard?.Invoke(new KeyboardEvent(
                    IsPress: true,
                    Key: Key.Unknown,
                    KeyModifiers: mods,
                    Char: chr.ToString()));
            };
        }

        return;

        KeyModifiers ToModifierFlag(Key k) => k switch
        {
            Key.LeftShift or Key.RightShift     => KeyModifiers.Shift,
            Key.LeftControl or Key.RightControl => KeyModifiers.Control,
            Key.LeftAlt or Key.RightAlt         => KeyModifiers.Alt,
            Key.LeftSuper or Key.RightSuper     => KeyModifiers.Super,
            _                                   => KeyModifiers.None
        };
    }

    private bool _dirty;

    public override void Invalidate()
    {
        _dirty = true;
        _app.Wake();
    }

    public override void Close()
    {
        SilkWindow.Close();
    }

    public override void Dispose()
    {
        _app.UnregisterWindow(this);
        SilkWindow.Reset();
    }

    private DateTime _lastFrame = DateTime.UtcNow;

    public bool IsDirty => _dirty;

    public void PollEventsOnly(bool allowWait)
    {
        SilkWindow.IsEventDriven = allowWait && !_dirty && !IsAnimationRunning;
        SilkWindow.DoEvents();
    }

    public void RenderIfNeeded()
    {
        if (OnRedraw == null) return;
        if (!_dirty && !IsAnimationRunning) return;

        var now = DateTime.UtcNow;
        var dts = (now - _lastFrame).TotalSeconds;

        // Если кадр запрошен только анимацией (не _dirty), троттлим до ~120 FPS
        if (!_dirty && dts < 1.0 / 120.0) return;

        _dirty = false;

        OnAnimationFrame?.Invoke((float)dts);

        WindowContext.Frame(surface =>
        {
            surface.Canvas.Save();
            surface.Canvas.Scale(ScaleFactor);
            OnRedraw.Invoke(surface);
            surface.Canvas.RestoreToCount(0);
        });

        _lastFrame = DateTime.UtcNow;
    }
}