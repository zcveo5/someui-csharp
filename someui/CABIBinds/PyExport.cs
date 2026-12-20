#nullable enable
using System;

namespace someui.CABIBinds
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public sealed class PyExportAttribute(string? entryPoint = null) : Attribute
    {
        public string? EntryPoint { get; } = entryPoint;
    }

    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Method)]
    public sealed class PyStrAttribute : Attribute
    {
    }
}
