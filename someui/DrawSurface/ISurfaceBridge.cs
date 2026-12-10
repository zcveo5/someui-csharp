using System;
using SkiaSharp;

namespace someui.DrawSurface;

public interface ISurfaceBridge
{
    void UpdateSurface(int width, int height);
    SKSurface? GetSurface();
    void Dispose();
    void Flush(Window oldWindow);

    void Frame(Action<SKSurface> render);

    bool IsEachFrameCall();
}