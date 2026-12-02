namespace Chat.Protocol;

public class MessageTypeRegistry
{
    private readonly Dictionary<string, System.Type> _types = new();

    public MessageTypeRegistry Register<T>(string typeName) where T : Message
    {
        _types[typeName] = typeof(T);
        return this;
    }

    public bool TryGet(string typeName, out System.Type type)
        => _types.TryGetValue(typeName, out type!);

    public static MessageTypeRegistry CreateDefault() => new MessageTypeRegistry()
        .Register<JoinMessage>("join")
        .Register<ChatMessage>("chat")
        .Register<LeaveMessage>("leave")
        .Register<JoinResultMessage>("joinResult")
        .Register<BroadcastChatMessage>("broadcastChat")
        .Register<SystemMessage>("system")
        .Register<UserListMessage>("userList");
}
