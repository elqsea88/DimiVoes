using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    /// <summary>
    /// Repositorio para leer parámetros generales de configuración.
    /// </summary>
    public class ParametrosGeneralesRepository
    {
        private readonly string _connectionString;

        public ParametrosGeneralesRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Obtiene un parámetro general por su descripción.
        /// </summary>
        public async Task<ParametroGeneral?> ObtenerParametroPorDescripcionAsync(string descripcion)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            const string query = @"SELECT 
                        id          AS Id,
                        descripcion AS Descripcion,
                        valor       AS Valor
                    FROM ParametrosGenerales
                    WHERE descripcion = @Descripcion";

            return await dbConn.QueryFirstOrDefaultAsync<ParametroGeneral>(query, new { Descripcion = descripcion });
        }

        /// <summary>
        /// Devuelve directamente el valor del parámetro PathFiles.
        /// </summary>
        public async Task<string?> ObtenerPathFilesAsync()
        {
            var parametro = await ObtenerParametroPorDescripcionAsync("PathFiles");
            return parametro?.Valor;
        }
    }
}
