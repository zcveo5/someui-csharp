#if false
using Silk.NET.Maths;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.DrawSurface;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using SharpGen.Runtime;
using Silk.NET.Input;
using someui.CABIBinds;
using someui.CrossPlatformHeaderless;
using someui.Widget;
using someui;

namespace someui;

public struct WindowCreateResult(SilkWindow window, SceneWidget widget)
{
    public readonly SilkWindow Window = window;
    public readonly SceneWidget Widget = widget;
}

//public record ClickEvent(MouseButton Button, bool IsPress, BaseWidget? Caught, Vector2 Pos);

[PyExport]
public class SilkWindow : IDisposable
{
    public static List<someui.SilkWindow> Windows => WindowLoop.Windows;
    private static int _windowIdx = 0;

    private int _myWindowIdx;

    private bool _isReady = false;
    public SceneWidget RootWidget
    {
        get;
        set
        {
            field = value;
            Console.WriteLine($"{this}: Set new root to {value}");
            if (!_isReady) return;
            Propagate = value.ChildrenPlacementConfig.Propagate;
            InvalidateFlat();
            InvalidateScene();
        }
    }

    public SKColor BgColor
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    } = SKColors.White;

    private readonly IWindow _silkWindow;
    private List<BaseWidget> _flatRenderList = new();

    private bool _isDrawDirty = true;
    private bool _isSceneDirty = true;
    private bool _isFlatDirty = true;

    public bool Debug = false;
    
    public float ScalingX;
    public float ScalingY;

    public SKSurface? Surface => SurfaceBridge.GetSurface();
    public ISurfaceBridge SurfaceBridge { get; }

    private event Action<float>? RealAnimationFrame;

    public event Action<BaseWidget>? FocusWidget;
    public event Action<float>? AnimationFrame
    {
        add
        {
            RealAnimationFrame += value;
            Windows[0].GetWindow().IsEventDriven = false;
        }
        remove
        {
            RealAnimationFrame -= value;
            if (RealAnimationFrame == null)
                Windows[0].GetWindow().IsEventDriven = true;
        }
    }
    public event Action<IKeyboard, char>? KeyboardChar;
    public event Action<IKeyboard, Key>? KeyboardPress;

    public string? Name = null;

    public override string ToString()
    {
        if (Name != null)
            return $"Window({Name})";
        return $"Window(Idx{_myWindowIdx})";
    }

    private List<WindowBehavior> _behaviors = new();

    public void AddBehavior(WindowBehavior windowBehavior)
    {
        _behaviors.Add(windowBehavior);
        windowBehavior.OnAttach(this);
    }

    public bool NeedAnimateScroll;
    public float ScrollMod = 1f;

    public ContextMenu? ContextMenu { get; private set; }

    public static event Action<someui.SilkWindow>? OnCreate;

    public SilkWindow(
        SceneWidget rootWidget,
        string title = "SomeUI Window",
        int width = 600,
        int height = 400,
        Func<someui.SilkWindow, SKSurfaceProperties, ISurfaceBridge>? surfaceBridge = null,
        Func<Silk.NET.Windowing.WindowOptions, Silk.NET.Windowing.WindowOptions>? optionsExtend = null,
        bool headerless = false, bool windowMenu = true)
    {
        _windowIdx++;
        _myWindowIdx = _windowIdx;
        
        var windowOptions = Silk.NET.Windowing.WindowOptions.Default;
        windowOptions.API = new GraphicsAPI(ContextAPI.None, new APIVersion());

        NeedAnimateScroll = !OperatingSystem.IsMacOS();
        
        ScrollMod = OperatingSystem.IsWindows() ? 12f : 1f;
        
        var createBridge = surfaceBridge;
        if (surfaceBridge == null)
        {
            if (_myWindowIdx == 1)
            {
                if (OperatingSystem.IsMacOS())
                {
                    createBridge = (wnd, p) => new RasterSurfaceBridge(p);
                }
                else if (OperatingSystem.IsWindows())
                {
                    createBridge = (wnd, p) => new Direct3D12SurfaceBridge(wnd, p);
                }
                else
                {
                    createBridge = (wnd, p) => new OpenGlSurfaceBridge(p);
                    windowOptions.API = GraphicsAPI.Default;
                }
            }
            else
            {
                createBridge = (wnd, p) => new RasterSurfaceBridge(p);
            }
        }

        RootWidget = rootWidget;
        var props = new SKSurfaceProperties(
            SKSurfacePropsFlags.None,
            SKPixelGeometry.Unknown);

        if (createBridge == null)
            throw new Exception("Cannot find suitable SurfaceBridge");
        
        windowOptions.Title = title;
        windowOptions.Size = new Vector2D<int>(width, height);
        windowOptions.FramesPerSecond = 0;
        windowOptions.UpdatesPerSecond = 0;
        windowOptions.IsEventDriven = _myWindowIdx == 1;
        
        if (optionsExtend != null)
            windowOptions = optionsExtend(windowOptions);
        
        Silk.NET.Windowing.Glfw.GlfwWindowing.RegisterPlatform();
        Silk.NET.Input.Glfw.GlfwInput.RegisterPlatform();
        try
        {
            _silkWindow = Silk.NET.Windowing.Window.Create(windowOptions);
            _silkWindow.Initialize();
        }
        catch (Exception ex)
        {
            var oldFg = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(ex.ToString());
            Console.ForegroundColor = oldFg;
            throw;
        }
        SurfaceBridge = createBridge(this, props);
        var fbSize = _silkWindow.FramebufferSize;
        var wnSize = _silkWindow.Size;
        ScalingX = fbSize.X / (float)wnSize.X;
        ScalingY = fbSize.Y / (float)wnSize.Y;
        SurfaceBridge.UpdateSurface(fbSize.X, fbSize.Y);
        
        Console.WriteLine($"{this} SurfaceBridge: {SurfaceBridge.GetType().Name}");
        
        _silkWindow.Render += (dt) =>
        {
            _isDrawDirty = false;
            RealAnimationFrame?.Invoke((float)dt);
            DrawContentWrapper();
        };
        
        _silkWindow.Update += (dt) =>
        {
            if (_isFlatDirty)
            {
                _isFlatDirty = false;
                RebuildFlatChildren();
            }
            
            if (_isSceneDirty)
            {
                _behaviors.ForEach(b => b.BeforeSceneRebuild(this));
                _isSceneDirty = false;
                RootWidget.RebuildScene();
                _behaviors.ForEach(b => b.OnSceneRebuild(this));
            }
            
            if (!_isDrawDirty && RealAnimationFrame == null) return;
            _silkWindow.DoRender();
        };

        CallSoon(() => {
            Console.WriteLine($"{this} Create menu: {windowMenu}");
            if (!windowMenu) return;
            ContextMenu = new ContextMenu(this);
            OnDispose += ContextMenu.Dispose;
        });

        _silkWindow.FramebufferResize += vector =>
        {
            SurfaceBridge.UpdateSurface(vector.X, vector.Y);
            _silkWindow.DoRender();
            RootWidget.InvalidateScene();
            RootWidget.RebuildScene();
        };

        if (OperatingSystem.IsWindows())
            CallAfter(SyncLoop, 2f);
        
        var input = _silkWindow.CreateInput();
        foreach (var mouse in input.Mice)
        {
            mouse.MouseMove += DispatchMouseHover;
            mouse.MouseUp += DispatchMouseUp;
            mouse.MouseDown += DispatchMouseDown;
            mouse.Scroll += DispatchScroll;
        }

        foreach (var keyboard in input.Keyboards)
        {
            keyboard.KeyDown += (kb, key, _) => KeyboardPress?.Invoke(kb, key);
            keyboard.KeyChar += (kb, chr) =>
            {
                KeyboardChar?.Invoke(kb, chr);
            };
        }

        Propagate = RootWidget.ChildrenPlacementConfig.Propagate;
        
        Windows.Add(this);
        _isReady = true;

        _silkWindow.Closing += OnlyDispose;
        
        OnCreate?.Invoke(this);
        if (_myWindowIdx == 1)
            OnDispose += WindowLoop.Stop;

        OnDispose += () => Console.WriteLine($"Dispose {this}");
        
        if (headerless)
            AddBehavior(new WindowHeaderlessBehaviour());
        
        return;
        
        void SyncLoop()
        {
            SyncUpsToMonitorHz();
            CallAfter(SyncLoop, 2f);
        }
    }

    private void SyncUpsToMonitorHz()
    {
        _silkWindow.UpdatesPerSecond = _silkWindow.FramesPerSecond = _silkWindow.Monitor?.VideoMode.RefreshRate ?? 60;
    }
    
    private void SetSizeForRootWidgetOnResize(Vector2D<int> vector)
    {
        RootWidget.SetSize(vector.X, vector.Y);
        InvalidateScene();
    }

    public bool Propagate
    {
        get => RootWidget.ChildrenPlacementConfig.Propagate;
        set
        {
            RootWidget.ChildrenPlacementConfig.Propagate = value;
            if (_silkWindow.WindowBorder != WindowBorder.Hidden)
                _silkWindow.WindowBorder = value ? WindowBorder.Fixed : WindowBorder.Resizable;
            if (!value)
            {
                _silkWindow.Resize += SetSizeForRootWidgetOnResize;
                RootWidget.SetSize(_silkWindow.Size.X, _silkWindow.Size.Y);
            }
            else
            {
                _silkWindow.Resize -= SetSizeForRootWidgetOnResize;
            }
        }
    }
    public static WindowCreateResult MakeWithRootWidget(string? title = null,
        int width = 600,
        int height = 400,
        Func<someui.SilkWindow, SKSurfaceProperties, ISurfaceBridge>? surfaceBridge = null,
        Func<Silk.NET.Windowing.WindowOptions, Silk.NET.Windowing.WindowOptions>? optionsExtend = null,
        bool headerless = false, bool windowMenu = true)
    {
        var widget = new SceneWidget(null);
        var window = new someui.SilkWindow(widget, title ?? "SomeUI Window", width, height, surfaceBridge, optionsExtend, headerless, windowMenu);
        widget.RealWindow = window;
        window.Propagate = false;
        window.Invalidate();
        return new WindowCreateResult(window, widget);
    }
    
    public IWindow GetWindow() => _silkWindow;
    
    public void SetSize(int width, int height)
    {
        _silkWindow.Size = new Vector2D<int>(width, height);
    }
    
    public void SetPosition(int x, int y)
    {
        _silkWindow.Position = new Vector2D<int>(x, y);
    }

    public float X => _silkWindow.Position.X;
    public float Y => _silkWindow.Position.Y;
    
    public float Width => _silkWindow.Size.X;
    public float Height => _silkWindow.Size.Y;

    public void Hide() => _silkWindow.IsVisible = false;
    public void Show() => _silkWindow.IsVisible = true;

    public bool IsVisible => _silkWindow.IsVisible;

    private void RebuildFlatChildren()
    {
        _behaviors.ForEach(b => b.BeforeFlatChange(this));
        var nextList = new List<BaseWidget>();
        nextList.Add(RootWidget);
        CollectRecursive(RootWidget, nextList);
        nextList.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));
        
        _flatRenderList = nextList;
        _behaviors.ForEach(b => b.OnFlatChange(this));
    }

    private void CollectRecursive(BaseWidget parent, List<BaseWidget> list)
    {
        foreach (var child in parent.Children)
        {
            if (!child.Enabled || !child.Alive) continue;
            list.Add(child);
            if (child.Children.Count > 0)
            {
                CollectRecursive(child, list);
            }
        }
    }

    public static void WakeLoop()
    {
        WindowLoop.Wake();
    }

    public static void CallAt(Action action, DateTime deadline) => WindowLoop.CallAt(action, deadline);

    public static void CallAfter(Action action, float afterSec) =>
        CallAt(action, DateTime.Now.AddSeconds(afterSec));

    public static void CallSoon(Action action) =>
        CallAt(action, DateTime.MinValue);
    
    public void Invalidate() {
        if (_isDrawDirty) return;
        _isDrawDirty = true;
        //Console.WriteLine($"{this}: Invalidate");
        WakeLoop();
    }

    public void InvalidateScene()
    {
        _isSceneDirty = true; 
        Invalidate();
        WakeLoop();
    }
    
    public void InvalidateFlat() {
        _isFlatDirty = true; 
        Invalidate();
        WakeLoop();
    }

    private DateTime _lastTime = DateTime.UtcNow;
    private List<double> _fpsAvr = new();

    private void DrawContentWrapper()
    {
        if (SurfaceBridge.IsEachFrameCall())
            SurfaceBridge.Frame(DrawContent);
        else
        {
            var surface = SurfaceBridge.GetSurface();
            if (surface == null) return;
            DrawContent(surface);
        }
    }

    public event Action<SKCanvas>? Render;
    
    private void DrawContent(SKSurface ctx)
    {
        if (!_silkWindow.IsVisible) return;

        //Console.WriteLine($"{this}: Redraw");
        
        var sTime = DateTime.UtcNow;
        
        var canvas = ctx.Canvas;
        
        canvas.Clear(BgColor);
        canvas.Save();
        canvas.Scale(ScalingX, ScalingY);
        BaseWidget? toDebug = null;
        var c = 0;
        foreach (var child in _flatRenderList)
        {
            c++;
            if (child.Draw(canvas, ctx))
                toDebug = child;
        }
        
        var eTime = DateTime.UtcNow;
        var between = (eTime - _lastTime).TotalSeconds;

        if (_fpsAvr.Count > 10)
            _fpsAvr.RemoveAt(0);
                
        _fpsAvr.Add(between);

        if (Debug)
        {
            canvas.DrawText($"Wnd {_myWindowIdx} Root size: {RootWidget.ActualWidth}x{RootWidget.ActualHeight} ft {(eTime - sTime).Milliseconds}ms fps {1 / (_fpsAvr.Sum() / _fpsAvr.Count)}", 10, 10, SKTextAlign.Left, WidgetStatic.DebugFont, WidgetStatic.RedDebugPaint);
            canvas.DrawText($"IsEventDriven: {_silkWindow.IsEventDriven} AnimationsEvent: {RealAnimationFrame}", 10, 22, WidgetStatic.DebugFont, WidgetStatic.RedDebugPaint);
            canvas.DrawText($"Drawn {c}/{_flatRenderList.Count} delta {between}", 10, 34, WidgetStatic.DebugFont, WidgetStatic.RedDebugPaint);
        }

        if (toDebug != null)
        {
            toDebug.DrawDebug(canvas);
        }
        
        Render?.Invoke(canvas);
        
        canvas.RestoreToCount(0);
        canvas.Flush();
        SurfaceBridge.Flush(this);
        
        _lastTime = DateTime.UtcNow;
    }
    
    public bool RunOnce()
    {
        _silkWindow.DoEvents();
        if (_silkWindow.IsClosing)
        {
            _silkWindow.Reset();
            return false;
        }

        _silkWindow.DoUpdate();
        return true;
    }

    public event Action? OnDispose;

    public void OnlyDispose()
    {
        ContextMenu?.Dispose();
        OnDispose?.Invoke();
        OnDispose = null;
    }

    public void Dispose()
    {
        _silkWindow.Close();
        OnlyDispose();
    }

    public void Run() => WindowLoop.Run();

    public event Action<float, float>? OnMouseMove; 
    
    private void DispatchMouseHover(IMouse? mouse, Vector2 position)
    {
        var x = (int)position.X;
        var y = (int)position.Y;
        
        //if (x == _lastMouseX && y == _lastMouseY)
        //    return;

        _lastMouseX = x;
        _lastMouseY = y;
        
        OnMouseMove?.Invoke(x, y);

        var taken = false;
        
        foreach (var child in Enumerable.Reverse(_flatRenderList))
        {
            if (!child.Enabled || !child.Hoverable) continue;
            if (child.Hittest(x, y))
            {
                if (taken) continue;
                if (!child.HoveredNow)
                {
                    child.HoveredNow = true;
                    child.MouseEvents.OnHoverEnter?.Invoke(x, y);
                }
                
                child.MouseEvents.OnHover?.Invoke(x, y); 
                taken = true;
            }

            else if (child.HoveredNow)
            {
                child.HoveredNow = false;
                child.MouseEvents.OnHoverExit?.Invoke(x, y);
            }
        }

        if (DebugLogger.EnabledHover)
            Invalidate();
    }

    private int _lastMouseX = 0;
    private int _lastMouseY = 0;

    public int CursorX => _lastMouseX;
    public int CursorY => _lastMouseY;
    
    private void DispatchMouseDown(IMouse mouse, Silk.NET.Input.MouseButton btn)
    {
        var x = mouse.Position.X;
        var y = mouse.Position.Y;
        
        var caught = Propagate();
        
        if (OnClick == null) return;

        var rec = new ClickEvent(new Vector2(x, y), (int)btn, true);
        OnClick.Invoke(rec);
        
        return;
        
        BaseWidget? Propagate()
        {
            foreach (var child in Enumerable.Reverse(_flatRenderList))
            {
                if (!child.Enabled || !child.Clickable) continue;
                if (!child.Hittest(x, y)) continue;

                if (!child.HeldNow)
                    child.HeldNow = true;

                switch (btn)
                {
                    case Silk.NET.Input.MouseButton.Left:
                        child.MouseEvents.OnLeftButtonPress?.Invoke(x, y);
                        return child;
                    case Silk.NET.Input.MouseButton.Right:
                        child.MouseEvents.OnRightButtonPress?.Invoke(x, y);
                        return child;
                }
            }
            return null;
        }
    }

    public event Action<ClickEvent>? OnClick;

    private void DispatchMouseUp(IMouse mouse, Silk.NET.Input.MouseButton btn)
    {
        var x = mouse.Position.X;
        var y = mouse.Position.Y;
        
        var caught = Propagate();
        
        if (OnClick == null) return;

        var rec = new ClickEvent(new Vector2(x, y), (int)btn, false);
        OnClick.Invoke(rec);
        
        return;
        
        BaseWidget? Propagate()
        {
            foreach (var child in Enumerable.Reverse(_flatRenderList))
            {
                if (!child.Enabled || !child.Clickable) continue;
                if (!child.Hittest(x, y)) continue;

                if (child.HeldNow)
                    child.HeldNow = false;
                else continue;

                switch (btn)
                {
                    case Silk.NET.Input.MouseButton.Left:
                        child.MouseEvents.OnLeftButtonRelease?.Invoke(x, y);
                        return child;
                    case Silk.NET.Input.MouseButton.Right:
                        child.MouseEvents.OnRightButtonRelease?.Invoke(x, y);
                        return child;
                }
            }
            return null;
        }
    }

    private Vector2 AlignScrollTouchpad(float dx, float dy)
    {
        return MathF.Abs(dx) > MathF.Abs(dy) ? new Vector2(dx, 0) : new Vector2(0, dy);
    }
    
    private void DispatchScroll(IMouse mouse, ScrollWheel wheel)
    {
        var x = mouse.Position.X;
        var y = mouse.Position.Y;

        foreach (var child in Enumerable.Reverse(_flatRenderList))
        {
            if (!child.Enabled || !child.Scrollable) continue;
            var ht = child.Hittest(x, y);
            if (!ht) continue;

            var vec = AlignScrollTouchpad(wheel.X * 10, wheel.Y * 10);
            
            child.MouseEvents.OnScroll?.Invoke(vec.X * ScrollMod, vec.Y * ScrollMod); // из-за *0.1f в коде глфв
            break;
        }
        
        DispatchMouseHover(null, new Vector2(x, y));

        WakeLoop();
    }
}
#endif