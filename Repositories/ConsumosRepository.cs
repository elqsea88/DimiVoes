using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DimiVoestalpine.Repositories
{
    public class ConsumoRepository
    {
        private readonly string _connectionString;

        public ConsumoRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> RegistrarConsumo(ConsumoModel consumo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"INSERT INTO Consumos 
                 (turno, trefiladora, numero_empleado, operador, tipo_reporte,
                  orden, carga, material, cantidad, unidad, fecha, observaciones, modulo) 
                 VALUES (@Turno, @Trefiladora, @NumeroEmpleado, @Operador, @TipoReporte,
                         @Orden, @Carga, @Material, @Cantidad, @Unidad, @Fecha, @Observaciones, @Modulo);
                 SELECT CAST(SCOPE_IDENTITY() as int);";

            return await dbConn.ExecuteScalarAsync<int>(query, new
            {
                consumo.Turno,
                consumo.Trefiladora,
                consumo.NumeroEmpleado,
                consumo.Operador,
                consumo.TipoReporte,
                consumo.Orden,
                consumo.Carga,
                consumo.Material,
                consumo.Cantidad,
                Unidad = "KG", // Siempre será KG según el formulario
                consumo.Fecha,
                consumo.Observaciones,
                consumo.Modulo
            });
        }

        public async Task<IEnumerable<ConsumoModel>> ObtenerConsumosPorFecha(DateTime fecha)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    id as Id,
                    turno as Turno,
                    trefiladora as Trefiladora,
                    numero_empleado as NumeroEmpleado,
                    operador as Operador,
                    tipo_reporte as TipoReporte,
                    orden as Orden,
                    carga as Carga,
                    material as Material,
                    cantidad as Cantidad,
                    unidad as Unidad,
                    fecha as Fecha,
                    observaciones as Observaciones,
                    modulo as Modulo
                 FROM Consumos
                 WHERE CONVERT(date, fecha) = @Fecha
                 ORDER BY fecha DESC";

            return await dbConn.QueryAsync<ConsumoModel>(query, new { Fecha = fecha.Date });
        }

        public async Task<IEnumerable<ConsumoModel>> ObtenerConsumosPorModulo(string modulo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    id as Id,
                    turno as Turno,
                    trefiladora as Trefiladora,
                    numero_empleado as NumeroEmpleado,
                    operador as Operador,
                    tipo_reporte as TipoReporte,
                    orden as Orden,
                    carga as Carga,
                    material as Material,
                    cantidad as Cantidad,
                    unidad as Unidad,
                    fecha as Fecha,
                    observaciones as Observaciones,
                    modulo as Modulo
                 FROM Consumos
                 WHERE modulo = @Modulo
                 ORDER BY fecha DESC";

            return await dbConn.QueryAsync<ConsumoModel>(query, new { Modulo = modulo });
        }

        public async Task<IEnumerable<ConsumoModel>> ObtenerConsumosPorRangoFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    id as Id,
                    turno as Turno,
                    trefiladora as Trefiladora,
                    numero_empleado as NumeroEmpleado,
                    operador as Operador,
                    tipo_reporte as TipoReporte,
                    orden as Orden,
                    carga as Carga,
                    material as Material,
                    cantidad as Cantidad,
                    unidad as Unidad,
                    fecha as Fecha,
                    observaciones as Observaciones,
                    modulo as Modulo
                 FROM Consumos
                 WHERE CONVERT(date, fecha) BETWEEN @FechaInicio AND @FechaFin
                 ORDER BY fecha DESC";

            return await dbConn.QueryAsync<ConsumoModel>(query, new
            {
                FechaInicio = fechaInicio.Date,
                FechaFin = fechaFin.Date
            });
        }

        public async Task<bool> EliminarConsumo(int id)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var affectedRows = await dbConn.ExecuteAsync(
                "DELETE FROM Consumos WHERE id = @Id",
                new { Id = id });

            return affectedRows > 0;
        }

        public async Task<ConsumoModel> ObtenerConsumoPorId(int id)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    id as Id,
                    turno as Turno,
                    trefiladora as Trefiladora,
                    numero_empleado as NumeroEmpleado,
                    operador as Operador,
                    tipo_reporte as TipoReporte,
                    orden as Orden,
                    carga as Carga,
                    material as Material,
                    cantidad as Cantidad,
                    unidad as Unidad,
                    fecha as Fecha,
                    observaciones as Observaciones,
                    modulo as Modulo
                 FROM Consumos
                 WHERE id = @Id";

            return await dbConn.QueryFirstOrDefaultAsync<ConsumoModel>(query, new { Id = id });
        }

        public async Task ActualizarConsumo(ConsumoModel consumo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"UPDATE Consumos SET 
                    turno = @Turno,
                    trefiladora = @Trefiladora,
                    numero_empleado = @NumeroEmpleado,
                    operador = @Operador,
                    tipo_reporte = @TipoReporte,
                    orden = @Orden,
                    carga = @Carga,
                    material = @Material,
                    cantidad = @Cantidad,
                    unidad = @Unidad,
                    fecha = @Fecha,
                    observaciones = @Observaciones,
                    modulo = @Modulo
                 WHERE id = @Id";

            await dbConn.ExecuteAsync(query, new
            {
                consumo.Id,
                consumo.Turno,
                consumo.Trefiladora,
                consumo.NumeroEmpleado,
                consumo.Operador,
                consumo.TipoReporte,
                consumo.Orden,
                consumo.Carga,
                consumo.Material,
                consumo.Cantidad,
                consumo.Unidad,
                consumo.Fecha,
                consumo.Observaciones,
                consumo.Modulo
            });
        }

        public async Task<IEnumerable<ConsumoResumen>> ObtenerResumenConsumosPorModulo(DateTime fechaInicio, DateTime fechaFin)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    modulo as Modulo,
                    material as Material,
                    SUM(cantidad) as Total,
                    unidad as Unidad
                 FROM Consumos
                 WHERE CONVERT(date, fecha) BETWEEN @FechaInicio AND @FechaFin
                 GROUP BY modulo, material, unidad
                 ORDER BY modulo, material";

            return await dbConn.QueryAsync<ConsumoResumen>(query, new
            {
                FechaInicio = fechaInicio.Date,
                FechaFin = fechaFin.Date
            });
        }
    }

    public class ConsumoModel
    {
        public int Id { get; set; }
        public string Turno { get; set; }
        public string Trefiladora { get; set; }
        public string NumeroEmpleado { get; set; }
        public string Operador { get; set; }
        public string TipoReporte { get; set; }
        public string Orden { get; set; }
        public string Carga { get; set; }
        public string Material { get; set; }
        public decimal Cantidad { get; set; }
        public string Unidad { get; set; }
        public DateTime Fecha { get; set; }
        public string Observaciones { get; set; }
        public string Modulo { get; set; }
    }

    public class ConsumoResumen
    {
        public string Modulo { get; set; }
        public string Material { get; set; }
        public decimal Total { get; set; }
        public string Unidad { get; set; }
    }
}