using System.Numerics;
using SkiaSharp;
using someui.Widget;
using someui.Widget.Widgets;
using someui.Widgets;

namespace someui;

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

    private readonly SceneWidget _root;
    public SceneWidget Body;
    public readonly SceneWidget HeaderWidget;
    public ContextMenu? ContextMenu = null;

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
        Backend.OnSafeInsetsChange += r => _root?.ContentInset = r;
        Backend.OnAnimationFrame += (dt) => RealAnimationFrame?.Invoke(dt);
        
        Backend.OnRedraw += Draw;

        OnMouseMove += vec => Mouse = vec;
        OnMouseMove += DispatchHover;
        OnClick += DispatchClick;
        OnScroll += DispatchScroll;
        
        _root = options.RootWidget ?? new SceneWidget(null, this);
        _root.Propagate = false;
        _root.CurrentSizeHint = () => Size;
        _root.Gap = 0;
        _root.ContentInset = Backend.SafeInsets;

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

        if (options.ContextMenu)
            ContextMenu = new ContextMenu(this);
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
            if (_flatDirty)
            {
                _flatDirty = false;
                RebuildFlat();
            }
            if (_sceneDirty)
            {
                _sceneDirty = false;
                _root.RebuildScene();
            }
            Invalidate();
            _postedInvalidated = false; 
        });
    }

    public void InvalidateScene()
    {
        if (_sceneDirty) return;
        _sceneDirty = true;
        PostInvalidated();
    }

    private void Draw(SKSurface surface)
    {
        var canvas = surface.Canvas;
        canvas.Clear(Background);
        
        foreach (var widget in _flatWidgets)
        {
            widget.Draw(canvas, surface);
        }
    }

    private void RebuildFlat()
    {
        var nextList = new List<BaseWidget> { _root };
        CollectRecursive(_root, nextList);
        nextList.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));
        
        _flatWidgets = nextList;
        
        return;
        
        static void CollectRecursive(BaseWidget parent, List<BaseWidget> list)
        {
            foreach (var child in parent.Children.Where(child => child is { Enabled: true, Alive: true }))
            {
                list.Add(child);
                if (child.Children.Count > 0)
                {
                    CollectRecursive(child, list);
                }
            }
        }
    }

    public void Dispose()
    {
        OnDispose?.Invoke();
        Backend.Dispose();
        _root.Dispose();
    }

    public void Close() => Backend.Close();

    #region Dispatchers
    

    private void DispatchHover(Vector2 cursor)
    {
        var fired = false;

        for (var i = _flatWidgets.Count - 1; i >= 0; i--)
        {
            var wdg = _flatWidgets[i];
            if (!wdg.Clickable || !wdg.Alive || !wdg.Enabled)
                continue;

            var isHit = !fired && wdg.Hittest(cursor);

            if (isHit)
            {
                if (!wdg.HoveredNow)
                {
                    wdg.OnHoverEnter?.Invoke(cursor.X, cursor.Y);
                }

                wdg.OnHover?.Invoke(cursor.X, cursor.Y);
                fired = true;
            }
            else if (wdg.HoveredNow)
            {
                wdg.OnHoverExit?.Invoke(cursor.X, cursor.Y);
            }
        }
    }

    private void DispatchClick(ClickEvent e)
    {
        for (var i = _flatWidgets.Count - 1; i >= 0; i--)
        {
            var wdg = _flatWidgets[i];
            if (!wdg.Clickable || !wdg.Alive || !wdg.Enabled | !wdg.Clickable)
                continue;
            if (!wdg.Hittest(e.Position))
                continue;

            wdg.OnClick?.Invoke(e);
            break; // Stop after hitting the topmost widget
        }
    }

    private void DispatchScroll(Vector2 delta)
    {
        for (var i = _flatWidgets.Count - 1; i >= 0; i--)
        {
            var wdg = _flatWidgets[i];
            if (!wdg.Clickable || !wdg.Alive || !wdg.Enabled | !wdg.Scrollable)  
                continue;
            if (!wdg.Hittest(Mouse))
                continue;

            wdg.OnScroll?.Invoke(delta.X, delta.Y);
            break; // Stop after hitting the topmost widget
        }
    }
    

    #endregion
}