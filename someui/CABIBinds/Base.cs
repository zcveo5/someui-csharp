using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace someui.CABIBinds;


public static class NativeHandles
{
    public static string ReadString(IntPtr strPtr)
    {
        if (strPtr == IntPtr.Zero) return "";
        return Marshal.PtrToStringUTF8(strPtr) ?? "";
    }

    public static IntPtr GetStringPtr(string str)
    {
        return Marshal.StringToCoTaskMemUTF8(str);
    }
    
    [UnmanagedCallersOnly(EntryPoint = "someui_free_string", CallConvs = [typeof(CallConvCdecl)])]
    public static void FreeString(IntPtr ptr)
    {
        if (ptr != IntPtr.Zero)
            Marshal.FreeCoTaskMem(ptr);
    }
    
    public static IntPtr AllocHandle(object? obj)
    {
        if (obj is null) return IntPtr.Zero;
        return GCHandle.ToIntPtr(GCHandle.Alloc(obj));
    }

    public static bool TryGet<T>(IntPtr ptr, out T? value) where T : class
    {
        value = null;
        if (ptr == IntPtr.Zero) return false;

        var handle = GCHandle.FromIntPtr(ptr);
        if (!handle.IsAllocated) return false;

        if (handle.Target is T typed)
        {
            value = typed;
            return true;
        }
        return false;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)], EntryPoint = "someui_free_handle")]
    public static void FreeHandle(IntPtr ptr)
    {
        if (ptr == IntPtr.Zero) return;

        var handle = GCHandle.FromIntPtr(ptr);
        if (handle.IsAllocated)
            handle.Free();
    }
}