namespace Chat.Protocol;

public interface IMessageSerializer
{
    string Serialize(Message message);
    Message Deserialize(string line);
}

public class ProtocolException : Exception
{
    public ProtocolException(string message, Exception? inner = null) : base(message, inner) { }
}
