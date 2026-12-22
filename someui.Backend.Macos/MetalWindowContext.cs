using CoreAnimation;
using CoreGraphics;
using Foundation;
using Metal;
using SkiaSharp;
using someui.Drawing;

namespace someui.Backend.Macos;

public class MetalWindowContext : IWindowContext
{
    private readonly CAMetalLayer _caMetalLayer;
    private readonly MetalSharedContext _sharedContext;
    private int _width;
    private int _height;
    private float _scale;

    public MetalWindowContext(NSWindow nsWindow, MetalSharedContext metalSharedContext)
    {
        _sharedContext = metalSharedContext;

        _caMetalLayer = new CAMetalLayer
        {
            Device = metalSharedContext.Device,
            PixelFormat = MTLPixelFormat.BGRA8Unorm,
            FramebufferOnly = false,
            ContentsGravity = CALayer.GravityTopLeft,
            BackgroundColor = NSColor.Black.CGColor,
            ContentsScale = 1f
        };

        var contentView = nsWindow.ContentView
                          ?? throw new InvalidOperationException("NSWindow.ContentView is null");

        contentView.WantsLayer = true;
        contentView.Layer = _caMetalLayer;
        contentView.LayerContentsPlacement = NSViewLayerContentsPlacement.TopLeft;
        nsWindow.BackgroundColor = NSColor.Black;
    }

    public void Resize(int width, int height, float scaleFactor = 1f)
    {
        if (width <= 0 || height <= 0) return;
        
        _scale = scaleFactor;
        _width = (int)(width * scaleFactor);
        _height = (int)(height * scaleFactor);
        _caMetalLayer.DrawableSize = new CGSize(width, height);
    }

    public void Frame(Action<SKSurface> renderAction)
    {
        if (_width <= 0 || _height <= 0) return;

        using var pool = new NSAutoreleasePool();
    
        Console.WriteLine($"DrawableSize={_caMetalLayer.DrawableSize}, Bounds={_caMetalLayer.Bounds}, Device={_caMetalLayer.Device != null}");
        var drawable = _caMetalLayer.NextDrawable();
        if (drawable is null) 
        {
            Console.WriteLine($"[Warning] drawable1 is null");
            return;
        };;

        var textureInfo = new GRMtlTextureInfo(drawable.Texture.Handle);
        using var renderTarget = new GRBackendRenderTarget(_width, _height, textureInfo);

        using var surface = SKSurface.Create(
            _sharedContext.GrContext,
            renderTarget,
            GRSurfaceOrigin.TopLeft,
            SKColorType.Bgra8888);
        
        Console.WriteLine($"{surface.Canvas.GetDeviceClipBounds(out var rect)} {rect}");

        if (surface is null)
        {
            Console.WriteLine($"[Warning] surface is null");
            return;
        };

        surface.Canvas.Save();
        surface.Canvas.Scale(_scale);

        renderAction(surface);
        
        surface.Canvas.Restore();
        
        surface.Flush();
        _sharedContext.GrContext.Flush();

        var commandBuffer = _sharedContext.CommandQueue.CommandBuffer();
        if (commandBuffer is null)
        {
            Console.WriteLine($"[Warning] commandBuffer is null");
            return;
        };
        commandBuffer.PresentDrawable(drawable);
        commandBuffer.Commit();
    }

    public void Dispose()
    {
        _caMetalLayer.Dispose();
    }
}