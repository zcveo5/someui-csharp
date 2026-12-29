using System;
using CoreFoundation;
using Foundation;
using someui.Drawing;
using UIKit;

namespace someui.Backend.iOS;

public sealed class IosWindowingApp : IWindowingApp
{
    public bool IsMobile => true;
    
    internal static IosWindowingApp? Current { get; private set; }

    private Action? _onReady;
    private UIWindow? _uiWindow;
    private MetalSharedContext? _sharedContext;

    public iOSWindowBackend? MainBackend { get; private set; }

    public IosWindowingApp()
    {
        Current = this;
    }

    public void Run(Action onReady)
    {
        _onReady = onReady;
        // Бэкенд сам поднимает цикл UIKit, передавая свои внутренние делегаты
        UIApplication.Main(Array.Empty<string>(), null, typeof(InternalAppDelegate));
    }

    private void OnSceneConnected(UIWindowScene windowScene)
    {
        _uiWindow = new UIWindow(windowScene);
        _sharedContext = new MetalSharedContext();

        // Как только окно UIKit готово — вызываем пользовательский код запуска
        _onReady?.Invoke();
    }

    public WindowBackend Create(WindowOptions options)
    {
        if (_uiWindow is null || _sharedContext is null)
            throw new InvalidOperationException("UIWindow is not ready yet. Create windows inside the Run(onReady) callback.");

        var backend = new iOSWindowBackend(_uiWindow.Bounds, _sharedContext);
        MainBackend = backend;

        _uiWindow.RootViewController = new UIViewController
        {
            View = backend.View
        };
        _uiWindow.MakeKeyAndVisible();

        return backend;
    }

    public void Post(Action action) => CallSoon(action);

    public void CallSoon(Action action)
    {
        DispatchQueue.MainQueue.DispatchAsync(action);
    }

    public void CallAfter(Action action, TimeSpan delay)
    {
        var when = new DispatchTime(DispatchTime.Now, delay);
        DispatchQueue.MainQueue.DispatchAfter(when, action);
    }

    public ISharedContext GetSharedContext() =>
        _sharedContext ?? throw new InvalidOperationException("SharedContext is not initialized yet.");

    public void Log(string message)
    {
        Console.WriteLine($"[someui.iOS] {message}");
    }

    public void Wake()
    {
        MainBackend?.Invalidate();
    }

    public void Quit()
    {
        // На iOS приложения обычно не закрывают сами себя
    }

    // --- Внутренние делегаты UIKit, скрытые от пользователя фреймворка ---

    [Register("SomeUiAppDelegate")]
    private sealed class InternalAppDelegate : UIApplicationDelegate
    {
        public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
            => true;

        public override UISceneConfiguration GetConfiguration(
            UIApplication application,
            UISceneSession connectingSceneSession,
            UISceneConnectionOptions options)
        {
            var config = new UISceneConfiguration("Default Configuration", connectingSceneSession.Role)
            {
                DelegateType = typeof(InternalSceneDelegate)
            };
            return config;
        }
    }

    [Register("SomeUiSceneDelegate")]
    private sealed class InternalSceneDelegate : UIResponder, IUIWindowSceneDelegate
    {
        public UIWindow? Window { get; set; }

        [Export("scene:willConnectToSession:options:")]
        public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
        {
            if (scene is not UIWindowScene windowScene)
                return;

            Current?.OnSceneConnected(windowScene);
            Window = Current?._uiWindow;
        }
    }
}