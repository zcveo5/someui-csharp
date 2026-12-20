using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace someui.Sandbox;

public record UiCommand(string Cmd, string? Title = null, int Width = 600, int Height = 400);
public record UiResponse(bool Ok, string? Data = null, string? Error = null);

// Этот контекст заставит компилятор сгенерировать быстрый AOT-совместимый парсер
[JsonSerializable(typeof(UiCommand))]
[JsonSerializable(typeof(UiResponse))]
public partial class UiJsonContext : JsonSerializerContext { }

public sealed class UiServer(int port = 5055)
{
    private TcpListener? _listener;

    public async Task StartAsync(CancellationToken ct)
    {
        _listener = new TcpListener(IPAddress.Loopback, port);
        _listener.Start();
        Console.WriteLine($"UiServer listening on 127.0.0.1:{port}");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                _ = HandleClientAsync(client, ct);
            }
        }
        finally
        {
            _listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        await using (var stream = client.GetStream())
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        await using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line is null) break; // клиент отключился

                // Пример: каждая команда — одна JSON-строка (NDJSON)
                var response = await ProcessCommandAsync(line);
                await writer.WriteLineAsync(response);
            }
        }
    }

    private async Task<string> ProcessCommandAsync(string json)
    {
        // Здесь парсишь команду и выполняешь всё, что касается окон/виджетов,
        // строго в главном потоке через WindowLoop.Post
        var tcs = new TaskCompletionSource<string>();

        WindowLoop.Post(() =>
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var cmdName = root.GetProperty("cmd").GetString();

                if (cmdName == "")
                {
                    
                }
            }
            catch (Exception ex)
            {
                tcs.SetResult(JsonSerializer.Serialize(new { ok = false, error = ex.Message }));
            }
        });

        return await tcs.Task;
    }
}

public static class UiServerProgram
{
    public static void Main3(string[] args)
    {
        var uiContext = new UiSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(uiContext);
        
        WindowLoop.ExitWhenEmpty = false;

        using var cts = new CancellationTokenSource();
        
        var server = new UiServer(); // твой класс сервера
        var serverTask = server.StartAsync(cts.Token);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
            WindowLoop.Stop();
        };

        WindowLoop.Run();
        
        cts.Cancel();
        try
        {
            serverTask.Wait();
        }
        catch (OperationCanceledException) { }
    }
}