using System.Numerics;
using SkiaSharp;
using someui.Widget;

namespace someui;

public class Window
{
    private WindowBackend _backend;
    private IWindowingApp _app;
    
    public event Action<Vector2>? OnResize;
    public event Action<Vector2>? OnMove;
    public event Action<Vector2>? OnMouseMove;
    public event Action<Vector2>? OnScroll;
    public event Action<KeyboardEvent>? OnKeyboard;
    public event Action<ClickEvent>? OnClick;
    public event Action<bool>? OnFocusChanged;

    private List<BaseWidget> _flatWidgets = [];
    private bool _flatDirty;
    private bool _sceneDirty;

    public SceneWidget RootWidget;
    
    public Window(IWindowingApp app, WindowOptions options)
    {
        RootWidget = options.RootWidget ?? new SceneWidget(null);
        
        _app = app;
        _backend = _app.Create(options);

        _backend.OnResize += (vec) => OnResize?.Invoke(vec);
        _backend.OnMove += (vec) => OnMove?.Invoke(vec);
        _backend.OnMouseMove += (vec) => OnMouseMove?.Invoke(vec);
        _backend.OnScroll += (vec) => OnScroll?.Invoke(vec);
        _backend.OnKeyboard += (e) => OnKeyboard?.Invoke(e);
        _backend.OnClick += (e) => OnClick?.Invoke(e);
        _backend.OnFocusChanged += (state) => OnFocusChanged?.Invoke(state);

        _backend.OnRedraw += Draw;
    }

    public void InvalidateFlat()
    {
        if (_flatDirty) return;
        _flatDirty = true;
        _app.Post(RebuildFlat);
    }

    public void Invalidate() => _backend.Invalidate();

    public void InvalidateScene()
    {
        if (_sceneDirty) return;
        _sceneDirty = true;
        _app.Post(() =>
        {
            _sceneDirty = false;
            RootWidget.RebuildScene();
        });
    }

    private void Draw(SKSurface surface)
    {
        var canvas = surface.Canvas;

        foreach (var widget in _flatWidgets)
        {
            widget.Draw(canvas, surface);
        }
    }

    private void RebuildFlat()
    {
        if (!_flatDirty) return;
        _flatDirty = false;
        var nextList = new List<BaseWidget> { RootWidget };
        CollectRecursive(RootWidget, nextList);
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

    
}