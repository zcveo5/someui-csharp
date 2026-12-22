using System;
using SharpGen.Runtime;
using SkiaSharp;
using Vortice.Direct3D;
using Vortice.Direct3D12;
using Vortice.DXGI;

namespace someui.DrawSurface;

public class Direct3D12SurfaceBridge : ISurfaceBridge
{
    private const int BufferCount = 2;
    private const Format SwapChainFormat = Format.R8G8B8A8_UNorm;

    private readonly SKSurfaceProperties _surfaceProps;
    private readonly IDXGIFactory4 _factory;
    private readonly IDXGIAdapter1 _adapter;
    private readonly ID3D12Device _device;
    private readonly ID3D12CommandQueue _commandQueue;
    private readonly IDXGISwapChain3 _swapChain;
    private readonly ID3D12Fence _fence;
    private readonly ulong[] _fenceValues = new ulong[BufferCount];
    private readonly ID3D12Resource[] _backBuffers = new ID3D12Resource[BufferCount];
    private readonly GRContext _grContext;

    private ulong _nextFenceValue = 1;
    private int _width;
    private int _height;
    private bool _disposed;

    public Direct3D12SurfaceBridge(IntPtr hwnd, int width, int height, SKSurfaceProperties surfaceProps)
    {
        if (hwnd == IntPtr.Zero)
            throw new ArgumentException("HWND не может быть пустым.", nameof(hwnd));

        _surfaceProps = surfaceProps;
        _width = Math.Max(1, width);
        _height = Math.Max(1, height);
        
        _factory = DXGI.CreateDXGIFactory1<IDXGIFactory4>();
        _adapter = GetHardwareAdapter(_factory);
        
        D3D12.D3D12CreateDevice(_adapter, FeatureLevel.Level_11_0, out ID3D12Device? device).CheckError();
        _device = device ?? throw new InvalidOperationException("Не удалось создать ID3D12Device.");

        var queueDesc = new CommandQueueDescription(CommandListType.Direct);
        _commandQueue = _device.CreateCommandQueue(queueDesc);
        
        var swapChainDesc = new SwapChainDescription1
        {
            Width = (uint)_width,
            Height = (uint)_height,
            Format = SwapChainFormat,
            Stereo = false,
            SampleDescription = new SampleDescription(1, 0),
            BufferUsage = Usage.RenderTargetOutput,
            BufferCount = BufferCount,
            Scaling = Scaling.Stretch,
            SwapEffect = SwapEffect.FlipDiscard,
            AlphaMode = AlphaMode.Ignore,
            Flags = SwapChainFlags.None
        };

        using var swapChain1 = _factory.CreateSwapChainForHwnd(_commandQueue, hwnd, swapChainDesc);
        _factory.MakeWindowAssociation(hwnd, WindowAssociationFlags.IgnoreAltEnter);
        _swapChain = swapChain1.QueryInterface<IDXGISwapChain3>();
        
        _fence = _device.CreateFence(0);

        AcquireBackBuffers();
        
        var backendContext = new GRD3DBackendContext
        {
            Adapter = _adapter.NativePointer,
            Device = _device.NativePointer,
            Queue = _commandQueue.NativePointer
        };

        _grContext = GRContext.CreateDirect3D(backendContext)
            ?? throw new InvalidOperationException("GRContext.CreateDirect3D вернул null.");
    }
    
    public Direct3D12SurfaceBridge(SilkWindow window, SKSurfaceProperties surfaceProps)
        : this(
            window.GetWindow().Native!.Win32!.Value.Hwnd,
            window.GetWindow().FramebufferSize.X,
            window.GetWindow().FramebufferSize.Y,
            surfaceProps)
    {
    }

    public GRContext? GetContext() => _grContext;
    public SKSurface? GetSurface() => null;
    public bool IsEachFrameCall() => true;
    public bool IsGPU() => true;

    public void UpdateSurface(int width, int height)
    {
        if (_disposed || width <= 0 || height <= 0)
            return;

        if (width == _width && height == _height && _backBuffers[0] != null)
            return;

        _width = width;
        _height = height;

        WaitForGpu();
        
        _grContext.Flush();
        _grContext.Submit(true);

        ReleaseBackBuffers();

        _swapChain.ResizeBuffers(
            BufferCount,
            (uint)_width,
            (uint)_height,
            Format.Unknown,
            SwapChainFlags.None
        ).CheckError();

        AcquireBackBuffers();
    }

    public void Frame(Action<SKSurface> render)
    {
        if (_disposed || _width <= 0 || _height <= 0)
            return;

        int bufferIndex = (int)_swapChain.CurrentBackBufferIndex;
        
        WaitForFenceValue(_fenceValues[bufferIndex]);

        var backBuffer = _backBuffers[bufferIndex];
        
        var resourceInfo = new GRD3DTextureResourceInfo
        {
            Resource = backBuffer.NativePointer,
            ResourceState = (uint)ResourceStates.Common,
            Format = (uint)SwapChainFormat,
            SampleCount = 1,
            LevelCount = 1,
            SampleQualityPattern = 0,
            Protected = false
        };

        using var renderTarget = new GRBackendRenderTarget(_width, _height, resourceInfo);
        using var surface = SKSurface.Create(
            _grContext,
            renderTarget,
            GRSurfaceOrigin.TopLeft,
            SKColorType.Rgba8888,
            SKColorSpace.CreateSrgb(),
            _surfaceProps
        );

        if (surface == null)
            return;

        render(surface);

        surface.Flush();
        _grContext.Flush();
        _grContext.Submit(false);

        _swapChain.Present(1, PresentFlags.None).CheckError();

        ulong fenceToSignal = _nextFenceValue++;
        _commandQueue.Signal(_fence, fenceToSignal).CheckError();
        _fenceValues[bufferIndex] = fenceToSignal;
        
        resourceInfo.Dispose();
    }

    public void Flush(SilkWindow oldWindow)
    { }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        WaitForGpu();
        ReleaseBackBuffers();

        _grContext.AbandonContext(true);
        _grContext.Dispose();

        _fence.Dispose();
        _swapChain.Dispose();
        _commandQueue.Dispose();
        _device.Dispose();
        _adapter.Dispose();
        _factory.Dispose();
    }

    private void AcquireBackBuffers()
    {
        for (int i = 0; i < BufferCount; i++)
        {
            _backBuffers[i] = _swapChain.GetBuffer<ID3D12Resource>((uint)i);
        }
    }

    private void ReleaseBackBuffers()
    {
        for (int i = 0; i < BufferCount; i++)
        {
            _backBuffers[i]?.Dispose();
            _backBuffers[i] = null!;
        }
    }

    private void WaitForFenceValue(ulong targetValue)
    {
        if (targetValue == 0 || _fence.CompletedValue >= targetValue)
            return;

        using var eventHandle = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset);
        _fence.SetEventOnCompletion(targetValue, eventHandle.SafeWaitHandle.DangerousGetHandle()).CheckError();
        eventHandle.WaitOne();
    }

    private void WaitForGpu()
    {
        ulong fenceToSignal = _nextFenceValue++;
        _commandQueue.Signal(_fence, fenceToSignal).CheckError();
        WaitForFenceValue(fenceToSignal);
    }

    private static IDXGIAdapter1 GetHardwareAdapter(IDXGIFactory4 factory)
    {
        for (uint i = 0; factory.EnumAdapters1(i, out IDXGIAdapter1? adapter).Success; i++)
        {
            if (adapter == null)
                continue;

            var desc = adapter.Description1;
            if ((desc.Flags & AdapterFlags.Software) != 0)
            {
                adapter.Dispose();
                continue;
            }

            if (D3D12.D3D12CreateDevice(adapter, FeatureLevel.Level_11_0, out ID3D12Device? testDevice).Success)
            {
                testDevice?.Dispose();
                return adapter;
            }

            adapter.Dispose();
        }

        throw new InvalidOperationException("Не найден подходящий адаптер с поддержкой Direct3D 12.");
    }
}