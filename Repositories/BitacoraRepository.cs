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
            using var dbConn = new SqlConnection(ConnectionString);
            await dbConn.OpenAsync();

            var query = "SELECT * FROM TicketMaterialTrace ORDER BY FechaHora desc;";
            var result = await dbConn.QueryAsync<ViewRegistros>(query);

            return result ?? new List<ViewRegistros>();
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