using System;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using Metal;
using SkiaSharp;
using AppKit;
using someui.Drawing;

namespace someui.Backend.Macos;

public class MetalWindowContext : IWindowContext
{
    private readonly CAMetalLayer _caMetalLayer;
    private readonly MetalSharedContext _sharedContext;
    private int _width;
    private int _height;
    private float _scale = 1f;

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
            Opaque = true // Ensures no alpha blending overhead with window background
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
        
        // Critical for Retina displays:
        _caMetalLayer.ContentsScale = scaleFactor;
        _caMetalLayer.DrawableSize = new CGSize(_width, _height); // Must be in physical pixels!
    }

    public void Frame(Action<SKSurface> renderAction)
    {
        if (_width <= 0 || _height <= 0)
        {
            Console.WriteLine($"[MTLWinCWarning] w/h <= 0");
            return;
        }

        using var pool = new NSAutoreleasePool();
    
        var drawable = _caMetalLayer.NextDrawable();
        if (drawable is null) 
        {
            Console.WriteLine($"[MTLWinCWarning] drawable1 is null");
            return;
        }

        var textureInfo = new GRMtlTextureInfo(drawable.Texture.Handle);
        using var renderTarget = new GRBackendRenderTarget(_width, _height, textureInfo);

        using var surface = SKSurface.Create(
            _sharedContext.GrContext,
            renderTarget,
            GRSurfaceOrigin.TopLeft,
            SKColorType.Bgra8888);
        
        if (surface is null)
        {
            Console.WriteLine($"[MTLWinCError] Failed to create SkiaSharp surface");
            return;
        }

        surface.Canvas.Save();
        
        // Scale the canvas so logical UI coords draw crisply at high DPI
        surface.Canvas.Scale(_scale);

        renderAction(surface);
        
        surface.Canvas.Restore();
        
        surface.Flush();
        _sharedContext.GrContext.Flush();

        var commandBuffer = _sharedContext.CommandQueue.CommandBuffer();
        if (commandBuffer is null)
        {
            Console.WriteLine($"[MTLWinCWarning] commandBuffer is null");
            return;
        }
        commandBuffer.PresentDrawable(drawable);
        commandBuffer.Commit();
    }

    public void Dispose()
    {
        _caMetalLayer.Dispose();
    }
}