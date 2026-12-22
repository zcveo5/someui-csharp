using System;
using SkiaSharp;

namespace someui.DrawSurface;

public class OpenGlSurfaceBridge: ISurfaceBridge
{
    private GRGlInterface _grGlInterface;
    private GRContext _grContext;
    private SKSurfaceProperties _surfaceProps;
    private SKSurface? _surface;
    
    public OpenGlSurfaceBridge(SKSurfaceProperties surfaceProps)
    {
        _surfaceProps = surfaceProps;
        _grGlInterface = GRGlInterface.Create();
        _grContext = GRContext.CreateGl(_grGlInterface);
        if (_grContext == null) throw new InvalidOperationException($"GRContext.CreateGl returned null");
    }
    
    public GRContext GetContext() => _grContext;

    public void Dispose()
    {
        _surface?.Dispose();
        _grContext.AbandonContext(true);
        _grGlInterface.Dispose();
    }
    
    public SKSurface? GetSurface() {
        return _surface;
    }

    public void UpdateSurface(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        var framebufferInfo = new GRGlFramebufferInfo(
            fboId: 0,
            format: SKColorType.Rgba8888.ToGlSizedFormat()
        );

        using var renderTarget = new GRBackendRenderTarget(
            width, height, 0, 8, framebufferInfo
        );

        var newSurface = SKSurface.Create(
            _grContext,
            renderTarget,
            GRSurfaceOrigin.BottomLeft,
            SKColorType.Rgba8888,
            _surfaceProps
        );

        if (newSurface == null)
            return;

        _surface?.Dispose();
        _surface = newSurface;
    }

    public void Flush(SilkWindow window)
    {
        _surface?.Flush();
        _grContext.Submit(true);
    }
    
    public bool IsEachFrameCall() => false;
    public bool IsGPU() => true;
    public void Frame(Action<SKSurface> render) {}
}