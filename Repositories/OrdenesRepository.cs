using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.JSInterop;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    public class OrdenesRepository
    {
        public string ConnectionString { get; set; } = string.Empty;

        public OrdenesRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public async Task<IEnumerable<OrdenProduccion>> GetOrdenesCargadasAsync(IEnumerable<OrdenProduccion> ordenes)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    // Obtener todas las órdenes que ya están en la base de datos
                    var ordenesExistentes = await dbConn.QueryAsync<OrdenProduccion>(
                        "SELECT Id, Item, Less, Descripcion, KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder, IsDouble FROM Orden_Produccion");

                    // Filtrar las órdenes que ya están cargadas
                    var ordenesCargadas = ordenesExistentes
                        .Where(existente => ordenes.Any(nueva => nueva.Orden == existente.Orden && nueva.Lote == existente.Lote))
                        .ToList();

                    return ordenesCargadas;
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<IEnumerable<OrdenProduccion>> GetOrdenesAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<OrdenProduccion>("SELECT Id, Item, Less, Descripcion, KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder, IsDouble FROM Orden_Produccion");
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        public async Task<DateTime> GetMaxDateOrdenesAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.ExecuteScalarAsync<DateTime>("select max(Fecha_Registro) from Orden_Produccion");
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<bool> SaveOrdenesAsync(IEnumerable<OrdenProduccion> collection)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        await UpdateOrdenesAsync();
                        foreach (var item in collection)
                        {
                            await conn.ExecuteAsync("INSERT INTO Orden_Produccion(Item, Less, Descripcion, KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder, Status) VALUES(@Item, @Less, @Descripcion, @KgProgramados, @NoMezcla, @Orden, @Lote, @Diametro, @Seca, @Binder, @Status)", item, transaction);
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        if (ex.Message.Contains("SAP_RELATION"))
                        {
                            throw new Exception("Una o varias ordenes de produccion fueron cargadas previamente.");
                        }
                        throw;
                    }
                }
            }
        }
        public async Task SaveOrdenesHistorialAsync(IEnumerable<OrdenProduccion> ordenes)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                foreach (var orden in ordenes)
                {
                    var query = "INSERT INTO Ordenes_Historial (Orden, Item, Descripcion, KgProgramados, NoMezcla, Lote, Pedido, Comentario, Diametro, Seca, Binder) " +
                                "VALUES (@Orden, @Item, @Descripcion, @KgProgramados, @NoMezcla, @Lote, @Pedido, @Comentario, @Diametro, @Seca, @Binder)";

                    await conn.ExecuteAsync(query, orden);
                }
            }
        }

        public async Task<bool> UpdateOrdenesAsync()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        await conn.ExecuteAsync("update Orden_Produccion set Status = 0", null, transaction);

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

        public async Task<List<OrdenProduccion>> ValidityOrdenesAsync(IEnumerable<OrdenProduccion> ordens)
        {
            var ordenesCargadas = new List<OrdenProduccion>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                try
                {
                    foreach (var item in ordens)
                    {
                        string sql = "SELECT Id, Item, Less, Descripcion, KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder, IsDouble FROM Orden_Produccion where Orden = @Orden and Lote = @Lote";
                        var exist = await conn.QueryFirstOrDefaultAsync<OrdenProduccion>(sql, new { Lote = item.Lote, Orden = item.Orden });
                        if (exist != null)
                        {
                            ordenesCargadas.Add(exist);
                        }
                    }
                    return ordenesCargadas;
                }
                catch (Exception ex)
                {
                    throw;
                }
            }
        }
        public async Task<bool> UpdateInsertOrdenesAsync(IEnumerable<OrdenProduccion> ordens)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        await UpdateOrdenesAsync();
                        foreach (var item in ordens)
                        {
                            string sql = "SELECT Id, Item, Less, Descripcion, KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder FROM Orden_Produccion where Orden = @Orden and Lote = @Lote";
                            using (var dbConn = new SqlConnection(ConnectionString))
                            {
                                var exist = await dbConn.QueryFirstOrDefaultAsync<ViewTickets>(sql, new { Lote = item.Lote, Orden = item.Orden });
                                if (exist != null)
                                    await conn.ExecuteAsync("update Orden_Produccion set KgProgramados = @KgProgramados, " +
                                                            "NoMezcla = @NoMezcla, Diametro = @Diametro, Status = @Status, IsDouble = @Isdouble, " +
                                                            "Seca = @Seca, Binder = @Binder,  Descripcion = @Descripcion, Fecha_Registro = getdate() " +
                                                            "where Orden = @Orden and Lote = @Lote", item, transaction);
                                else
                                    await conn.ExecuteAsync("INSERT INTO Orden_Produccion(Item, Less, Descripcion, " +
                                                            "KgProgramados, NoMezcla, Orden, Lote, Diametro, Seca, Binder, Status, Isdouble) " +
                                                            "VALUES(@Item, @Less, @Descripcion, @KgProgramados, @NoMezcla, @Orden, " +
                                                            "@Lote, @Diametro, @Seca, @Binder, @Status, @Isdouble)", item, transaction);
                            }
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


        public async Task<List<OrdenProduccion>> ValidateSecaOrBinder(IEnumerable<OrdenProduccion> ordens)
        {
            try
            {
                var lstResult = new List<OrdenProduccion>();
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    foreach (var item in ordens)
                    {
                        var query = "SELECT 1 from Fantasma where Material =@Seca";
                        var result = await dbConn.ExecuteScalarAsync<int>(query, new { Seca = item.Seca });
                        if (result == 0)
                            lstResult.Add(new OrdenProduccion { Seca = item.Seca, Item = item.Item, Orden = item.Orden });


                        query = "SELECT 1 from Fantasma where Material =@Binder";
                        result = await dbConn.ExecuteScalarAsync<int>(query, new { Binder = item.Binder });
                        if (result == 0)
                            lstResult.Add(new OrdenProduccion { Binder = item.Binder, Item = item.Item, Orden = item.Orden });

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
