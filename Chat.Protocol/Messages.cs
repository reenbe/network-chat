namespace Chat.Protocol;

public abstract record Message
{
    public abstract string Type { get; }
}

public record JoinMessage(string Name) : Message
{
    public override string Type => "join";
}

public record ChatMessage(string Text) : Message
{
    public override string Type => "chat";
}

public record LeaveMessage : Message
{
    public override string Type => "leave";
}

public record JoinResultMessage(bool Success, string? Error) : Message
{
    public override string Type => "joinResult";
}

public record BroadcastChatMessage(long Id, string Sender, string Text, DateTime Time) : Message
{
    public override string Type => "broadcastChat";
}

public record SystemMessage(string Text, DateTime Time) : Message
{
    public override string Type => "system";
}

public record UserListMessage(string[] Users) : Message
{
    public override string Type => "userList";
}
