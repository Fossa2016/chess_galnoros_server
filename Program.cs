
namespace ChessServer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("ASPNETCORE_URLS = " + Environment.GetEnvironmentVariable("ASPNETCORE_URLS"));
            Console.WriteLine("DOTNET_URLS = " + Environment.GetEnvironmentVariable("DOTNET_URLS"));
            Console.WriteLine("URLS = " + Environment.GetEnvironmentVariable("URLS"));
            Console.WriteLine("ARGS = " + string.Join(", ", args));

            IHost host = CreateHostBuilder(args).Build();
            host.Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args)
        {
            var portEnv = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
            Console.WriteLine("portEnv inside builder = " + portEnv);

            return Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    Console.WriteLine("Inside ConfigureWebHostDefaults");
                    webBuilder.UseStartup<Startup>();

                    if (!string.IsNullOrEmpty(portEnv))
                    {
                        Console.WriteLine("Calling UseUrls with: " + portEnv);
                        webBuilder.UseUrls(portEnv);
                    }
                });
        }
    }
}