namespace ChessServer.WebSocket.Models
{
    public class BasePacket
    {
        public PacketType Type { get; set; }
    }

    public class ConnectPacket : BasePacket
    {
        public string Token { get; set; }
    }

    public class ResponsePacket : BasePacket
    {
        public string Message { get; set; }
    }

}