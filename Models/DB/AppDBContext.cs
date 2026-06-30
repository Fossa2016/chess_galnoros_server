namespace ChessServer.Models.DB
{
    using Microsoft.EntityFrameworkCore;

    public class AppDBContext : DbContext
    {
        public DbSet<UserDB> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            string connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
                ?? "";

            options.UseNpgsql(connectionString);
        }
    }
}