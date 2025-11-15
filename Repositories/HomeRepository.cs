using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using Dapper;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace DimiVoestalpine.Repositories
{
    public class HomeRepository
    {
        private readonly string _connectionString;

        public HomeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<IEnumerable<ViewRegistros>> GetBitacorasAsync()
        {
            try
            {
                using var dbConn = new SqlConnection(_connectionString);
                await dbConn.OpenAsync();

                // Consulta definitiva con ordenamiento numérico garantizado
                const string query = @"
            SELECT *, 
                   CASE 
                       WHEN ISNUMERIC(NoTicket) = 1 
                       THEN CAST(NoTicket AS INT)
                       ELSE 9999999 -- Valor alto para no numéricos
                   END AS TicketNumber
            FROM TicketMaterialTrace 
            WHERE Estatus = 1 
            ORDER BY 
                ISNULL(Orden, 9999999) ASC,
                TicketNumber ASC,
                FechaHora DESC";

                var result = await dbConn.QueryAsync<ViewRegistros>(query);
                return result ?? Enumerable.Empty<ViewRegistros>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetBitacorasAsync: {ex.Message}");
                return Enumerable.Empty<ViewRegistros>();
            }
        }

        public async Task<bool> CheckDatabaseConnectionAsync()
        {
            try
            {
                using var dbConn = new SqlConnection(_connectionString);
                await dbConn.OpenAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al conectar a la base de datos: {ex.Message}");
                return false;
            }
        }
    }
}