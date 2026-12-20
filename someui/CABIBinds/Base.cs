using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace someui.CABIBinds;


public static class NativeHandles
{
    private static readonly ConcurrentQueue<string> _errors = new();
    private static readonly ConditionalWeakTable<object, HandleEntry> _table = new();
    
    private sealed class HandleEntry(IntPtr ptr)
    {
        public IntPtr Ptr { get; } = ptr;
    }
    
    public static IntPtr GetOrAllocHandle(object? obj)
    {
        if (obj is null) return IntPtr.Zero;

        return _table.GetValue(obj, static o =>
        {
            var ptr = GCHandle.ToIntPtr(GCHandle.Alloc(o));
            return new HandleEntry(ptr);
        }).Ptr;
    }

    public static void PushError(string error) => _errors.Enqueue(error);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)], EntryPoint = "someui_fetch_error")]
    public static IntPtr FetchError()
    {
        return _errors.TryDequeue(out var err) ? GetStringPtr(err) : IntPtr.Zero;
    }
    
    public static string ReadString(IntPtr strPtr)
    {
        if (strPtr == IntPtr.Zero) return "";
        return Marshal.PtrToStringUTF8(strPtr) ?? "";
    }

    public static IntPtr GetStringPtr(string str)
    {
        return Marshal.StringToCoTaskMemUTF8(str);
    }
    
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)], EntryPoint = "someui_free_string")]
    public static void FreeString(IntPtr ptr)
    {
        if (ptr != IntPtr.Zero)
            Marshal.FreeCoTaskMem(ptr);
    }
    
    public static IntPtr AllocHandle(object? obj)
    {
        return GetOrAllocHandle(obj);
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