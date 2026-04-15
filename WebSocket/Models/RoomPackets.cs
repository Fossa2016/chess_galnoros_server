namespace ChessServer.WebSocket.Models
{
    using ChessServer.Models;
    using System.Text.Json.Serialization;

#region Cluster events

    public enum ClusterRoomsEvent
    {
        RoomCreated,
        RoomClosed
    }

    public class ClusterRoomsEventInfo : BasePacket
    {
        public ClusterRoomsEvent Event { get; set; }
    }
    
    public class CreateRoomEventInfo : ClusterRoomsEventInfo
    {
        public string RoomId { get; set; }
        public string UserName { get; set; }
    }
    
    public class CloseRoomEventInfo : ClusterRoomsEventInfo
    {
        public string RoomId { get; set; }
    }

#endregion Cluster events

#region Room events

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RoomEvent
    {
        PlayerJoined,
        PlayerLeft,
        PlayerReady,
        AllReady,
    }

    public class RoomEventPacket : BasePacket
    {
        public string RoomId { get; set; }
        public RoomEvent Event { get; set; }
    }

    public class JoinRoomEventInfo : RoomEventPacket
    {
        public string UserId { get; set; }
        public string UserName { get; set; }        
    }

    public class LeaveRoomEventInfo : RoomEventPacket
    {
        public string UserId { get; set; }
        public string UserName { get; set; }   
    }

    public class PlayerReadyEventInfo : RoomEventPacket
    {
        
    }

    public class AllReadyEventInfo : RoomEventPacket
    {
        
    }

#endregion

    public class CreateRoomRequest : BasePacket
    {
    }

    public class CreateRoomResponse : ResponsePacket
    {
        public string RoomId { get; set; }
        public bool Success { get; set; }
        public PieceColor? AssignedColor { get; set; }
    }

    public class JoinRoomRequest : BasePacket
    {
        public string RoomId { get; set; }
    }

    public class JoinRoomResponse : ResponsePacket
    {
        public string RoomId { get; set; }
        public bool Success { get; set; }
        public PieceColor? AssignedColor { get; set; }
    }

    public class CloseRoomRequest : BasePacket
    {
        public string RoomId { get; set; }
    }

    public class CloseRoomResponse : ResponsePacket
    {
        public string RoomId { get; set; }
        public bool Success { get; set; }
    }

    public class RoomListRequest : BasePacket
    {
    }

    public class RoomListResponse : BasePacket
    {
        public List<RoomInfo> Rooms { get; set; }
    }

    public class NewRoomCreated : ResponsePacket
    {
        public string RoomId { get; set; }
        public string UserName { get; set; }
    }

    public class RoomInfo
    {
        public string RoomId { get; set; }
        public string UserName { get; set; }
        public int PlayerCount { get; set; }
        public bool IsFull { get; set; }
        public bool IsPlayingNow { get; set; }
    }
}