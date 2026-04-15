namespace ChessServer
{
    using ChessServer.Services;
    using ChessServer.WebSocket;

    public class Startup
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            services.AddSingleton<DisconnectHandler>();    
            services.AddSingleton<ConnectionManager>();                 
            services.AddSingleton<GameManager>();   
            services.AddSingleton<RoomManager>();
            services.AddSingleton<MessageRouter>();
            services.AddSingleton<ConnectionMonitorService>();    
            services.AddSingleton(new TokenService(
                Config.SecretKey));
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();
            app.UseWebSockets();

            app.UseMiddleware<WebSocketMiddleware>();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            }); 

            // Запускаем мониторинг мёртвых соединений
            ConnectionMonitorService monitor = app.ApplicationServices.GetRequiredService<ConnectionMonitorService>();
            monitor.Start();
        }
    }
}