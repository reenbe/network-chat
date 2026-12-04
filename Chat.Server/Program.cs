using System.Net;
using System.Net.Sockets;
using Chat.Protocol;
using Chat.Server;

var serializer = new JsonMessageSerializer(MessageTypeRegistry.CreateDefault());
var server = new ChatServer(serializer, new UserRegistry());

var listener = new TcpListener(IPAddress.Any, 5050);
listener.Start();
Console.WriteLine("Сервер запущен на порту 5050");

while (true)
{
    var tcpClient = await listener.AcceptTcpClientAsync();
    IClientConnection connection = new TcpClientConnection(tcpClient);
    Console.WriteLine($"Подключился {connection.RemoteEndpoint}");
    _ = Task.Run(() => server.HandleClientAsync(connection));
}
