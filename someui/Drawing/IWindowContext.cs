using SkiaSharp;

namespace someui.Drawing;

public interface IWindowContext : IDisposable
{
    void Resize(int width, int height, float scaleFactor = 1f);
    void Frame(Action<SKSurface> renderAction);
}