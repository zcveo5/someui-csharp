using System.Numerics;
using SkiaSharp;
using someui.Widget;
using someui.Widget.Widgets;
using someui.Widgets;

namespace someui;

internal enum RenderCommandKind : byte
{
    Begin, // Save, Translate, Scale, DrawPresent, Clip, DrawContent
    End,   // DrawPost (оверлей/риппл поверх детей), Restore
}

internal readonly record struct RenderCommand(BaseWidget Widget, RenderCommandKind Kind);

public class Window : IDisposable
{
    public readonly IWindowingApp App;
    
    public event Action<Vector2>? OnResize;
    public event Action<Vector2>? OnMove;
    public event Action<Vector2>? OnMouseMove;
    public event Action<Vector2>? OnScroll;
    public event Action<KeyboardEvent>? OnKeyboard;
    public event Action<ClickEvent>? OnClick;
    public event Action<bool>? OnFocusChanged;
    public event Action? OnDispose;
    /// <summary>
    /// Zoom (Two fingers zoom) only on mobile backends
    /// </summary>
    public event Action<Vector2, float>? OnZoom;

    private Action<float>? RealAnimationFrame
    {
        get;
        set
        {
            field = value;
            Backend.IsAnimationRunning = field != null;
        }
    }
    public event Action<float>? AnimationFrame
    {
        add => RealAnimationFrame += value;
        remove => RealAnimationFrame -= value;
    }

    private List<BaseWidget> _flatWidgets = [];
    private bool _flatDirty = false;
    private bool _sceneDirty = false;

    public bool Debug;
    
    private readonly SceneWidget _root;
    public SceneWidget Body;
    public readonly SceneWidget HeaderWidget;

    public Vector2 Mouse { get; private set; } = Vector2.Zero;

    public WindowBackend Backend { get; }

    public SKColor Background
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    } = SKColors.CornflowerBlue;

    public Window(IWindowingApp app, WindowOptions options)
    {
        Console.WriteLine($"Creating a window using {app}");
        
        App = app;
        Backend = App.Create(options);

        Backend.OnResize += (vec) => OnResize?.Invoke(vec);
        Backend.OnMove += (vec) => OnMove?.Invoke(vec);
        Backend.OnMouseMove += (vec) =>
        {
            OnMouseMove?.Invoke(vec);
        };
        Backend.OnScroll += (vec) => OnScroll?.Invoke(vec);
        Backend.OnKeyboard += (e) => OnKeyboard?.Invoke(e);
        Backend.OnClick += (e) => OnClick?.Invoke(e);
        Backend.OnFocusChanged += (state) => OnFocusChanged?.Invoke(state);
        Backend.OnAnimationFrame += (dt) => RealAnimationFrame?.Invoke(dt);
        Backend.OnZoom += (vec, scale) => OnZoom?.Invoke(vec, scale);
        
        Backend.OnRedraw += Draw;

        OnZoom += DispatchZoom;

        OnMouseMove += vec => Mouse = vec;
        OnMouseMove += DispatchHover;
        OnClick += DispatchClick;
        OnScroll += DispatchScroll;
        
        _root = new SceneWidget(this)
        {
            Propagate = false,
            Gap = 0,
            CurSizeHint = () => Size,
            ContentInset = Backend.SafeInsets
        };
        
        Backend.OnSafeInsetsChange += r => _root.ContentInset = r;

        HeaderWidget = new SceneWidget(_root)
        {
            Enabled = HeaderMode is Header.Recreated
        };
        HeaderWidget.Place(PlacementConfig.MakeSize(
            PlacementValue.Relative(1f),
            PlacementValue.Auto()
        ));
        HeaderWidget.Name = "WindowHeader";
        Body = new SceneWidget(_root) {Name = "WindowBody"};
        Body.Place(PlacementConfig.Fill(1f, 1f));
        
        var headerWidget = new HeaderWidget(this);
        headerWidget.Place(PlacementConfig.FullParent);
        
        OnResize += (vec) =>
        {
            _root.InvalidateScene();
            InvalidateScene();
        };
    }

    public void AddBehaviour(WindowBehavior behavior)
    {
        behavior.OnAttach(this);
    }
    
    public Vector2 Position
    {
        get => Backend.Position;
        set => Backend.Position = value;
    }

    public Vector2 Size
    {
        get => Backend.Size;
        set => Backend.Size = value;
    }
    
    public bool IsVisible
    {
        get => Backend.IsVisible;
        set => Backend.IsVisible = value;
    }
    
    public bool IsFocused
    {
        get => Backend.IsFocused;
        set => Backend.IsFocused = value;
    }
    
    public string Title
    {
        get => Backend.Title;
        set => Backend.Title = value;
    }
    
    public Header HeaderMode
    {
        get => Backend.Header;
        set
        {
            Backend.Header = value;
            HeaderWidget.Enabled = value == Header.Recreated;
        }
    }

    public bool NeedAnimateScroll = false;

    public void InvalidateFlat()
    {
        if (_flatDirty) return;
        _flatDirty = true;
        PostInvalidated();
    }

    public void Invalidate()
    {
        Backend.Invalidate();
    }

    private bool _postedInvalidated;

    private void PostInvalidated()
    {
        if (_postedInvalidated) return;
        _postedInvalidated = true;
        App.Post(() =>
        {
            _postedInvalidated = false;

            if (_sceneDirty)
            {
                _sceneDirty = false;
                _root.RebuildScene();
            }
            if (_flatDirty)
            {
                _flatDirty = false;
                RebuildFlat();
            }
            Invalidate();
        });
    }

    public void InvalidateScene()
    {
        if (_sceneDirty) return;
        _sceneDirty = true;
        PostInvalidated();
    }

    private DateTime _lastRedraw = DateTime.UtcNow;
    private List<double> _fpsAverage = [];
    private SKFont _font = new (SKTypeface.Default);
    private SKPaint _paint = new SKPaint { Color = SKColors.White };

    private void Draw(SKSurface surface)
    {
        var now = DateTime.Now;
        var canvas = surface.Canvas;
        canvas.Clear(Background);
        
        foreach (var cmd in _renderCommands)
        {
            if (!cmd.Widget.Alive) continue;
            if (cmd.Kind == RenderCommandKind.Begin)
                cmd.Widget.BeginDraw(canvas, surface);
            else
                cmd.Widget.EndDraw(canvas, surface);
        }
        
        if (Debug)
        {
            var dt = (now - _lastRedraw).TotalSeconds;
        
            _fpsAverage.Add(1 / dt);

            if (_fpsAverage.Count > 15)
                _fpsAverage.RemoveAt(0);
            
            canvas.DrawText($"Delta: {dt:F4} | Fps {(_fpsAverage.Sum() / 15):F2}", 10 + Backend.SafeInsets.Left,
                10 + Backend.SafeInsets.Top, _font, _paint);
        }
        _lastRedraw = now;
    }

    private void RebuildFlat()
    {
        _flatWidgets.Clear();
        _flatWidgets.Add(_root);
        _renderCommands.Clear();
        CollectRenderCommands(_root);
    }
    
    private readonly List<RenderCommand> _renderCommands = [];
    
    private void CollectRenderCommands(BaseWidget wdg)
    {
        if (!wdg.Alive || !wdg.Enabled) return;

        _renderCommands.Add(new RenderCommand(wdg, RenderCommandKind.Begin));

        var children = wdg.Children;
        if (children.Count > 1)
        {
            children.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));
        }

        for (var i = 0; i < children.Count; i++)
        {
            CollectRenderCommands(children[i]);
        }

        _renderCommands.Add(new RenderCommand(wdg, RenderCommandKind.End));
    }

    public void Dispose()
    {
        OnDispose?.Invoke();
        Backend.Dispose();
        _root.Dispose();
    }

    public void Close() => Backend.Close();

    #region Dispatchers

    private BaseWidget? _hoveredWidget;
    private BaseWidget? _pressedWidget;
    
    private BaseWidget? FindHit(Vector2 pos, Func<BaseWidget, bool> predicate)
    {
        for (var i = _renderCommands.Count - 1; i >= 0; i--)
        {
            var cmd = _renderCommands[i];
            if (cmd.Kind != RenderCommandKind.Begin) continue;

            var wdg = cmd.Widget;
            if (!wdg.Alive || !wdg.Enabled || !predicate(wdg))
                continue;

            if (wdg.Hittest(pos))
                return wdg;
        }

        return null;
    }
    
    private void DispatchZoom(Vector2 center, float scaleDelta)
    {
        var hit = FindHit(center, w => w.NeedZoomEvent);
        hit?.OnZoom?.Invoke(center, scaleDelta);
    }
    
    private void DispatchHover(Vector2 cursor)
    {
        BaseWidget? hit = null;
    
        for (var i = _renderCommands.Count - 1; i >= 0; i--)
        {
            var cmd = _renderCommands[i];
            if (cmd.Kind != RenderCommandKind.Begin) continue;
    
            var wdg = cmd.Widget;
            if (!wdg.Hoverable || !wdg.Alive || !wdg.Enabled)
                continue;
    
            if (wdg.Hittest(cursor))
            {
                hit = wdg;
                break;
            }
        }
    
        if (_hoveredWidget != hit)
        {
            if (_hoveredWidget != null)
            {
                _hoveredWidget.HoveredNow = false;
                _hoveredWidget.OnHoverExit?.Invoke(cursor.X, cursor.Y);
            }
    
            _hoveredWidget = hit;
    
            if (_hoveredWidget != null)
            {
                _hoveredWidget.HoveredNow = true;
                _hoveredWidget.OnHoverEnter?.Invoke(cursor.X, cursor.Y);
            }
        }
    
        _hoveredWidget?.OnHover?.Invoke(cursor.X, cursor.Y);
    }
    
    
    private void DispatchClick(ClickEvent e)
    {
        // Если отпускают кнопку — гарантированно отдаём событие тому, кого нажали
        if (!e.IsPress && e.Button == MouseButton.Left && _pressedWidget != null)
        {
            var target = _pressedWidget;
            _pressedWidget = null;
            if (target.Alive && target.Enabled)
                target.OnClick?.Invoke(e);
            return;
        }
    
        for (var i = _renderCommands.Count - 1; i >= 0; i--)
        {
            var cmd = _renderCommands[i];
            if (cmd.Kind != RenderCommandKind.Begin) continue;
    
            var wdg = cmd.Widget;
            if (!wdg.Clickable || !wdg.Alive || !wdg.Enabled)
                continue;
            if (!wdg.Hittest(e.Position))
                continue;
    
            if (e.IsPress && e.Button == MouseButton.Left)
                _pressedWidget = wdg;
    
            wdg.OnClick?.Invoke(e);
            break;
        }
    }
    
    private void DispatchScroll(Vector2 delta)
    {
        for (var i = _renderCommands.Count - 1; i >= 0; i--)
        {
            var cmd = _renderCommands[i];
            if (cmd.Kind != RenderCommandKind.Begin) continue;
    
            var wdg = cmd.Widget;
            if (!wdg.NeedScrollEvent || !wdg.Alive || !wdg.Enabled)
                continue;
            if (!wdg.Hittest(Mouse))
                continue;
    
            wdg.OnScroll?.Invoke(delta.X, delta.Y);
            break;
        }
    }

    #endregion
}