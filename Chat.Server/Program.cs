using System.Net;
using System.Net.Sockets;
using Chat.Protocol;
using Chat.Server;

var port = 5050;
if (args.Length > 0)
{
    if (!int.TryParse(args[0], out port) || port < 1 || port > 65535)
    {
        Console.WriteLine("Неверный порт. Пример запуска: dotnet run --project Chat.Server 5050");
        return;
    }
}

var serializer = new JsonMessageSerializer(MessageTypeRegistry.CreateDefault());
var server = new ChatServer(serializer, new UserRegistry());

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var listener = new TcpListener(IPAddress.Any, port);
try
{
    listener.Start();
}
catch (SocketException ex)
{
    Console.WriteLine($"Не удалось запустить сервер на порту {port}: {ex.Message}");
    return;
}

Console.WriteLine($"Сервер запущен на порту {port}. Для остановки нажмите Ctrl+C");

try
{
    while (!cts.IsCancellationRequested)
    {
        var tcpClient = await listener.AcceptTcpClientAsync(cts.Token);
        IClientConnection connection = new TcpClientConnection(tcpClient);
        Console.WriteLine($"Подключился {connection.RemoteEndpoint}");
        _ = Task.Run(() => server.HandleClientAsync(connection));
    }
}
catch (OperationCanceledException)
{
}
finally
{
    listener.Stop();
    await server.ShutdownAsync();
    Console.WriteLine("Сервер остановлен");
}