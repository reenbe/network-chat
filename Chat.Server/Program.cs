using System.Net;
using System.Net.Sockets;
using Chat.Server;

var listener = new TcpListener(IPAddress.Any, 5000);
listener.Start();
Console.WriteLine("Сервер запущен на порту 5000");

while (true)
{
    var tcpClient = await listener.AcceptTcpClientAsync();
    IClientConnection connection = new TcpClientConnection(tcpClient);
    Console.WriteLine($"Подключился {connection.RemoteEndpoint}");
    _ = Task.Run(() => HandleClientAsync(connection));
}

static async Task HandleClientAsync(IClientConnection connection)
{
    try
    {
        string? line;
        while ((line = await connection.ReadLineAsync()) != null)
        {
            Console.WriteLine($"{connection.RemoteEndpoint}: {line}");
        }
    }
    catch (IOException)
    {
    }
    finally
    {
        connection.Close();
        Console.WriteLine($"Отключился {connection.RemoteEndpoint}");
    }
}
