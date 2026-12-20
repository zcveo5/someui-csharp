using System;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace someui.DrawSurface;

#if MACOS
public class MetalSurfaceBridge : ISurfaceBridge
{
    private SKSurfaceProperties _properties;
    private GRContext _grContext;
    private GRMtlBackendContext _grMtlBackendContext;
    private IntPtr _commandQueue;
    private IntPtr _metalLayer;

    private int _width;
    private int _height;

    // Константы Metal / QuartzCore
    private const nuint MTLPixelFormatBGRA8Unorm = 80;

    [StructLayout(LayoutKind.Sequential)]
    private struct CGSize
    {
        public double Width;
        public double Height;

        public CGSize(double width, double height)
        {
            Width = width;
            Height = height;
        }
    }

    public MetalSurfaceBridge(Window window, SKSurfaceProperties props)
    {
        Create(window.GetWindow().Native!.Cocoa!.Value, props);
    }

    /// <param name="nsWindowHandle">Указатель на NSWindow (из Silk.NET: window.Native!.Cocoa!.Value)</param>
    /// <param name="props">Настройки поверхности Skia</param>
    public MetalSurfaceBridge(IntPtr nsWindowHandle, SKSurfaceProperties props)
    {
        Create(nsWindowHandle, props);
    }
    
    private void Create(IntPtr nsWindowHandle, SKSurfaceProperties props)
    {
        // Обязательно подгружаем QuartzCore, иначе objc_getClass("CAMetalLayer") вернёт IntPtr.Zero
        NativeLibrary.Load("/System/Library/Frameworks/QuartzCore.framework/QuartzCore");

        IntPtr device = MTLCreateSystemDefaultDevice();
        if (device == IntPtr.Zero)
            throw new InvalidOperationException("MTLCreateSystemDefaultDevice returned null");

        _commandQueue = objc_msgSend(device, sel_registerName("newCommandQueue"));

        // 1. Создаём CAMetalLayer и настраиваем его
        IntPtr metalLayerClass = objc_getClass("CAMetalLayer");
        _metalLayer = objc_msgSend(metalLayerClass, sel_registerName("layer"));
        objc_msgSend_IntPtr(_metalLayer, sel_registerName("setDevice:"), device);
        objc_msgSend_nuint(_metalLayer, sel_registerName("setPixelFormat:"), MTLPixelFormatBGRA8Unorm);
        objc_msgSend_bool(_metalLayer, sel_registerName("setFramebufferOnly:"), false); // Skia иногда читает из target (например, при блендинге)

// Не растягиваем старый кадр при ресайзе, пустую зону заливаем цветом
        IntPtr gravity = objc_msgSend_string(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), "topLeft");
        objc_msgSend_IntPtr(_metalLayer, sel_registerName("setContentsGravity:"), gravity);

        IntPtr nsColor = objc_msgSend(objc_getClass("NSColor"), sel_registerName("blackColor")); // или "whiteColor"
        IntPtr cgColor = objc_msgSend(nsColor, sel_registerName("CGColor"));
        objc_msgSend_IntPtr(_metalLayer, sel_registerName("setBackgroundColor:"), cgColor);

// 2. Вешаем слой на contentView окна NSWindow
        IntPtr contentView = objc_msgSend(nsWindowHandle, sel_registerName("contentView"));
        objc_msgSend_bool(contentView, sel_registerName("setWantsLayer:"), true);
        objc_msgSend_IntPtr(contentView, sel_registerName("setLayer:"), _metalLayer);
        objc_msgSend_nuint(contentView, sel_registerName("setLayerContentsPlacement:"), 1); // NSViewLayerContentsPlacementTopLeft

// Цвет фона самого окна (на случай, если рамка обгонит слой при быстром ресайзе)
        objc_msgSend_IntPtr(nsWindowHandle, sel_registerName("setBackgroundColor:"), nsColor);

        // 3. Инициализируем Skia GRContext поверх Metal
        _properties = props;
        _grMtlBackendContext = new GRMtlBackendContext
        {
            DeviceHandle = device,
            QueueHandle = _commandQueue
        };

        _grContext = GRContext.CreateMetal(_grMtlBackendContext)
            ?? throw new InvalidOperationException("GRContext.CreateMetal returned null");
    }

    public void Dispose()
    {
        _grContext.AbandonContext(true);
        _grContext.Dispose();
        _grMtlBackendContext.Dispose();
    }

    public SKSurface? GetSurface() => null;
    public GRContext GetContext() => _grContext;

    public void UpdateSurface(int width, int height)
    {
        if (width <= 0 || height <= 0) return;

        _width = width;
        _height = height;

        // [metalLayer setDrawableSize: CGSizeMake(width, height)]
        objc_msgSend_CGSize(
            _metalLayer,
            sel_registerName("setDrawableSize:"),
            new CGSize(width, height)
        );
    }

    public void Flush(Window window)
    {
        // В Metal весь флаш и present происходят в конце Frame()
    }

    public void Frame(Action<SKSurface> render)
    {
        if (_width <= 0 || _height <= 0) return;

        IntPtr pool = objc_msgSend(objc_getClass("NSAutoreleasePool"), sel_registerName("new"));

        try
        {
            IntPtr drawable = objc_msgSend(_metalLayer, sel_registerName("nextDrawable"));
            if (drawable == IntPtr.Zero) return;

            IntPtr texture = objc_msgSend(drawable, sel_registerName("texture"));

            var textureInfo = new GRMtlTextureInfo(texture);
            using var renderTarget = new GRBackendRenderTarget(_width, _height, textureInfo);

            using var surface = SKSurface.Create(
                _grContext,
                renderTarget,
                GRSurfaceOrigin.TopLeft,
                SKColorType.Bgra8888,
                _properties
            );

            if (surface == null) return;

            render(surface);

            surface.Flush();
            _grContext.Flush();

            IntPtr commandBuffer = objc_msgSend(_commandQueue, sel_registerName("commandBuffer"));
            objc_msgSend_IntPtr(commandBuffer, sel_registerName("presentDrawable:"), drawable);
            objc_msgSend(commandBuffer, sel_registerName("commit"));
        }
        finally
        {
            objc_msgSend(pool, sel_registerName("drain"));
        }
    }

    public bool IsEachFrameCall() => true;
    public bool IsGPU() => true;

    // --- P/Invoke биндинги ---

    [DllImport("/System/Library/Frameworks/Metal.framework/Metal")]
    private static extern IntPtr MTLCreateSystemDefaultDevice();

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_getClass", CharSet = CharSet.Ansi)]
    private static extern IntPtr objc_getClass(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "sel_registerName", CharSet = CharSet.Ansi)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_bool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool arg1);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_nuint(IntPtr receiver, IntPtr selector, nuint arg1);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_CGSize(IntPtr receiver, IntPtr selector, CGSize arg1);
    
    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr objc_msgSend_string(
        IntPtr receiver,
        IntPtr selector,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string utf8);
}
#else
public class MetalSurfaceBridge(Window window, SKSurfaceProperties p) : RasterSurfaceBridge(p);
#endif