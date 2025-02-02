using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Maui.Animations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    public class TicketsRepository
    {
        public string ConnectionString { get; set; } = string.Empty;

        public TicketsRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<ViewTickets>> GetTicketsAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<ViewTickets>("SELECT vt.Id, vt.Item, vt.OP, vt.OPSAP, vt.Descripcion, vt.Diametro, vt.Mezclas, " +
                                                                "vt.Seca, vt.TotalSeca, vt.Binder, vt.TotalBinder, vt.IsDouble " +
                                                                "FROM ViewTicket vt " +
                                                                "INNER JOIN ( " +
                                                                        "SELECT Orden, Lote, Estatus " +
                                                                        "FROM TicketMaterialTrace " +
                                                                        "GROUP BY Orden, Lote, Estatus) mt " +
                                                                 "ON vt.OP = mt.Lote AND vt.OPSAP = mt.Orden " +
                                                                 "WHERE vt.status = 1 and mt.Estatus = 0;");
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        public async Task<IEnumerable<ViewTickets>> GetAllTicketsAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<ViewTickets>("SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble FROM ViewTicket ");
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        public async Task<ViewTickets?> GetTicketByLoteAsync(int lote)
        {
            try
            {
                string sql = "SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble " +
                    "FROM ViewTicket WHERE OP = @Lote AND status = 1";
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryFirstOrDefaultAsync<ViewTickets>(sql, new { Lote = lote });
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        public async Task<List<ViewTickets>> GetAllTicketByLoteAsync(DateOnly date)
        {
            try
            {
                string sql = "SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble " +
                    "FROM ViewTicket WHERE CAST(Fecha_Registro AS DATE) = @date";
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    var lst = await dbConn.QueryAsync<ViewTickets>(sql, new { date = date.ToString("yyyy-MM-dd") });
                    return lst.ToList();
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        public async Task<bool> UpdateTickets(IEnumerable<ViewTickets> tickets)
        {
            var list = await GetAllTicketsAsync();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var item in tickets)
                        {
                            var IsDouble = list.Where(x => x.Id == item.Id).FirstOrDefault();
                            if (item.IsDouble)
                            {
                                double resultado = (double)item.Mezclas / 2;
                                if (resultado % 1 != 0)  // Verifica si hay parte decimal
                                {
                                    item.Mezclas = (int)Math.Ceiling(resultado);  // Redondea hacia el siguiente entero
                                }
                                else
                                {
                                    item.Mezclas = (int)resultado;
                                }
                            }
                            else
                            {
                                if (IsDouble.IsDouble)
                                    item.Mezclas = IsDouble.Mezclas * 2;
                            }
                            await conn.ExecuteAsync("update [dbo].[ViewTicket] set " +
                                "Descripcion = @Descripcion, " +
                                "Diametro = @Diametro, " +
                                "Mezclas = @Mezclas, " +
                                "Seca = @Seca, " +
                                "Binder = @Binder, " +
                                "IsDouble = @IsDouble " +
                                "where Id = @Id", item, transaction);
                        }
                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> ValidateSecaOrBinder(IEnumerable<ViewTickets> tickets)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    foreach (var item in tickets)
                    {
                        var query = "SELECT 1 from Fantasma where Material =@Seca";
                        var result = await dbConn.ExecuteScalarAsync<int>(query, new { Seca = item.Seca });
                        if (result > 0)
                        {
                            query = "SELECT 1 from Fantasma where Material =@Binder";
                            result = await dbConn.ExecuteScalarAsync<int>(query, new { Binder = item.Binder });
                            if (result == 0)
                                return false;
                        }
                        else
                        {
                            return false;
                        }
                    }
                    return true;
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
    }
}
