using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Repositories;
using Microsoft.Data.SqlClient;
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
                });

            // Cadena de conexión a la base de datos
            // string connectionString = "Data Source=DESKTOP-81USULH\\MSSQLSERVER01;Initial Catalog=dimi_voestalpine;Integrated Security=True;Encrypt=False;Trust Server Certificate=True";
            // Configura la conexión a SQL Server
            string connectionString = "Data Source=DESKTOP-81USULH\\MSSQLSERVER01;Initial Catalog=dimi_voestalpine;Integrated Security=True;Encrypt=False;Trust Server Certificate=True";
            try
            {
                // Verifica la conexión a la base de datos
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    Console.WriteLine("Conexión a la base de datos establecida exitosamente.");
                }
            }
            catch (SqlException ex)
            {
                // Captura y muestra detalles del error en la conexión
                Console.WriteLine($"Error al conectar con la base de datos: {ex.Message}");
                Console.WriteLine($"Detalles: {ex.StackTrace}");
                throw; // Re-lanza la excepción para asegurar que la aplicación no inicie si no hay conexión
            }

            // Registrando los repositorios y servicios con AddSingleton
            builder.Services.AddSingleton(new BitacoraRepository(connectionString));
            builder.Services.AddSingleton(new FantasmaRepository(connectionString));
            builder.Services.AddSingleton(new OrdenesRepository(connectionString));
            builder.Services.AddSingleton(new TicketsRepository(connectionString));
            builder.Services.AddSingleton(new CatalogoIngRepository(connectionString));
            builder.Services.AddSingleton(new MatTubularesRepository(connectionString));
            builder.Services.AddSingleton(new AuthenticationService(connectionString)); // Registra el servicio



            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
