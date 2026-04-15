namespace ChessServer.Models
{
    public class GameSession
    {
        public string RoomId { get; }
        public PieceColor CurrentTurn { get; private set; }
        public bool IsActive { get; private set; }
        public int MoveCount { get; private set; }

        public GameSession(string roomId)
        {
            RoomId = roomId;
            CurrentTurn = PieceColor.White;
            IsActive = true;
            MoveCount = 0;
        }

        public bool IsPlayerTurn(ClientConnection player, Room room)
        {
            PieceColor? color = room.GetPlayerColor(player);

            if (color == null)
                return false;

            return color == CurrentTurn;
        }

        public void AdvanceTurn()
        {
            CurrentTurn = CurrentTurn == PieceColor.White
                ? PieceColor.Black
                : PieceColor.White;

            MoveCount++;
        }

        public void End()
        {
            IsActive = false;
        }
    }
}