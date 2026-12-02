using System.Text.Json;

namespace Chat.Protocol;

public class JsonMessageSerializer : IMessageSerializer
{
    private readonly MessageTypeRegistry _registry;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public JsonMessageSerializer(MessageTypeRegistry registry) => _registry = registry;

    public string Serialize(Message message)
    {
        return JsonSerializer.Serialize(message, message.GetType(), Options);
    }

    public Message Deserialize(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);

            if (!doc.RootElement.TryGetProperty("type", out var typeProp)
                || typeProp.GetString() is not { } typeName)
                throw new ProtocolException("Нет поля 'type'.");

            if (!_registry.TryGet(typeName, out var type))
                throw new ProtocolException($"Неизвестный тип сообщения: {typeName}");

            return (Message?)JsonSerializer.Deserialize(line, type, Options)
                   ?? throw new ProtocolException("Пустое сообщение.");
        }
        catch (JsonException ex)
        {
            throw new ProtocolException("Некорректный JSON.", ex);
        }
    }
}
