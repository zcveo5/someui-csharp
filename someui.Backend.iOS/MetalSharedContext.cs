using Metal;
using SkiaSharp;
using someui.Drawing;

namespace someui.Backend.iOS;

public class MetalSharedContext : ISharedContext
{
    #nullable disable
    public GRContext GrContext { get; }
    private GRMtlBackendContext GrMtlBackendContext { get; }
    public IMTLDevice Device { get; }
    public IMTLCommandQueue CommandQueue { get;  }
    #nullable enable
    
    public MetalSharedContext()
    {
        Device = MTLDevice.SystemDefault
                  ?? throw new InvalidOperationException("MTLDevice.SystemDefault returned null");
        CommandQueue = Device.CreateCommandQueue() 
                        ?? throw new InvalidOperationException("MTLDevice.CreateCommandQueue() returned null");
        GrMtlBackendContext = new GRMtlBackendContext {Device = Device, Queue = CommandQueue};

        GrContext = GRContext.CreateMetal(GrMtlBackendContext) ?? throw new InvalidOperationException("GRContext.CreateMetal() returned null");
    }

    public IWindowContext CreateContext(WindowBackend backend)
    {
        if (backend is iOSWindowBackend iosWindowBackend)
            return new MetalWindowContext(iosWindowBackend.View.MetalLayer, this);
        throw new InvalidOperationException($"Expected MacWindowBackend instead of {backend.GetType()}");
    }

    public void Dispose()
    {
        GrContext.AbandonContext(true);
        GrContext.Dispose();
        GrMtlBackendContext.Dispose();
        CommandQueue.Dispose();
        Device.Dispose();
    }
}