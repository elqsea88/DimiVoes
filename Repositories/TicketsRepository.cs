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

        //public async Task<IEnumerable<ViewTickets>> GetTicketsAsync()
        //{
        //    try
        //    {
        //        using (var dbConn = new SqlConnection(ConnectionString))
        //        {
        //            var query = @"SELECT 
        //                vt.Id, 
        //                vt.Item, 
        //                vt.OP, 
        //                vt.OpSap, 
        //                vt.Descripcion,
        //                vt.Diametro,
        //                vt.Mezclas,
        //                vt.Seca,
        //                vt.TotalSeca,
        //                vt.Binder,
        //                vt.TotalBinder,
        //                vt.IsDouble,
        //                vt.Fecha_Registro,
        //                ISNULL(tmt.Estatus, 0) AS Estatus,
        //                ISNULL(tmt.NoTicket, 0) AS NoTicket
        //            FROM ViewTicket vt
        //            LEFT JOIN TicketMaterialTrace tmt 
        //                ON tmt.Lote = vt.OP AND tmt.Orden = vt.OpSap
        //            WHERE vt.status = 1
        //            ORDER BY vt.Fecha_Registro DESC, vt.OP";

        //            var tickets = await dbConn.QueryAsync<ViewTickets>(query);
        //            return tickets.GroupBy(t => new { t.OP, t.OpSap }).Select(g => g.First());
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception($"Error al obtener tickets: {ex.Message}");
        //    }
        //}
        public async Task<IEnumerable<ViewTickets>> GetTicketsAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    var query = @"SELECT 
                vt.Id, 
                vt.Item, 
                vt.OP, 
                vt.OpSap, 
                vt.Descripcion,
                vt.Diametro,
                vt.Mezclas,
                vt.Seca,
                vt.TotalSeca,
                vt.Binder,
                vt.TotalBinder,
                vt.IsDouble,
                vt.Fecha_Registro,
                tmt.Estatus,
                tmt.NoTicket
            FROM ViewTicket vt
            LEFT JOIN TicketMaterialTrace tmt 
                ON tmt.Lote = vt.OP AND tmt.Orden = vt.OpSap
   ORDER BY vt.Id ASC";
            //ORDER BY vt.Fecha_Registro DESC, vt.OP, tmt.NoTicket";

                    return await dbConn.QueryAsync<ViewTickets>(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener tickets: {ex.Message}");
                return Enumerable.Empty<ViewTickets>();
            }
        }
        public async Task<bool> UnlockTicketAsync(int ticketId, int opSap, int op)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    await dbConn.OpenAsync();
                    using (var transaction = dbConn.BeginTransaction())
                    {
                        try
                        {
                            // Actualizar ViewTicket
                            await dbConn.ExecuteAsync(
                                "UPDATE ViewTicket SET status = 0 WHERE Id = @Id",
                                new { Id = ticketId },
                                transaction);

                            // Actualizar TicketMaterialTrace - ahora usando opSap como int
                            await dbConn.ExecuteAsync(
                                "UPDATE TicketMaterialTrace SET Estatus = 1 WHERE Orden = @Orden AND Lote = @Lote",
                                new
                                {
                                    Orden = opSap,  // Ahora es int
                                    Lote = op
                                },
                                transaction);

                            transaction.Commit();
                            return true;
                        }
                        catch (Exception ex)
                        {
                            await transaction.RollbackAsync();
                            throw new Exception($"Error al desbloquear ticket: {ex.Message}");
                        }
                    }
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
                    return await dbConn.QueryAsync<ViewTickets>("SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble,Fecha_Registro FROM ViewTicket");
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
                string sql = "SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble,Fecha_Registro " +
                              "FROM ViewTicket WHERE OP = @Lote ";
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

        public async Task<bool> DesbloquearTicketAsync(int ticketId)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    // Actualizar el estatus del ticket en TicketMaterialTrace
                    var sql = @"
                UPDATE TicketMaterialTrace 
                SET Estatus = 1 
                WHERE Lote = (SELECT OP FROM ViewTicket WHERE Id = @TicketId)";

                    var affectedRows = await dbConn.ExecuteAsync(sql, new { TicketId = ticketId });

                    return affectedRows > 0;
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<ViewTickets>> GetAllTicketByLoteAsync(DateOnly startDate, DateOnly endDate)
        {
            try
            {
                string sql = "SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble,Fecha_Registro " +
                             "FROM ViewTicket WHERE CAST(Fecha_Registro AS DATE) BETWEEN @StartDate AND @EndDate";
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    var lst = await dbConn.QueryAsync<ViewTickets>(sql, new
                    {
                        StartDate = startDate.ToString("yyyy-MM-dd"),
                        EndDate = endDate.ToString("yyyy-MM-dd")
                    });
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
            // Obtener todos los tickets actuales para comparación
            var existingTickets = await GetAllTicketsAsync();

            using (var conn = new SqlConnection(ConnectionString))
            {
                await conn.OpenAsync();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var updatedTicket in tickets)
                        {
                            // Buscar el ticket existente
                            var existingTicket = existingTickets.FirstOrDefault(x => x.Id == updatedTicket.Id);
                            if (existingTicket == null)
                            {
                                throw new Exception($"Ticket con ID {updatedTicket.Id} no encontrado");
                            }

                            // Validar cambios en el lote (OP)
                            if (existingTicket.OP != updatedTicket.OP)
                            {
                                // Verificar si el nuevo lote ya existe para otra orden
                                var loteExists = await conn.ExecuteScalarAsync<int>(
                                    @"SELECT 1 FROM Orden_Produccion 
                              WHERE Lote = @Lote AND Orden != @Orden",
                                    new
                                    {
                                        Lote = updatedTicket.OP,
                                        Orden = updatedTicket.OpSap
                                    },
                                    transaction);

                                if (loteExists == 1)
                                {
                                    throw new Exception($"El lote {updatedTicket.OP} ya está asignado a otra orden");
                                }
                            }

                            // Validar cambios en la orden (OpSap)
                            if (existingTicket.OpSap != updatedTicket.OpSap)
                            {
                                // Verificar si la orden ya existe con diferente lote
                                var ordenExists = await conn.ExecuteScalarAsync<int>(
                                    @"SELECT 1 FROM Orden_Produccion 
                              WHERE Orden = @Orden AND Lote != @Lote",
                                    new
                                    {
                                        Orden = updatedTicket.OpSap,
                                        Lote = updatedTicket.OP
                                    },
                                    transaction);

                                if (ordenExists == 1)
                                {
                                    throw new Exception($"La orden {updatedTicket.OpSap} ya está asignada a otro lote");
                                }
                            }

                            // Manejar cambios en el flag IsDouble
                            bool wasDouble = existingTicket.IsDouble;
                            bool isNowDouble = updatedTicket.IsDouble;

                            // Si se cambia de no-doble a doble
                            if (!wasDouble && isNowDouble)
                            {
                                updatedTicket.Mezclas = (int)Math.Ceiling(updatedTicket.Mezclas / 2.0);
                            }
                            // Si se cambia de doble a no-doble
                            else if (wasDouble && !isNowDouble)
                            {
                                updatedTicket.Mezclas = updatedTicket.Mezclas * 2;
                            }

                            // Actualizar el ticket en la base de datos
                            await conn.ExecuteAsync(
                                @"UPDATE [dbo].[Orden_Produccion] 
                          SET Descripcion = @Descripcion,
                              Diametro = @Diametro,
                              NoMezcla = @Mezclas,
                              Seca = @Seca,
                              Binder = @Binder,
                              IsDouble = @IsDouble,
                              Lote = @OP,
                              Orden = @OpSap
                          WHERE Id = @Id",
                                new
                                {
                                    updatedTicket.Descripcion,
                                    updatedTicket.Diametro,
                                    Mezclas = updatedTicket.Mezclas,
                                    updatedTicket.Seca,
                                    updatedTicket.Binder,
                                    updatedTicket.IsDouble,
                                    OP = updatedTicket.OP,
                                    OpSap = updatedTicket.OpSap,
                                    updatedTicket.Id
                                },
                                transaction);
                        }

                        await transaction.CommitAsync();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        throw new Exception($"Error al actualizar tickets: {ex.Message}", ex);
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
        public async Task<IEnumerable<ViewTickets>> GetTicketsByLoteOrOrdenAsync(int searchValue)
        {
            try
            {
                string sql = @"
            SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble,Fecha_Registro
            FROM ViewTicket
            WHERE (OP = @SearchValue OR OPSAP = @SearchValue) ";

                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<ViewTickets>(sql, new { SearchValue = searchValue });
                }
            }
            catch (Exception ex)
            {
                // Manejar la excepción
                throw new Exception("Error al buscar por lote o por orden.", ex);
            }
        }
        public async Task<IEnumerable<ViewTickets>> BuscarPorLoteOOrdenAsync(int valorBusqueda)
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    string sql = @"
                        SELECT Id, Item, Lote, Orden, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, EsDoble,Fecha_Registro
                        FROM Tickets
                        WHERE (Lote = @ValorBusqueda OR Orden = @ValorBusqueda)";

                    return await dbConn.QueryAsync<ViewTickets>(sql, new { ValorBusqueda = valorBusqueda });
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al buscar tickets por lote o por orden.", ex);
            }
        }
        //filtro rango de fechas
        public async Task<IEnumerable<ViewTickets>> GetTicketsByDateRangeAsync(DateOnly startDate, DateOnly endDate)
        {
            try
            {
                string sql = @"
            SELECT Id, Item, OP, OPSAP, Descripcion, Diametro, Mezclas, Seca, TotalSeca, Binder, TotalBinder, IsDouble,Fecha_Registro
            FROM ViewTicket
            WHERE CAST(Fecha_Registro AS DATE) BETWEEN @StartDate AND @EndDate";

                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    return await dbConn.QueryAsync<ViewTickets>(sql, new
                    {
                        StartDate = startDate.ToString("yyyy-MM-dd"),
                        EndDate = endDate.ToString("yyyy-MM-dd")
                    });
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al buscar tickets por rango de fechas.", ex);
            }
        }
        public async Task<bool> DesbloquearTicketIndividualAsync(int noTicket, int ordenSap, int lote)
        {
            const string sql = @"
        UPDATE TicketMaterialTrace 
        SET Estatus = 0,
            FechaHora = GETDATE()
        WHERE 
            NoTicket = @NoTicket
            AND Orden = @Orden
            AND Lote = @Lote";

            using (var conexion = new SqlConnection(ConnectionString))
            {
                var parametros = new
                {
                    NoTicket = noTicket,
                    Orden = ordenSap,
                    Lote = lote
                };

                int affectedRows = await conexion.ExecuteAsync(sql, parametros);
                return affectedRows > 0;
            }
        }

        public async Task<bool> bloquearTicketIndividualAsync(int noTicket, int ordenSap, int lote)
        {
            const string sql = @"
    UPDATE TicketMaterialTrace 
    SET Estatus = 1,
        FechaHora = GETDATE()
    WHERE 
        NoTicket = @NoTicket
        AND Orden = @Orden
        AND Lote = @Lote";

            using (var conexion = new SqlConnection(ConnectionString))
            {
                var parametros = new
                {
                    NoTicket = noTicket,
                    Orden = ordenSap,
                    Lote = lote
                };

                int affectedRows = await conexion.ExecuteAsync(sql, parametros);
                return affectedRows > 0;
            }
        }

        public async Task<IEnumerable<TicketStatusUpdate>> GetTicketStatusUpdatesAsync()
        {
            try
            {
                using (var dbConn = new SqlConnection(ConnectionString))
                {
                    // Consulta optimizada para obtener solo cambios recientes de estado
                    var query = @"
                SELECT 
                    tmt.Id,
                    tmt.Estatus
                FROM TicketMaterialTrace tmt
                WHERE tmt.FechaHora > DATEADD(second, -30, GETDATE())
                UNION
                SELECT 
                    vt.Id,
                    ISNULL(tmt.Estatus, 0) AS Estatus
                FROM ViewTicket vt
                LEFT JOIN TicketMaterialTrace tmt ON tmt.Lote = vt.OP AND tmt.Orden = vt.OpSap
                WHERE vt.Fecha_Registro > DATEADD(second, -30, GETDATE())";

                    return await dbConn.QueryAsync<TicketStatusUpdate>(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener actualizaciones de estado: {ex.Message}");
                return Enumerable.Empty<TicketStatusUpdate>();
            }
        }
        // Clase DTO para el status update
        public class TicketStatusUpdate
        {
            public int Id { get; set; }
            public int Estatus { get; set; }
        }
    }
}
