using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.Windowing;

namespace someui.CrossPlatformHeaderless;

public sealed class MacHeaderless : NativeHeaderless
{
    private const string LibObjC = "/usr/lib/libobjc.A.dylib";

    // Константы AppKit
    private const nuint NSWindowStyleMaskFullSizeContentView = 1 << 15; // 32768
    private const nint NSWindowTitleVisible = 0;
    private const nint NSWindowTitleHidden = 1;

    private readonly nint _nsWindow;
    private readonly nuint _oldStyle;
    private readonly bool _oldTitlebarTransparent;
    private readonly nint _oldTitleVisibility;

    // Селекторы (кэшируем один раз)
    private static readonly nint SelStyleMask = sel_registerName("styleMask");
    private static readonly nint SelSetStyleMask = sel_registerName("setStyleMask:");
    private static readonly nint SelTitlebarAppearsTransparent = sel_registerName("titlebarAppearsTransparent");
    private static readonly nint SelSetTitlebarAppearsTransparent = sel_registerName("setTitlebarAppearsTransparent:");
    private static readonly nint SelTitleVisibility = sel_registerName("titleVisibility");
    private static readonly nint SelSetTitleVisibility = sel_registerName("setTitleVisibility:");

    public MacHeaderless(IWindow window)
    {
        _nsWindow = window.Native!.Cocoa!.Value;

        _oldStyle = objc_msgSend_nuint(_nsWindow, SelStyleMask);
        _oldTitlebarTransparent = objc_msgSend_bool(_nsWindow, SelTitlebarAppearsTransparent);
        _oldTitleVisibility = objc_msgSend_nint(_nsWindow, SelTitleVisibility);
    }

    public override void Enable()
    {
        objc_msgSend_void_nuint(_nsWindow, SelSetStyleMask, _oldStyle | NSWindowStyleMaskFullSizeContentView);
        objc_msgSend_void_bool(_nsWindow, SelSetTitlebarAppearsTransparent, true);
        objc_msgSend_void_nint(_nsWindow, SelSetTitleVisibility, NSWindowTitleHidden);
    }

    public override void Disable()
    {
        objc_msgSend_void_nuint(_nsWindow, SelSetStyleMask, _oldStyle);
        objc_msgSend_void_bool(_nsWindow, SelSetTitlebarAppearsTransparent, _oldTitlebarTransparent);
        objc_msgSend_void_nint(_nsWindow, SelSetTitleVisibility, _oldTitleVisibility);
    }
    
    // NSWindowButton
    private const nint NSWindowCloseButton = 0;
    private const nint NSWindowZoomButton = 2;

    private static readonly nint SelStandardWindowButton = sel_registerName("standardWindowButton:");
    
    private static readonly nint SelFrame = sel_registerName("frame");
    private static readonly nint SelContentLayoutRect = sel_registerName("contentLayoutRect");
    
    public double GetTitlebarHeight()
    {
        var frame = objc_msgSend_rect(_nsWindow, SelFrame);
        var content = objc_msgSend_rect(_nsWindow, SelContentLayoutRect);
        return frame.Size.Height - content.Size.Height;
    }

    public override Vector2 GetSystemButtonsSize()
    {
        nint closeBtn = objc_msgSend_nint_nint(_nsWindow, SelStandardWindowButton, NSWindowCloseButton);
        nint zoomBtn = objc_msgSend_nint_nint(_nsWindow, SelStandardWindowButton, NSWindowZoomButton);

        if (closeBtn == 0 || zoomBtn == 0)
            return new Vector2(0, (float)GetTitlebarHeight());

        var zoomFrame = objc_msgSend_rect(zoomBtn, SelFrame);
        // Правый край зелёной кнопки (zoom) — это минимальный отступ слева
        double leftPadding = zoomFrame.Origin.X + zoomFrame.Size.Width;

        return new Vector2((float)leftPadding, (float)GetTitlebarHeight());
    }
    
    private static readonly nint SelSharedApplication = sel_registerName("sharedApplication");
    private static readonly nint SelCurrentEvent = sel_registerName("currentEvent");
    private static readonly nint SelPerformWindowDrag = sel_registerName("performWindowDragWithEvent:");
    private static readonly nint SelPerformZoom = sel_registerName("zoom:");
    private static readonly nint ClsNSApplication = objc_getClass("NSApplication");
    
    public override void StartWindowDrag()
    {
        nint nsApp = objc_msgSend_nint(ClsNSApplication, SelSharedApplication);
        nint currentEvent = objc_msgSend_nint(nsApp, SelCurrentEvent);
        if (currentEvent != 0)
        {
            objc_msgSend_void_nint(_nsWindow, SelPerformWindowDrag, currentEvent);
        }
    }

    private CGRect _restoreFrame;
    private bool _isZoomed;

    private static readonly nint SelScreen = sel_registerName("screen");
    private static readonly nint SelVisibleFrame = sel_registerName("visibleFrame");
    private static readonly nint SelSetFrameDisplayAnimate = sel_registerName("setFrame:display:animate:");

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_setFrame(
        nint receiver,
        nint selector,
        CGRect frame,
        [MarshalAs(UnmanagedType.I1)] bool display,
        [MarshalAs(UnmanagedType.I1)] bool animate);

    private static readonly nint SelRespondsToSelector = sel_registerName("respondsToSelector:");
    private static readonly nint SelZoomFill = sel_registerName("_zoomFill:");
    
    private const nint NSWindowMiniaturizeButton = 1;

    private static readonly nint SelSetFrameOrigin = sel_registerName("setFrameOrigin:");
    private static readonly nint SelSuperview = sel_registerName("superview");

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_setPoint(nint receiver, nint selector, CGPoint point);

    /// <summary>
    /// Позиционирует светофоры с кастомным отступом от левого края, центром по высоте хедера и шагом между кнопками.
    /// </summary>
    public void PositionTrafficLights(double leftOffset, double headerHeight, double spacing = 20.0)
    {
        nint closeBtn = objc_msgSend_nint_nint(_nsWindow, SelStandardWindowButton, NSWindowCloseButton);
        nint minBtn = objc_msgSend_nint_nint(_nsWindow, SelStandardWindowButton, NSWindowMiniaturizeButton);
        nint zoomBtn = objc_msgSend_nint_nint(_nsWindow, SelStandardWindowButton, NSWindowZoomButton);

        if (closeBtn == 0 || minBtn == 0 || zoomBtn == 0) return;

        var btnFrame = objc_msgSend_rect(closeBtn, SelFrame);
        // В AppKit координата Y внутри titlebarContainerView идёт снизу вверх (либо подбери под свой контейнер)
        double y = (headerHeight - btnFrame.Size.Height) / 2.0;

        objc_msgSend_setPoint(closeBtn, SelSetFrameOrigin, new CGPoint { X = leftOffset, Y = y });
        objc_msgSend_setPoint(minBtn, SelSetFrameOrigin, new CGPoint { X = leftOffset + spacing, Y = y });
        objc_msgSend_setPoint(zoomBtn, SelSetFrameOrigin, new CGPoint { X = leftOffset + spacing * 2, Y = y });
    }

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool objc_msgSend_bool_nint(nint receiver, nint selector, nint arg);

    public override void HandleHeaderDoubleClick()
    {
        if (objc_msgSend_bool_nint(_nsWindow, SelRespondsToSelector, SelZoomFill))
        {
            objc_msgSend_void_nint(_nsWindow, SelZoomFill, 0);
        }
        else
        {
            objc_msgSend_void_nint(_nsWindow, SelPerformZoom, 0);
        }
    }

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_void(nint receiver, nint selector);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_void_double(nint receiver, nint selector, double value);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_setFrame_display(
        nint receiver,
        nint selector,
        CGRect frame,
        [MarshalAs(UnmanagedType.I1)] bool display);
    
    private static readonly nint ClsNSUserDefaults = objc_getClass("NSUserDefaults");
    private static readonly nint ClsNSString = objc_getClass("NSString");

    private static readonly nint SelStandardUserDefaults = sel_registerName("standardUserDefaults");
    private static readonly nint SelStringForKey = sel_registerName("stringForKey:");
    private static readonly nint SelUTF8String = sel_registerName("UTF8String");
    private static readonly nint SelStringWithUTF8String = sel_registerName("stringWithUTF8String:");
    private static readonly nint SelPerformMiniaturize = sel_registerName("performMiniaturize:");

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern nint objc_msgSend_string(
        nint receiver,
        nint selector,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string utf8);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern nint objc_msgSend_nint_nint_arg(nint receiver, nint selector, nint arg);

    private static string? GetTitlebarDoubleClickAction()
    {
        nint defaults = objc_msgSend_nint(ClsNSUserDefaults, SelStandardUserDefaults);
        nint key = objc_msgSend_string(ClsNSString, SelStringWithUTF8String, "AppleActionOnDoubleClick");
        nint val = objc_msgSend_nint_nint_arg(defaults, SelStringForKey, key);
        if (val == 0) return null;

        nint utf8Ptr = objc_msgSend_nint(val, SelUTF8String);
        return Marshal.PtrToStringUTF8(utf8Ptr);
    }
    
    [DllImport(LibObjC)]
    private static extern nint objc_getClass(string name);

    //[DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    //private static extern nint objc_msgSend_nint_nint_ptr(nint receiver, nint selector, nint arg);

    [DllImport(LibObjC)]
    private static extern nint sel_registerName(string name);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern nuint objc_msgSend_nuint(nint receiver, nint selector);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_void_nuint(nint receiver, nint selector, nuint value);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool objc_msgSend_bool(nint receiver, nint selector);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_void_bool(
        nint receiver,
        nint selector,
        [MarshalAs(UnmanagedType.I1)] bool value);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern nint objc_msgSend_nint(nint receiver, nint selector);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_void_nint(nint receiver, nint selector, nint value);
    
    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern CGRect objc_msgSend_rect(nint receiver, nint selector);

    [DllImport(LibObjC, EntryPoint = "objc_msgSend")]
    private static extern nint objc_msgSend_nint_nint(nint receiver, nint selector, nint arg);
    
    [StructLayout(LayoutKind.Sequential)]
    public struct CGPoint
    {
        public double X;
        public double Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CGSize
    {
        public double Width;
        public double Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CGRect
    {
        public CGPoint Origin;
        public CGSize Size;
    }
}