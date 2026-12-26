using System.Runtime.InteropServices;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.Backend.GLFW.CPUBlitters;
using someui.Drawing;

namespace someui.Backend.GLFW;

public sealed unsafe class RasterWindowContext : IWindowContext, IDisposable
{
    private readonly IWindow _window;
    private readonly SKSurfaceProperties _surfaceProperties;

    private SKSurface? _surface;
    private void* _buffer;
    private nuint _bufferCapacity;

    private int _width;
    private int _height;

    public RasterWindowContext(WindowBackend backend, SKSurfaceProperties? surfaceProperties = null)
    {
        _window = (backend as GlfwWindowBackend)?.SilkWindow
                  ?? throw new InvalidOperationException("Expected GlfwWindowBackend");

        _surfaceProperties = surfaceProperties ?? new SKSurfaceProperties(
            SKSurfacePropsFlags.None,
            SKPixelGeometry.Unknown);
    }

    public void Resize(int width, int height, float scaleFactor = 1f)
    {
        if (width <= 0 || height <= 0)
        {
            Console.WriteLine($"RWC RSZZR {_width} {_height}");
            return;
        }
        
        var newWidth = (int)Math.Round(width * scaleFactor);
        var newHeight = (int)Math.Round(height * scaleFactor);

        if (newWidth == _width && newHeight == _height)
        {
            Console.WriteLine($"RWC RSZSM {_width} {_height}");
            return;
        }
        
        _width = newWidth;
        _height = newHeight;

        _surface?.Dispose();
        _surface = null;

        var rowBytes = _width * 4;
        var requiredBytes = (nuint)(rowBytes * _height);

        if (requiredBytes > _bufferCapacity)
        {
            if (_buffer != null)
            {
                NativeMemory.Free(_buffer);
                _buffer = null;
                _bufferCapacity = 0;
            }

            _buffer = NativeMemory.Alloc(requiredBytes);
            _bufferCapacity = requiredBytes;
        }

        var info = new SKImageInfo(_width, _height, SKColorType.Bgra8888, SKAlphaType.Premul);
        _surface = SKSurface.Create(info, (nint)_buffer, rowBytes, _surfaceProperties);
    }

    public void Frame(Action<SKSurface> renderAction)
    {
        if (_surface == null || _buffer == null)
        {
            Console.WriteLine($"RWC FINVCONF {_surface == null} {_buffer == null}");
            return;
        }

        renderAction(_surface);
        _surface.Flush();
        CpuBlitter.Present(_window, (nint)_buffer, _width, _height);
    }

    public void Dispose()
    {
        _surface?.Dispose();
        _surface = null;

        if (_buffer != null)
        {
            NativeMemory.Free(_buffer);
            _buffer = null;
            _bufferCapacity = 0;
        }
    }
}