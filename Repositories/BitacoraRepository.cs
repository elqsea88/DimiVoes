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
        public string ConnectionString { get; set; } = string.Empty;

        public BitacoraRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<ViewRegistros>> GetbitacoraAsync()
        {
            try
            {
                Console.WriteLine($"Conectando a la base de datos con: {ConnectionString}");

                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    await dbConn.OpenAsync();

                    var query = "SELECT  * FROM TicketMaterialTrace"; // Limitamos a 100 registros
                    var result = await dbConn.QueryAsync<ViewRegistros>(query);

                    Console.WriteLine($"Se obtuvieron {result.Count()} registros.");
                    return result;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetbitacoraAsync: {ex.Message}");
                throw;
            }
        }
    }
}
