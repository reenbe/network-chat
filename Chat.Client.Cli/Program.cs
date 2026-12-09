using Chat.Client;
using Chat.Protocol;

var serializer = new JsonMessageSerializer(MessageTypeRegistry.CreateDefault());
using var client = new ChatClient(serializer, () => new TcpServerConnection());

client.ChatReceived += m => Console.WriteLine($"[{m.Time:HH:mm:ss}] {m.Sender}: {m.Text}");
client.SystemReceived += m => Console.WriteLine($"* {m.Text}");
client.UserListReceived += users => Console.WriteLine($"Онлайн: {string.Join(", ", users)}");
client.Disconnected += reason => Console.WriteLine(reason == null ? "Отключено." : $"Отключено: {reason}");

Console.Write("Адрес сервера [localhost]: ");
var host = Console.ReadLine();
if (string.IsNullOrWhiteSpace(host))
    host = "localhost";

Console.Write("Порт [5050]: ");
var portText = Console.ReadLine();
var port = 5050;
if (!string.IsNullOrWhiteSpace(portText) && !int.TryParse(portText, out port))
{
    Console.WriteLine("Неверный порт.");
    return;
}

Console.Write("Имя: ");
var name = Console.ReadLine() ?? "";

var result = await client.ConnectAsync(host, port, name);
if (!result.Success)
{
    Console.WriteLine($"Ошибка: {result.Error}");
    return;
}

Console.WriteLine("Подключено. Введите сообщение и нажмите Enter. Для выхода введите /quit");

while (true)
{
    var text = Console.ReadLine();
    if (text == null || text == "/quit")
        break;

    if (!await client.SendAsync(text) && !client.IsConnected)
        break;
}

await client.DisconnectAsync();