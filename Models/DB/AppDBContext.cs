namespace ChessServer.Models.DB
{
    using Microsoft.EntityFrameworkCore;

    public class AppDBContext : DbContext
    {
        public DbSet<UserDB> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            string connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
                ?? "Host=localhost;Port=5432;Database=fsbase;Username=postgres;Password=11101";

            options.UseNpgsql(connectionString);
        }
    }
}