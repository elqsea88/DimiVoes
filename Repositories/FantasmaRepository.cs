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
    public class FantasmaRepository
    {
        public string ConnectionString { get; set; } = string.Empty;

        public FantasmaRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<Fantasma>> GetFantasmasAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<Fantasma>("select Id, LMatAl, Material, Descripcion, Pos, Componente, Cantidad from Fantasma");
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        public async Task<bool> SaveFantasmasAsync(IEnumerable<Fantasma> collection)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        await DeleteFantasmasAsync();
                        foreach (var item in collection)
                        {
                            await conn.ExecuteAsync("INSERT INTO Fantasma (LMatAl, Material, Descripcion, Pos, Componente, Cantidad) values(@LMatAl, @Material, @Descripcion, @Pos, @Componente, @Cantidad)", item, transaction);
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
        public async Task<bool> DeleteFantasmasAsync()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        await conn.ExecuteAsync("DELETE FROM Fantasma ", transaction: transaction);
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
