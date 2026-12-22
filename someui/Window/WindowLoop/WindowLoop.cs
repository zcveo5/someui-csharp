using System.Collections.Concurrent;

namespace someui;

public static class WindowLoop
{
    public static readonly List<SilkWindow> Windows = new();

    private static readonly ConcurrentQueue<Action> _queue = new();
    private static readonly AutoResetEvent _wakeSignal = new(false);
    private static readonly AutoResetEvent _timerSignal = new(false);

    private static readonly Lock _deadlineLock = new();
    private static readonly Dictionary<int, (Action Action, DateTime Deadline)> _deadlines = new();
    private static int _deadlineId;
    private static DateTime? _nextDeadline;

    private static Thread? _wakeThread;
    private static volatile bool _running;

    public static bool ExitWhenEmpty { get; set; } = true;

    public static void Post(Action action)
    {
        _queue.Enqueue(action);
        Wake();
    }

    public static void CallAt(Action action, DateTime deadline)
    {
        lock (_deadlineLock)
        {
            _deadlines[_deadlineId++] = (action, deadline);
            if (_nextDeadline == null || deadline < _nextDeadline)
            {
                _nextDeadline = deadline;
                _timerSignal.Set(); // будим таймер-поток, чтобы он пересчитал сон
            }
        }
        Wake();
    }

    public static void CallAfter(Action action, float afterSec) =>
        CallAt(action, DateTime.UtcNow.AddSeconds(afterSec));

    public static void CallSoon(Action action) =>
        CallAt(action, DateTime.MinValue);

    public static void Wake()
    {
        _wakeSignal.Set();
        if (Windows.Count > 0)
            Windows[0].GetWindow().ContinueEvents();
    }

    public static void Stop()
    {
        _running = false;
        _timerSignal.Set();
        Wake();
    }

    public static void Run()
    {
        _running = true;

        _wakeThread = new Thread(WakeThreadFunc)
        {
            IsBackground = true,
            Name = "WindowLoop.WakeTimer"
        };
        _wakeThread.Start();

        try
        {
            while (_running)
            {
                // 1. Очередь от uiserver / async-await
                while (_queue.TryDequeue(out var action))
                    action();

                // 2. Дедлайны (CallSoon / CallAfter / CallAt)
                ProcessDeadlines();

                // 3. Если окон нет — главный поток спит с 0% CPU до Post/CallAt/Stop
                if (Windows.Count == 0)
                {
                    if (ExitWhenEmpty) break;
                    _wakeSignal.WaitOne();
                    continue;
                }
                
                //Console.WriteLine($"[{string.Join(", ", Windows)}]");

                // 4. Крутим живые окна (если IsEventDriven = true, RunOnce сам спит в DoEvents)
                for (var i = Windows.Count - 1; i >= 0; i--)
                {
                    if (!Windows[i].RunOnce())
                        Windows.RemoveAt(i);
                }
            }
        }
        finally
        {
            _running = false;
            _timerSignal.Set();
        }
    }

    private static void ProcessDeadlines()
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
                    (toRun ??= new()).Add(action);
                    (toRemove ??= new()).Add(id);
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

        // Обновляем сон таймер-потока
        _timerSignal.Set();
    }

    private static void WakeThreadFunc()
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
                _timerSignal.WaitOne(); // ждём, пока главный поток обработает дедлайн и обновит _nextDeadline
                continue;
            }

            // Спим с 0% CPU ровно timeoutMs или пока не дёрнут _timerSignal
            var signaled = _timerSignal.WaitOne(timeoutMs);
            if (!_running) break;

            // Если проснулись именно по таймауту (а не от нового CallAt) — будим главный поток
            if (!signaled)
                Wake();
        }
    }
}