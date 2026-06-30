namespace ChessServer
{
    public static class Config
    {
        public static string SecretKey =>
            Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
            ?? throw new InvalidOperationException(
                "No env. variable JWT_SECRET_KEY.");
    }
}