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
    public class CatalogoIngRepository
    {
        public string ConnectionString { get; set; } = string.Empty;

        public CatalogoIngRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<CatalogoIngEntity>> GetCatalogoIngAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<CatalogoIngEntity>("SELECT Id, ItemMaterial, Seca, Binder FROM CatalogoIng");
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        public async Task<bool> SaveCatalogoIngAsync(IEnumerable<CatalogoIngEntity> collection)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var item in collection)
                        {
                            await conn.ExecuteAsync("INSERT INTO CatalogoIng (ItemMaterial, Seca, Binder) values(@ItemMaterial, @Seca, @Binder)", item, transaction);
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
