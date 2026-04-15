namespace ChessServer.WebSocket.Models
{
    using System.Text.Json.Serialization;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PacketType
    {
        Ping,
        Connect,
        ConnectResult,
        Disconnect,
        CreateRoom,
        JoinRoom,
        CloseRoom,
        RoomResult,
        RoomEvent,
        ClusterEvent,
        RoomListResponse,
        RoomListRequest,
        GameEvent,
    }
}