using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Domain.Services;
using DimiVoestalpine.Repositories;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using System;






namespace DimiVoestalpine
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("fontawesome-webfont.ttf", "FontAwesome"); // Añadido para íconos
                });

            // Configuración de conexiones
            string activeConnectionString = GetActiveConnectionString();
            Console.WriteLine($"Conexión activa: {activeConnectionString}");

            // Registro de repositorios existentes
            RegisterExistingRepositories(builder.Services, activeConnectionString);



            // Configuración Blazor
            builder.Services.AddMauiBlazorWebView();
            builder.Services.AddBlazorBootstrap();

            // Servicios existentes
            builder.Services.AddSingleton<BitacoraService>();
            // builder.Services.AddScoped<CodigoBarrasService>();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }



        private static string GetActiveConnectionString()
        {
            // string primary = "Data Source=192.168.1.69;Initial Catalog=dimi_voestalpine;User ID=sa;Password=1234678;Encrypt=False";
            string primary = "Data Source=localhost\\SQLEXPRESS;Initial Catalog=Dimi2601;Integrated Security=True;Encrypt=False";


           // string primary = "Data Source=DESKTOP-9HHS9FF\\MSSQLSERVER2022;Initial Catalog=dimi_voestalpine;Integrated Security=True;Encrypt=False";

            string secondary = "Data Source=2394mxtpadbap;Initial Catalog=dimi_voestalpine;User ID=sa;Password=Bohler123;Encrypt=False";

            if (TryConnect(primary)) return primary;
            if (TryConnect(secondary)) return secondary;
            throw new Exception("No se pudo conectar a ninguna base de datos");
        }

        private static bool TryConnect(string connectionString)
        {
            try
            {
                using var connection = new SqlConnection(connectionString);
                connection.Open();
                return true;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"Error de conexión: {ex.Message}");
                return false;
            }
        }




        // En MauiProgram.cs
        private static void RegisterExistingRepositories(IServiceCollection services, string connectionString)
        {
            // Repositorios existentes como Singleton
            services.AddSingleton(new HomeRepository(connectionString));
            services.AddSingleton(new BitacoraRepository(connectionString));
            services.AddSingleton(new FantasmaRepository(connectionString));
            services.AddSingleton(new OrdenesRepository(connectionString));
            services.AddSingleton(new TicketsRepository(connectionString));
            services.AddSingleton(new CatalogoIngRepository(connectionString));
            services.AddSingleton(new MatTubularesRepository(connectionString));
            services.AddSingleton(new AuthenticationService(connectionString));
            services.AddSingleton(new ParametrosGeneralesRepository(connectionString));

            // CodigoBarrasRepository como Scoped
            services.AddScoped<CodigoBarrasRepository>(provider =>
                new CodigoBarrasRepository(connectionString));

            // Registrar el servicio
            services.AddScoped<CodigoBarrasService>();
        }
    }

}
