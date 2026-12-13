using System;
using System.Runtime.InteropServices;
using SkiaSharp;
using someui.CPUBlitters;

namespace someui.DrawSurface;

public sealed unsafe class RasterSurfaceBridge : ISurfaceBridge
{
    private SKSurface? _surface;
    private readonly SKSurfaceProperties _surfaceProperties;
    private void* _buffer;
    private nuint _bufferCapacity;

    private int _width;
    private int _height;

    public RasterSurfaceBridge(SKSurfaceProperties surfaceProperties)
    {
        _surfaceProperties = surfaceProperties;
    }

    public GRContext? GetContext() => null;

    public SKSurface? GetSurface() => _surface;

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

    public void UpdateSurface(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        if (width == _width && height == _height && _surface != null)
            return;

        _width = width;
        _height = height;

        // 1. Сначала убиваем SKSurface, пока память под ним ещё жива
        _surface?.Dispose();
        _surface = null;

        var rowBytes = width * 4;
        var requiredBytes = (nuint)(rowBytes * height);

        // 2. Переаллоцируем только если новый кадр не влезает в текущий буфер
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

        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        _surface = SKSurface.Create(info, (nint)_buffer, rowBytes, _surfaceProperties);
    }

    public void Flush(Window oldWindow)
    {
        if (_surface == null || _buffer == null)
            return;

        _surface.Flush();
        CpuBlitter.Present(oldWindow, (nint)_buffer, _width, _height);
    }

    public bool IsEachFrameCall() => false;
    public bool IsGPU() => false;
    public void Frame(Action<SKSurface> render) {}
}