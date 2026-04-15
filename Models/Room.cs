namespace ChessServer.Models
{
    public class Room
    {
        public const int MaxPlayers = 2;

        public string RoomId { get; }
        public ClientConnection Owner { get; private set; }
        public ClientConnection PlayerWhite { get; private set; }
        public ClientConnection PlayerBlack { get; private set; }

        public bool IsFull => PlayerWhite != null && PlayerBlack != null;
        public bool IsEmpty => PlayerWhite == null && PlayerBlack == null;
        public int PlayerCount => (PlayerWhite != null ? 1 : 0) + (PlayerBlack != null ? 1 : 0);
        public bool WhiteReady { get; private set; }
        public bool BlackReady { get; private set; }
        public bool IsPlayingNow { get; set; } = false;
        public bool BothReady => WhiteReady && BlackReady;

        public bool SetReady(ClientConnection player)
        {
            if (PlayerWhite == player) WhiteReady = true;
            else if (PlayerBlack == player) BlackReady = true;
            else return false;

            return BothReady;
        }

        public Room(string roomId)
        {
            RoomId = roomId;
        }

        public bool TryAddPlayer(ClientConnection connection)
        {
            if (IsFull)
                return false;

            if (PlayerWhite == null)
            {
                Owner = connection;
                PlayerWhite = connection;
                return true;
            }

            PlayerBlack = connection;
            return true;
        }

        public bool RemovePlayer(ClientConnection connection)
        {
            if (PlayerWhite == connection)
            {
                PlayerWhite = null;
                WhiteReady = false;
                return true;
            }
            if (PlayerBlack == connection)
            {
                PlayerBlack = null;
                BlackReady = false;
                return true;
            }
            return false;
        }

        public bool ContainsPlayer(string userId)
        {
            return (PlayerWhite != null && PlayerWhite.UserId == userId) ||
                   (PlayerBlack != null && PlayerBlack.UserId == userId);
        }

        public ClientConnection GetOpponent(ClientConnection player)
        {
            if (PlayerWhite == player) return PlayerBlack;
            if (PlayerBlack == player) return PlayerWhite;
            return null;
        }

        public PieceColor? GetPlayerColor(ClientConnection player)
        {
            if (PlayerWhite == player) return PieceColor.White;
            if (PlayerBlack == player) return PieceColor.Black;
            return null;
        }
    }

    public enum PieceColor
    {
        White,
        Black
    }
}