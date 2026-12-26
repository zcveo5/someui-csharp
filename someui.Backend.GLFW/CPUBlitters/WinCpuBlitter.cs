using System;
using System.Runtime.InteropServices;
using Silk.NET.Windowing;

namespace someui.Backend.GLFW.CPUBlitters;

public static class WinCpuBlitter
{
    public static void Present(IWindow window, IntPtr pixelBuffer, int width, int height)
    {
        if (window.Native?.Win32 is not { Hwnd: var hwnd } || hwnd == IntPtr.Zero)
            return;

        IntPtr hdc = GetDC(hwnd);
        if (hdc == IntPtr.Zero) return;

        try
        {
            var bmi = new BITMAPINFO
            {
                biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
                biWidth = width,
                biHeight = -height, // Отрицательная высота = направление сверху вниз, как в Skia
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0 // BI_RGB (соответствует BGRA8888)
            };

            SetDIBitsToDevice(
                hdc,
                0, 0,
                (uint)width, (uint)height,
                0, 0,
                0, (uint)height,
                pixelBuffer,
                ref bmi,
                0 // DIB_RGB_COLORS
            );
        }
        finally
        {
            ReleaseDC(hwnd, hdc);
        }
    }

    #region Win32 P/Invoke

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFO
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
        public uint bmiColors;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern int SetDIBitsToDevice(
        IntPtr hdc,
        int xDest, int yDest,
        uint w, uint h,
        int xSrc, int ySrc,
        uint startScan, uint cLines,
        IntPtr lpvBits,
        ref BITMAPINFO lpbmi,
        uint colorUse);

    #endregion
}
