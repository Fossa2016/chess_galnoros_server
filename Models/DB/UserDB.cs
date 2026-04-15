namespace ChessServer.Models.DB
{
    using System.ComponentModel.DataAnnotations;

    public class UserDB
    {
        [Key]
        public string UserId { get; set; }
        public string Name { get; set; }
        public string Password { get; set; }
    }
}