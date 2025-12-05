using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    public class BitacoraRepository
    {
        public string ConnectionString { get; set; }

        public BitacoraRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        // Método para obtener los registros de la bitácora
        public async Task<IEnumerable<ViewRegistros>> GetbitacoraAsync()
        {
            try
            {
                using var dbConn = new SqlConnection(ConnectionString);
                // Opcional: aumentar un poco el timeout si la consulta es pesada
                dbConn.ConnectionTimeout.ToString(); // solo para evitar advertencias si no se usa

                await dbConn.OpenAsync();

                var query = "SELECT * FROM TicketMaterialTrace ORDER BY FechaHora desc;";

                // Si necesitas un timeout específico para esta consulta, puedes usar CommandDefinition:
                // var command = new CommandDefinition(query, commandTimeout: 60);
                // var result = await dbConn.QueryAsync<ViewRegistros>(command);

                var result = await dbConn.QueryAsync<ViewRegistros>(query);

                return result ?? new List<ViewRegistros>();
            }
            catch (SqlException ex) when (ex.Number == -2) // Timeout (SQL Server error -2)
            {
                // Aquí controlas específicamente el timeout
                // Podrías loguear el error y devolver una lista vacía o relanzar una excepción más amigable.
                // Por ahora devolvemos lista vacía para que la UI no se caiga.
                // TODO: agregar logging si tienes un logger disponible.
                return new List<ViewRegistros>();
            }
            catch (Exception)
            {
                // Cualquier otro error se puede manejar aquí (log, etc.)
                // Para no romper la pantalla, devolvemos lista vacía.
                return new List<ViewRegistros>();
            }
        }

        // Método para verificar la conexión a la base de datos
        public async Task<bool> CheckDatabaseConnectionAsync()
        {
            try
            {
                using var dbConn = new SqlConnection(ConnectionString);
                await dbConn.OpenAsync(); // Intenta abrir la conexión
                return true; // Conexión exitosa
            }
            catch
            {
                return false; // Error en la conexión
            }
        }

    }
}