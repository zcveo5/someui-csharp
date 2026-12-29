using System.Collections.Concurrent;
using someui.Drawing;

namespace someui.Backend.GLFW;

public class GlfwWindowingApp : IWindowingApp
{
    public bool IsMobile => false;

    private readonly List<GlfwWindowBackend> _windowBackends = [];
    public GlfwWindowBackend? RootBackend { get; private set; }
    private readonly RasterSharedContext _sharedContext = new();

    private readonly ConcurrentQueue<Action> _queue = new();
    private readonly AutoResetEvent _wakeSignal = new(false);
    private readonly AutoResetEvent _timerSignal = new(false);

    private readonly Lock _deadlineLock = new();
    private readonly Dictionary<int, (Action Action, DateTime Deadline)> _deadlines = new();
    private int _deadlineId;
    private DateTime? _nextDeadline;

    private Thread? _wakeThread;
    private volatile bool _running;

    private UInt64 _frame;

    public bool ExitWhenEmpty { get; set; } = true;

    public ISharedContext GetSharedContext() => _sharedContext;

    public void RegisterWindow(GlfwWindowBackend backend)
    {
        RootBackend ??= backend;
        _windowBackends.Add(backend);
    }

    public void UnregisterWindow(GlfwWindowBackend backend)
    {
        _windowBackends.Remove(backend);
        if (RootBackend == backend)
            RootBackend = _windowBackends.Count > 0 ? _windowBackends[0] : null;
    }

    public void Post(Action action)
    {
        _queue.Enqueue(action);
        Wake();
    }

    public void CallAfter(Action action, TimeSpan after)
    {
        var deadline = DateTime.UtcNow + after;
        
        lock (_deadlineLock)
        {
            _deadlines[_deadlineId++] = (action, deadline);
            if (_nextDeadline == null || deadline < _nextDeadline)
            {
                _nextDeadline = deadline;
                _timerSignal.Set();
            }
        }
        Wake();
    }

    public void CallSoon(Action action) => Post(action);

    public void Wake()
    {
        _wakeSignal.Set();
        RootBackend?.SilkWindow.ContinueEvents();
    }

    public WindowBackend Create(WindowOptions windowOptions)
    {
        return new GlfwWindowBackend(this, windowOptions);
    }

    public void Quit()
    {
        _running = false;
        _timerSignal.Set();
        Wake();
    }

    public void Run(Action ready)
    {
        _running = true;

        _wakeThread = new Thread(WakeThreadFunc)
        {
            IsBackground = true,
            Name = "GlfwWindowingApp.WakeTimer"
        };
        _wakeThread.Start();

        try
        {
            ready();

            if (RootBackend != null)
                RootBackend.SilkWindow.IsEventDriven = true;

            // В Run():
            while (_running)
            {
                while (_queue.TryDequeue(out var action))
                    action();

                ProcessDeadlines();

                if (_windowBackends.Count == 0)
                {
                    if (ExitWhenEmpty) break;
                    _wakeSignal.WaitOne();
                    continue;
                }

                // 1. Сначала только собираем события ОС
                bool hasWork = !_queue.IsEmpty || _windowBackends.Any(w => w.IsDirty || w.IsAnimationRunning);
                for (var i = _windowBackends.Count - 1; i >= 0; i--)
                    _windowBackends[i].PollEventsOnly(_windowBackends[i] == RootBackend && !hasWork);

                // 2. Разгребаем всё, что накидали обработчики событий (MouseUp -> Enabled = true -> PostInvalidated)
                while (_queue.TryDequeue(out var action))
                    action();
                
                for (var i = _windowBackends.Count - 1; i >= 0; i--)
                {
                    if (_windowBackends[i].SilkWindow.IsClosing)
                        _windowBackends[i].Dispose();
                }

                // 3. Рисуем уже с актуальным _renderCommands
                for (var i = _windowBackends.Count - 1; i >= 0; i--)
                    _windowBackends[i].RenderIfNeeded();

                _frame++;
            }
        }
        finally
        {
            _running = false;
            _timerSignal.Set();
        }
    }

    private void ProcessDeadlines()
    {
        List<Action>? toRun = null;
        DateTime? nearest = null;
        var now = DateTime.UtcNow;

        lock (_deadlineLock)
        {
            List<int>? toRemove = null;
            foreach (var (id, (action, deadline)) in _deadlines)
            {
                if (deadline <= now)
                {
                    (toRun ??= []).Add(action);
                    (toRemove ??= []).Add(id);
                }
                else if (nearest == null || deadline < nearest)
                {
                    nearest = deadline;
                }
            }

            if (toRemove != null)
            {
                foreach (var id in toRemove)
                    _deadlines.Remove(id);
            }

            _nextDeadline = nearest;
        }

        if (toRun != null)
        {
            foreach (var action in toRun)
                action();
        }

        _timerSignal.Set();
    }

    private void WakeThreadFunc()
    {
        while (_running)
        {
            int timeoutMs;
            lock (_deadlineLock)
            {
                if (_nextDeadline == null)
                {
                    timeoutMs = Timeout.Infinite;
                }
                else
                {
                    var remaining = (_nextDeadline.Value - DateTime.UtcNow).TotalMilliseconds;
                    timeoutMs = remaining <= 0 ? 0 : (int)Math.Ceiling(remaining);
                }
            }

            if (timeoutMs == 0)
            {
                Wake();
                _timerSignal.WaitOne();
                continue;
            }

            var signaled = _timerSignal.WaitOne(timeoutMs);
            if (!_running) break;

            if (!signaled)
                Wake();
        }
    }

    public void Log(string log)
    {
        Console.WriteLine($"app f{_frame}: {log}");
    }
}