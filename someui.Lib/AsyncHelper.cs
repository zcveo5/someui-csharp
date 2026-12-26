namespace someui.Lib;

public class AsyncHelper(IWindowingApp app)
{
    public Task<T> MakeUiCall<T>(Func<T> func)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        app.Post(() =>
        {
            try
            {
                tcs.TrySetResult(func());
            }
            catch (Exception exception)
            {
                tcs.TrySetException(exception);
            }
        });

        return tcs.Task;
    }

    public Task MakeUiCall(Action action)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        app.Post(() =>
        {
            try
            {
                action();
                tcs.TrySetResult();
            }
            catch (Exception exception)
            {
                tcs.TrySetException(exception);
            }
        });

        return tcs.Task;
    }
}