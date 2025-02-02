using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    public class MatTubularesRepository
    {
        public string ConnectionString { get; set; } = string.Empty;

        public MatTubularesRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<MatTubularesEntity>> GetMatTubularesAsync(IEnumerable<OrdenProduccion> ordens)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    // Paso 1: Definir la consulta para obtener todos los datos de MatTubulares
                    var query = "SELECT Id, NpSap, TextoMaterialSap, NpMezcla, TextoMaterial FROM MatTubulares";
                    var matTubularesList = await dbConn.QueryAsync<MatTubularesEntity>(query);

                    // Paso 2: Crear un diccionario para búsqueda rápida por NPSap
                    var matTubularesDict = matTubularesList.ToDictionary(mt => mt.NpSap, mt => mt);

                    // Paso 3: Lista de resultados para las entidades existentes
                    var lstResult = new List<MatTubularesEntity>();

                    // Paso 4: Iterar sobre las ordenes y validar existencia en MatTubulares
                    foreach (var item in ordens)
                    {
                        if (matTubularesDict.TryGetValue(item.Item.ToString(), out var matTubularesEntity))
                        {
                            lstResult.Add(matTubularesEntity);
                        }
                    }

                    return lstResult;

                }
            }
            catch (Exception)
            {

                throw;
            }
        }
    }
}
