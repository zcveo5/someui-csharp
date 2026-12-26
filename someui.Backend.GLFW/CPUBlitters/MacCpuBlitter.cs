using System;
using System.Runtime.InteropServices;
using Silk.NET.Windowing;

namespace someui.Backend.GLFW.CPUBlitters;

public static class MacCpuBlitter
{
    private const string ObjCLib = "/usr/lib/libobjc.A.dylib";
    private const string CGLib = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    // Селекторы Objective-C
    private static readonly IntPtr SelContentView = sel_registerName("contentView");
    private static readonly IntPtr SelSetWantsLayer = sel_registerName("setWantsLayer:");
    private static readonly IntPtr SelLayer = sel_registerName("layer");
    private static readonly IntPtr SelSetContents = sel_registerName("setContents:");

    private static readonly IntPtr ColorSpace = CGColorSpaceCreateDeviceRGB();

    // kCGBitmapByteOrder32Little (2 << 12) | kCGImageAlphaPremultipliedFirst (2) -> BGRA8888 Premul
    private const uint BitmapInfoBgra8888 = (2u << 12) | 2u;

    public static void Present(IWindow window, IntPtr pixelBuffer, int width, int height)
    {
        if (window.Native?.Cocoa is not IntPtr nsWindow || nsWindow == IntPtr.Zero)
        {
            Console.WriteLine($"[MCBWarn] Invalid present call 1 {window.Native?.Cocoa}");
            return;
        }

        // 1. Получаем contentView у NSWindow и включаем layer-backed режим
        IntPtr contentView = objc_msgSend_IntPtr(nsWindow, SelContentView);
        objc_msgSend_Void_Bool(contentView, SelSetWantsLayer, true);
        IntPtr layer = objc_msgSend_IntPtr(contentView, SelLayer);

        if (layer == IntPtr.Zero)
        {
            Console.WriteLine($"[MCBWarn] Invalid present call 2 {layer}");
        };

        // 2. Оборачиваем указатель Skia в CGDataProvider -> CGImage
        int rowBytes = width * 4;
        IntPtr dataSize = (IntPtr)(rowBytes * height);

        IntPtr provider = CGDataProviderCreateWithData(IntPtr.Zero, pixelBuffer, dataSize, IntPtr.Zero);
        IntPtr cgImage = CGImageCreate(
            (IntPtr)width,
            (IntPtr)height,
            (IntPtr)8,          // bitsPerComponent
            (IntPtr)32,         // bitsPerPixel
            (IntPtr)rowBytes,   // bytesPerRow
            ColorSpace,
            BitmapInfoBgra8888,
            provider,
            IntPtr.Zero,        // decode
            false,              // shouldInterpolate
            0                   // kCGRenderingIntentDefault
        );

        // 3. Передаём CGImage напрямую в CALayer.contents
        objc_msgSend_Void_IntPtr(layer, SelSetContents, cgImage);

        // 4. Освобождаем CoreFoundation-объекты (CALayer уже сделал retain для cgImage)
        CGImageRelease(cgImage);
        CGDataProviderRelease(provider);
    }

    #region P/Invoke

    [DllImport(ObjCLib)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern IntPtr objc_msgSend_IntPtr(IntPtr receiver, IntPtr selector);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_Bool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool arg);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg);

    [DllImport(CGLib)]
    private static extern IntPtr CGColorSpaceCreateDeviceRGB();

    [DllImport(CGLib)]
    private static extern IntPtr CGDataProviderCreateWithData(IntPtr info, IntPtr data, IntPtr size, IntPtr releaseData);

    [DllImport(CGLib)]
    private static extern void CGDataProviderRelease(IntPtr provider);

    [DllImport(CGLib)]
    private static extern IntPtr CGImageCreate(
        IntPtr width, IntPtr height, IntPtr bitsPerComponent, IntPtr bitsPerPixel,
        IntPtr bytesPerRow, IntPtr space, uint bitmapInfo, IntPtr provider,
        IntPtr decode, [MarshalAs(UnmanagedType.I1)] bool shouldInterpolate, int intent);

    [DllImport(CGLib)]
    private static extern void CGImageRelease(IntPtr image);

    #endregion
}
