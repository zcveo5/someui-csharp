using System;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using Metal;
using SkiaSharp;
using UIKit;
using someui.Drawing;
using someui.Widget;

namespace someui.Backend.iOS;

public class MetalWindowContext : IWindowContext
{
    private readonly CAMetalLayer _caMetalLayer;
    private readonly MetalSharedContext _sharedContext;
    private int _width;
    private int _height;
    private float _scale = 1f;

    public MetalWindowContext(CAMetalLayer metalLayer, MetalSharedContext metalSharedContext)
    {
        _sharedContext = metalSharedContext;
        _caMetalLayer = metalLayer;

        _caMetalLayer.Device = metalSharedContext.Device;
        _caMetalLayer.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        _caMetalLayer.FramebufferOnly = false;
        _caMetalLayer.ContentsGravity = CALayer.GravityTopLeft;
        _caMetalLayer.BackgroundColor = UIColor.Black.CGColor;
        _caMetalLayer.Opaque = true;
    }

    public void Resize(int width, int height, float scaleFactor = 1f)
    {
        if (width <= 0 || height <= 0) return;

        _scale = scaleFactor;
        _width = (int)(width * scaleFactor);
        _height = (int)(height * scaleFactor);

        _caMetalLayer.ContentsScale = scaleFactor;
        _caMetalLayer.DrawableSize = new CGSize(_width, _height);
    }

    public void Frame(Action<SKSurface> renderAction)
    {
        if (_width <= 0 || _height <= 0) return;

        using var pool = new NSAutoreleasePool();

        using var drawable = _caMetalLayer.NextDrawable();
        if (drawable is null) return;

        var textureInfo = new GRMtlTextureInfo(drawable.Texture.Handle);
        using var renderTarget = new GRBackendRenderTarget(_width, _height, textureInfo);

        using var surface = SKSurface.Create(
            _sharedContext.GrContext,
            renderTarget,
            GRSurfaceOrigin.TopLeft,
            SKColorType.Bgra8888);

        if (surface is null) return;

        surface.Canvas.Save();
        surface.Canvas.Scale(_scale);

        renderAction(surface);

        surface.Canvas.Restore();

        surface.Flush();
        _sharedContext.GrContext.Submit(true);

        using var commandBuffer = _sharedContext.CommandQueue.CommandBuffer();
        if (commandBuffer is null) return;

        commandBuffer.PresentDrawable(drawable);
        commandBuffer.Commit();
    }

    public void Dispose()
    {
        // Слой принадлежит UIView, поэтому его здесь можно не диспоузить вручную
    }

    public override string ToString()
    {
        return $"{GetType()}({_width}x{_height}, Scale {_scale})";
    }
}