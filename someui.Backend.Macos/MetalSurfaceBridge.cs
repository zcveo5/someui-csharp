using System;
using AppKit;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using Metal;
using SkiaSharp;
using someui.DrawSurface;

namespace someui.Backend.Macos;

#if __MACOS__
public class MetalSurfaceBridge : ISurfaceBridge
{
    private readonly SKSurfaceProperties _properties;
    private readonly IMTLDevice _device;
    private readonly IMTLCommandQueue _commandQueue;
    private readonly CAMetalLayer _metalLayer;
    private readonly GRMtlBackendContext _grMtlBackendContext;
    private readonly GRContext _grContext;

    private int _width;
    private int _height;
    
    public MetalSurfaceBridge(NSWindow nsWindow, SKSurfaceProperties props)
    {
        _properties = props;

        _device = MTLDevice.SystemDefault
            ?? throw new InvalidOperationException("MTLDevice.SystemDefault returned null");

        _commandQueue = _device.CreateCommandQueue()
            ?? throw new InvalidOperationException("CreateCommandQueue returned null");

        // 1. Create and configure CAMetalLayer
        _metalLayer = new CAMetalLayer
        {
            Device = _device,
            PixelFormat = MTLPixelFormat.BGRA8Unorm,
            FramebufferOnly = false, // Skia sometimes reads from the render target
            ContentsGravity = CALayer.GravityTopLeft,
            BackgroundColor = NSColor.Black.CGColor
        };

        // 2. Attach layer to the window's contentView
        var contentView = nsWindow.ContentView
            ?? throw new InvalidOperationException("NSWindow.ContentView is null");

        contentView.WantsLayer = true;
        contentView.Layer = _metalLayer;
        contentView.LayerContentsPlacement = NSViewLayerContentsPlacement.TopLeft;

        // Window background fallback if live resize outpaces the layer
        nsWindow.BackgroundColor = NSColor.Black;

        // 3. Initialize Skia GRContext over Metal (pass native Objective-C handles)
        _grMtlBackendContext = new GRMtlBackendContext
        {
            DeviceHandle = _device.Handle,
            QueueHandle = _commandQueue.Handle
        };

        _grContext = GRContext.CreateMetal(_grMtlBackendContext)
            ?? throw new InvalidOperationException("GRContext.CreateMetal returned null");
    }
    
    public MetalSurfaceBridge(IntPtr nsWindowHandle, SKSurfaceProperties props)
        : this(ObjCRuntime.Runtime.GetNSObject<NSWindow>(nsWindowHandle)
               ?? throw new ArgumentException("Invalid NSWindow handle", nameof(nsWindowHandle)),
               props)
    {
    }

    public void UpdateSurface(int width, int height)
    {
        if (width <= 0 || height <= 0) return;

        _width = width;
        _height = height;
        _metalLayer.DrawableSize = new CGSize(width, height);
    }

    public void Frame(Action<SKSurface> render)
    {
        if (_width <= 0 || _height <= 0) return;

        using var pool = new NSAutoreleasePool();

        var drawable = _metalLayer.NextDrawable();
        if (drawable == null) return;

        var textureInfo = new GRMtlTextureInfo(drawable.Texture.Handle);
        using var renderTarget = new GRBackendRenderTarget(_width, _height, textureInfo);

        using var surface = SKSurface.Create(
            _grContext,
            renderTarget,
            GRSurfaceOrigin.TopLeft,
            SKColorType.Bgra8888,
            _properties);

        if (surface == null) return;

        render(surface);

        surface.Flush();
        _grContext.Flush();

        var commandBuffer = _commandQueue.CommandBuffer();
        if (commandBuffer != null)
        {
            commandBuffer.PresentDrawable(drawable);
            commandBuffer.Commit();
        }
    }

    public SKSurface? GetSurface() => null;
    public GRContext? GetContext() => _grContext;
    public void Flush(SilkWindow oldWindow) { } // Present happens in Frame()
    public bool IsEachFrameCall() => true;
    public bool IsGPU() => true;

    public void Dispose()
    {
        _grContext.AbandonContext(true);
        _grContext.Dispose();
        _grMtlBackendContext.Dispose();
        _metalLayer.Dispose();
        _commandQueue.Dispose();
        _device.Dispose();
    }
}
#endif