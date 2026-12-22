using System;
using SkiaSharp;

namespace someui.DrawSurface;

public interface ISurfaceBridge
{
    void UpdateSurface(int width, int height);
    SKSurface? GetSurface();
    GRContext? GetContext();
    void Dispose();
    void Flush(SilkWindow oldWindow);
    void Frame(Action<SKSurface> render);
    bool IsEachFrameCall();
    bool IsGPU();
}