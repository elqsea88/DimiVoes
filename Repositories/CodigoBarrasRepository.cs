using Dapper;
using DimiVoestalpine.Domain.Entities;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;

namespace DimiVoestalpine.Repositories
{
    public class CodigoBarrasRepository
    {
        private readonly string _connectionString;

        public CodigoBarrasRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<bool> ActualizarDocumento(
            int documentoId,
            string codigo,
            string linea,
            List<FileUploadModel> filesToUpload)
        {
            var registrosInsertados = 0;

            using (var conn = new SqlConnection(_connectionString)) // asume que tienes _connectionString
            {
                await conn.OpenAsync();

                foreach (FileUploadModel file in filesToUpload)
                {
                    // Validar que tenga categoría
                    if (!file.CategoriaId.HasValue)
                        throw new InvalidOperationException($"El archivo {file.FileName} no tiene CategoriaId.");

                    // 1) Verificar si YA existe un documento con esa combinación
                    var existe = await ExisteDocumentoAsync(
                        conn,
                        codigo,
                        linea,
                        file.FileName,
                        file.CategoriaId.Value,
                        documentoIdExcluir: documentoId
                    );

                    if (existe)
                    {
                        // Marcarlo como existente para que arriba puedas mandar el mensaje
                        file.EsExistente = true;
                        // No insertamos nada ACTUALIZAMOS
                        await ActualizarDocumento(documentoId, file.Descripcion);
                        continue;
                    }
                    else
                    {
                        await EliminarDocumento(documentoId);
                    }
                    file.EsExistente = false;

                    // 2) (Opcional) Obtener o crear el registro en CodigosBarras
                    var codigoBarrasId = await ObtenerOCrearCodigoBarrasIdAsync(conn, codigo, linea, file.Descripcion);

                    // 3) Insertar el documento
                    await RegistrarDocumento(codigoBarrasId, file);
                    registrosInsertados++;
                }
            }

            return registrosInsertados > 0;
        }





        public async Task<int> RegistrarCodigoBarras(string codigo, string descripcion = null, string linea = null)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            // Verificar si el código ya existe
            var codigoExistente = await dbConn.QueryFirstOrDefaultAsync<int?>(
                "SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo",
                new { Codigo = codigo });

            if (codigoExistente.HasValue)
            {
                // Si existe, actualizar descripción y línea si se proporcionaron
                if (!string.IsNullOrWhiteSpace(descripcion) || !string.IsNullOrWhiteSpace(linea))
                {
                    await dbConn.ExecuteAsync(
                        "UPDATE CodigosBarras SET descripcion = ISNULL(@Descripcion, descripcion), " +
                        "linea_produccion = ISNULL(@Linea, linea_produccion), " +
                        "fecha_actualizacion = GETDATE() WHERE id = @Id",
                        new { Id = codigoExistente.Value, Descripcion = descripcion, Linea = linea });
                }
                return codigoExistente.Value;
            }

            // Si no existe, crear nuevo registro
            var query = @"INSERT INTO CodigosBarras (codigo_barras, descripcion, linea_produccion) 
                 VALUES (@Codigo, @Descripcion, @Linea);
                 SELECT CAST(SCOPE_IDENTITY() as int);";

            return await dbConn.ExecuteScalarAsync<int>(query, new
            {
                Codigo = codigo,
                Descripcion = descripcion,
                Linea = linea
            });
        }

        // Método renombrado (antes SubirDocumento)
        public async Task<int> RegistrarDocumento(int codigoBarrasId, FileUploadModel file)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            // Intentar insertar; si ya existe un registro con la misma combinación
            // (codigo_barras_id + nombre_archivo + categoria_id), actualizar en su lugar
            // tipo_archivo, nombre_archivo, ruta_archivo y descripcion.
            var query = @"IF EXISTS (
                    SELECT 1
                    FROM Documentos
                    WHERE codigo_barras_id = @CodigoBarrasId    
                      AND categoria_id     = @CategoriaId)
                BEGIN
                    UPDATE Documentos
                    SET nombre_archivo = @NombreArchivo,
                        ruta_archivo  = @RutaArchivo,
                        descripcion   = @Descripcion,
                        fecha_subida  = GETDATE()
                    WHERE codigo_barras_id = @CodigoBarrasId
                      AND categoria_id     = @CategoriaId;

                    SELECT id
                    FROM Documentos
                    WHERE codigo_barras_id = @CodigoBarrasId
                      AND nombre_archivo   = @NombreArchivo
                      AND categoria_id     = @CategoriaId;
                END
                ELSE
                BEGIN
                    INSERT INTO Documentos 
                         (codigo_barras_id, tipo_archivo, nombre_archivo, 
                          ruta_archivo, descripcion, categoria_id) 
                    VALUES (@CodigoBarrasId, @TipoArchivo, @NombreArchivo, 
                            @RutaArchivo, @Descripcion, @CategoriaId);

                    SELECT CAST(SCOPE_IDENTITY() as int);
                END";

            var tipoArchivo = Path.GetExtension(file.FileName).ToLower() switch
            {
                ".pdf" => "pdf",
                ".jpg" or ".jpeg" or ".png" or ".gif" => "imagen",
                ".doc" or ".docx" => "doc",
                _ => "otro"
            };

            return await dbConn.ExecuteScalarAsync<int>(query, new
            {
                CodigoBarrasId = codigoBarrasId,
                TipoArchivo = tipoArchivo,
                NombreArchivo = file.FileName,
                RutaArchivo = file.TempFilePath,
                Descripcion = file.Descripcion,
                CategoriaId = file.CategoriaId
            });
        }

        public async Task<int> RegistrarDocumentoMasivo(int codigoBarrasId, FileUploadModel file)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            // Intentar insertar; si ya existe un registro con la misma combinación
            // (codigo_barras_id + nombre_archivo + categoria_id), actualizar en su lugar
            // tipo_archivo, nombre_archivo, ruta_archivo y descripcion.
            var query = @"IF EXISTS (
                    SELECT 1
                    FROM Documentos
                    WHERE codigo_barras_id = @CodigoBarrasId
                        AND nombre_archivo = @NombreArchivo
                        AND categoria_id     = @CategoriaId)
                BEGIN
                    UPDATE Documentos
                    SET nombre_archivo = @NombreArchivo,
                        ruta_archivo  = @RutaArchivo,
                        descripcion   = @Descripcion,
                        fecha_subida  = GETDATE()
                    WHERE codigo_barras_id = @CodigoBarrasId
                      AND nombre_archivo = @NombreArchivo
                      AND categoria_id     = @CategoriaId;

                    SELECT id
                    FROM Documentos
                    WHERE codigo_barras_id = @CodigoBarrasId
                      AND nombre_archivo   = @NombreArchivo
                      AND categoria_id     = @CategoriaId;
                END
                ELSE
                BEGIN
                    INSERT INTO Documentos 
                         (codigo_barras_id, tipo_archivo, nombre_archivo, 
                          ruta_archivo, descripcion, categoria_id) 
                    VALUES (@CodigoBarrasId, @TipoArchivo, @NombreArchivo, 
                            @RutaArchivo, @Descripcion, @CategoriaId);

                    SELECT CAST(SCOPE_IDENTITY() as int);
                END";

            var tipoArchivo = Path.GetExtension(file.FileName).ToLower() switch
            {
                ".pdf" => "pdf",
                ".jpg" or ".jpeg" or ".png" or ".gif" => "imagen",
                ".doc" or ".docx" => "doc",
                _ => "otro"
            };

            return await dbConn.ExecuteScalarAsync<int>(query, new
            {
                CodigoBarrasId = codigoBarrasId,
                TipoArchivo = tipoArchivo,
                NombreArchivo = file.FileName,
                RutaArchivo = file.TempFilePath,
                Descripcion = file.Descripcion,
                CategoriaId = file.CategoriaId
            });
        }

        public async Task<IEnumerable<DocumentoViewModel>> ObtenerDocumentosPorCodigo(string codigoBarras)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
        d.id, 
        d.nombre_archivo AS Title, 
        d.descripcion AS Description,
        d.ruta_archivo AS FilePath, 
        d.tipo_archivo AS TipoDocumento,
        d.categoria_id AS CategoriaId,
        cat.nombre AS CategoriaNombre,
        cb.linea_produccion as Linea
    FROM Documentos d
    INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
    LEFT JOIN CategoriasDocumentos cat ON d.categoria_id = cat.id
    WHERE cb.codigo_barras = @Codigo
    ORDER BY d.fecha_subida DESC";

            var resultados = await dbConn.QueryAsync<DocumentoViewModel>(query, new { Codigo = codigoBarras });

            return resultados.Where(d => File.Exists(d.FilePath));
        }

        public async Task<bool> EliminarDocumento(int documentoId)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            // 1) Obtener la ruta del archivo del documento a eliminar
            var filePath = await dbConn.ExecuteScalarAsync<string>(
                "SELECT ruta_archivo FROM Documentos WHERE id = @Id",
                new { Id = documentoId });

            // Si no hay registro, no hay nada que borrar
            if (filePath == null)
                return false;

            // 2) Verificar cuántos documentos usan esa misma ruta (aparte del actual)
            var referencias = await dbConn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) 
          FROM Documentos 
          WHERE ruta_archivo = @Ruta 
            AND id <> @Id",
                new { Ruta = filePath, Id = documentoId });

            // 3) Solo borrar el archivo físico si NADIE más lo está usando
            if (referencias == 0 &&
                !string.IsNullOrEmpty(filePath) &&
                File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            // 4) Borrar siempre el registro de Documentos
            var affectedRows = await dbConn.ExecuteAsync(
                "DELETE FROM Documentos WHERE id = @Id",
                new { Id = documentoId });

            return affectedRows > 0;
        }


        public async Task<bool> CodigoExiste(string codigo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            return await dbConn.ExecuteScalarAsync<bool>(
                "SELECT 1 FROM CodigosBarras WHERE codigo_barras = @Codigo",
                new { Codigo = codigo });
        }

        private string DeterminarTipoArchivo(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "pdf",
                ".jpg" or ".jpeg" or ".png" or ".gif" => "imagen",
                ".doc" or ".docx" => "doc",
                _ => "otro"
            };
        }

        public async Task<List<DocumentoRegistro>> ObtenerTodosLosDocumentos()
        {
            using var connection = new SqlConnection(_connectionString);
            var query = @"
        SELECT 
            d.id AS Id,
            cb.codigo_barras AS Codigo,
            d.descripcion AS Descripcion,
            cb.linea_produccion AS Linea,
            d.fecha_subida AS FechaCreacion,
            d.nombre_archivo AS NombreArchivo,
            d.tipo_archivo AS TipoArchivo,
            d.ruta_archivo AS RutaArchivo,
            d.categoria_id AS CategoriaId,
            cat.nombre AS CategoriaNombre
        FROM Documentos d
        INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
        LEFT JOIN CategoriasDocumentos cat ON d.categoria_id = cat.id
        WHERE cb.activo = 1
    ";

            return (await connection.QueryAsync<DocumentoRegistro>(query)).ToList();
        }

        /// <summary>
        /// Elimina todos los registros de Documentos asociados a un código de barras
        /// específico (por su id en CodigosBarras), sin tocar los archivos físicos.
        /// </summary>
        public async Task EliminarDocumentosPorCodigoId(int codigoBarrasId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "DELETE FROM Documentos WHERE codigo_barras_id = @CodigoId";
            await connection.ExecuteAsync(sql, new { CodigoId = codigoBarrasId });
        }

        public async Task EliminarDocumentoPorCodigoYNombre(string codigo, string nombreArchivo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            // Consulta para eliminar documentos filtrando por codigo y nombreArchivo
            var sql = @"
        DELETE d
        FROM Documentos d
        INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
        WHERE cb.codigo_barras = @Codigo
          AND d.nombre_archivo = @NombreArchivo";

            await dbConn.ExecuteAsync(sql, new { Codigo = codigo, NombreArchivo = nombreArchivo });
        }

        /// <summary>
        /// Elimina todos los documentos asociados a una combinación específica de
        /// código de barras + línea de producción (sin eliminar el código en sí).
        /// </summary>
        public async Task EliminarDocumentosPorCodigoYLinea(string codigo, string linea)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var codigoId = await connection.ExecuteScalarAsync<int?>(
                "SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo AND linea_produccion = @Linea",
                new { Codigo = codigo, Linea = linea });

            if (!codigoId.HasValue)
                return;

            await connection.ExecuteAsync(
                "DELETE FROM Documentos WHERE codigo_barras_id = @CodigoId",
                new { CodigoId = codigoId.Value });
        }

        public async Task<bool> EliminarCodigoDeBarrasYDocumentos(string codigo)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Obtener id del código de barras
                var codigoId = await connection.ExecuteScalarAsync<int?>(
                    "SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo",
                    new { Codigo = codigo },
                    transaction);

                if (!codigoId.HasValue)
                    return false;

                // Obtener las rutas de los archivos
                var rutasArchivos = await connection.QueryAsync<string>(
                    "SELECT ruta_archivo FROM Documentos WHERE codigo_barras_id = @CodigoId",
                    new { CodigoId = codigoId.Value },
                    transaction);

                // Eliminar documentos asociados
                await connection.ExecuteAsync(
                    "DELETE FROM Documentos WHERE codigo_barras_id = @CodigoId",
                    new { CodigoId = codigoId.Value },
                    transaction);

                // Eliminar código de barras
                var affectedRows = await connection.ExecuteAsync(
                    "DELETE FROM CodigosBarras WHERE id = @CodigoId",
                    new { CodigoId = codigoId.Value },
                    transaction);

                // Commit de la transacción
                await transaction.CommitAsync();

                // Eliminar archivos físicos después del commit
                foreach (var ruta in rutasArchivos)
                {
                    if (File.Exists(ruta))
                    {
                        File.Delete(ruta);
                    }
                }

                return affectedRows > 0;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> EliminarDocumentoPorRuta(string rutaArchivo)
        {
            using var connection = new SqlConnection(_connectionString);
            var query = "DELETE FROM Documentos WHERE ruta_archivo = @RutaArchivo";
            var affectedRows = await connection.ExecuteAsync(query, new { RutaArchivo = rutaArchivo });
            return affectedRows > 0;
        }

        // Método para eliminar un código de barras y todos sus documentos
        public async Task<bool> EliminarCodigoBarrasYDocumentos(string codigoBarras)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                // Primero eliminar los documentos asociados
                var deleteDocsQuery = @"
                DELETE FROM Documentos 
                WHERE codigo_barras_id IN (SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo)";
                await connection.ExecuteAsync(deleteDocsQuery, new { Codigo = codigoBarras }, transaction);

                // Luego eliminar el código de barras
                var deleteCodigoQuery = "DELETE FROM CodigosBarras WHERE codigo_barras = @Codigo";
                var affectedRows = await connection.ExecuteAsync(deleteCodigoQuery, new { Codigo = codigoBarras }, transaction);

                transaction.Commit();
                return affectedRows > 0;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        // En CodigoBarrasRepository
        public async Task<int> ObtenerIdCodigoBarras(string codigo)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            return await dbConn.ExecuteScalarAsync<int>(
                "SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo",
                new { Codigo = codigo });
        }

        public async Task ActualizarDescripcion(int codigoId, string descripcion)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            await dbConn.ExecuteAsync(
                "UPDATE CodigosBarras SET descripcion = @Descripcion WHERE id = @Id",
                new { Id = codigoId, Descripcion = descripcion });
        }

        public async Task RegistrarEscaneo(string codigoBarras, string dispositivo = null, string ubicacion = null, string usuario = null)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var codigoId = await dbConn.ExecuteScalarAsync<int?>(
                "SELECT id FROM CodigosBarras WHERE codigo_barras = @Codigo",
                new { Codigo = codigoBarras });

            if (!codigoId.HasValue)
            {
                codigoId = await RegistrarCodigoBarras(codigoBarras);
            }

            var query = @"INSERT INTO HistorialEscaneos 
                 (codigo_barras_id, codigo_barras_escaneado, dispositivo, ubicacion, usuario) 
                 VALUES (@CodigoBarrasId, @CodigoBarrasEscaneado, @Dispositivo, @Ubicacion, @Usuario)";

            await dbConn.ExecuteAsync(query, new
            {
                CodigoBarrasId = codigoId.Value,
                CodigoBarrasEscaneado = codigoBarras, // Guardamos el código escaneado directamente
                Dispositivo = dispositivo ?? "Escáner web",
                Ubicacion = ubicacion ?? "Ubicación desconocida",
                Usuario = usuario ?? "Usuario anónimo"
            });
        }

        public async Task<IEnumerable<HistorialEscaneo>> ObtenerHistorialPorCodigo(string codigoBarras)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT 
                    h.codigo_barras_escaneado as CodigoBarras,
                    h.fecha_escaneo as FechaEscaneo, 
                    h.dispositivo as Dispositivo, 
                    h.ubicacion as Ubicacion, 
                    h.usuario as Usuario
                 FROM HistorialEscaneos h
                 WHERE h.codigo_barras_escaneado = @Codigo
                 ORDER BY h.fecha_escaneo DESC";

            return await dbConn.QueryAsync<HistorialEscaneo>(query, new { Codigo = codigoBarras });
        }

        public async Task<IEnumerable<HistorialEscaneo>> ObtenerHistorialReciente(int cantidad = 10)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"WITH UltimosEscaneos AS (
                    SELECT 
                        h.codigo_barras_escaneado as CodigoBarras,
                        h.fecha_escaneo as FechaEscaneo, 
                        h.dispositivo as Dispositivo, 
                        h.ubicacion as Ubicacion, 
                        h.usuario as Usuario,
                        ROW_NUMBER() OVER (PARTITION BY h.codigo_barras_escaneado ORDER BY h.fecha_escaneo DESC) as RowNum
                    FROM HistorialEscaneos h
                )
                SELECT TOP (@Cantidad)
                    CodigoBarras,
                    FechaEscaneo,
                    Dispositivo,
                    Ubicacion,
                    Usuario
                FROM UltimosEscaneos
                WHERE RowNum = 1
                ORDER BY FechaEscaneo DESC";

            return await dbConn.QueryAsync<HistorialEscaneo>(query, new { Cantidad = cantidad });
        }

        public async Task ActualizarDocumento(int documentoId, string descripcion)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            await dbConn.ExecuteAsync(
                "UPDATE Documentos SET descripcion = @Descripcion, " +
                " fecha_subida = GETDATE() " +
                "WHERE id = @Id",
                new { Id = documentoId, Descripcion = descripcion });
        }

        public async Task<List<CategoriaDocumento>> ObtenerCategorias()
        {
            using var dbConn = new SqlConnection(_connectionString);
            return (await dbConn.QueryAsync<CategoriaDocumento>("SELECT id, nombre, descripcion FROM CategoriasDocumentos ORDER BY nombre")).ToList();
        }

        public async Task<int> ContarDocumentosPorCodigo(string codigoBarras)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            return await dbConn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM Documentos d
          INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
          WHERE cb.codigo_barras = @Codigo",
                new { Codigo = codigoBarras });
        }

        public async Task<bool> EliminarDocumentoYVerificarCodigo(string rutaArchivo)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Obtener información del documento
                var docInfo = await connection.QueryFirstOrDefaultAsync<(
                    int CodigoBarrasId,
                    string CodigoBarras
                )>(
                    @"SELECT d.codigo_barras_id as CodigoBarrasId, cb.codigo_barras as CodigoBarras
              FROM Documentos d
              INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
              WHERE d.ruta_archivo = @RutaArchivo",
                    new { RutaArchivo = rutaArchivo },
                    transaction
                );

                if (docInfo == default) return false;

                // 2. Eliminar el documento
                await connection.ExecuteAsync(
                    "DELETE FROM Documentos WHERE ruta_archivo = @RutaArchivo",
                    new { RutaArchivo = rutaArchivo },
                    transaction
                );

                // 3. Verificar si quedan más documentos
                var documentosRestantes = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM Documentos WHERE codigo_barras_id = @CodigoBarrasId",
                    new { CodigoBarrasId = docInfo.CodigoBarrasId },
                    transaction
                );

                // 4. Si no quedan documentos, eliminar el código de barras
                if (documentosRestantes == 0)
                {
                    await connection.ExecuteAsync(
                        "DELETE FROM CodigosBarras WHERE id = @Id",
                        new { Id = docInfo.CodigoBarrasId },
                        transaction
                    );
                }

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> EliminarDocumentoYVerificarCodigoPorId(int documentoId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Obtener información del documento
                var docInfo = await connection.QueryFirstOrDefaultAsync<(
                    int CodigoBarrasId,
                    string CodigoBarras
                )>(
                    @"SELECT d.codigo_barras_id as CodigoBarrasId, cb.codigo_barras as CodigoBarras
              FROM Documentos d
              INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
              WHERE d.id = @DocumentoId",
                    new { DocumentoId = documentoId },
                    transaction
                );

                if (docInfo == default) return false;

                // 2. Eliminar el documento
                await connection.ExecuteAsync(
                    "DELETE FROM Documentos WHERE id = @DocumentoId",
                    new { DocumentoId = documentoId },
                    transaction
                );

                // 3. Verificar si quedan más documentos
                var documentosRestantes = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM Documentos WHERE codigo_barras_id = @CodigoBarrasId",
                    new { CodigoBarrasId = docInfo.CodigoBarrasId },
                    transaction
                );

                // 4. Si no quedan documentos, eliminar el código de barras
                if (documentosRestantes == 0)
                {
                    await connection.ExecuteAsync(
                        "DELETE FROM CodigosBarras WHERE id = @Id",
                        new { Id = docInfo.CodigoBarrasId },
                        transaction
                    );
                }

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> ValidarCodigoPerteneceALinea(string codigoBarras, string lineaEsperada)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT linea_produccion 
                  FROM CodigosBarras 
                  WHERE codigo_barras = @Codigo";

            var lineaActual = await dbConn.ExecuteScalarAsync<string>(query, new { Codigo = codigoBarras });

            // Si no tiene línea asignada o coincide con la esperada, es válido
            return string.IsNullOrEmpty(lineaActual) || lineaActual == lineaEsperada;
        }

        // En CodigoBarrasRepository.cs agrega este método
        public async Task<(string Codigo, int Conteo, string Descripcion, string LineaEmpaque)> ObtenerUltimoRegistro()
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"
        SELECT TOP 1 
            codigo AS Codigo, 
            conteo AS Conteo, 
            descripcion AS Descripcion, 
            linea_empaque AS LineaEmpaque
        FROM ultimos_registros 
        ORDER BY id DESC";

            return await dbConn.QueryFirstOrDefaultAsync<(string, int, string, string)>(query);
        }

        // En CodigoBarrasRepository.cs
        public async Task<string> ObtenerLineaCodigo(string codigoBarras)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT linea_produccion 
                  FROM CodigosBarras 
                  WHERE codigo_barras = @Codigo";

            return await dbConn.ExecuteScalarAsync<string>(query, new { Codigo = codigoBarras });
        }

        // 1. Método para obtener el último registro completo de ultimos_registros - CORREGIDO
        public async Task<(string Codigo, string Scandos, int Estado)> ObtenerUltimoRegistroCompleto(int linea)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();
            string query = string.Empty;
            if (linea == 1)
            {
                query = @"
                SELECT TOP 1 
                    codigo AS Codigo, 
                    scandos AS Scandos, 
                    estado AS Estado
                FROM ultimos_registros 
                where codigo <> 0
                ORDER BY id DESC";
            }
            else
            {
                query = @"
                SELECT TOP 1 
                    codigo2 AS Codigo, 
                    scandos2 AS Scandos, 
                    estado2 AS Estado
                FROM ultimos_registros 
                where codigo2 <> 0
                ORDER BY id DESC";
            }

            return await dbConn.QueryFirstOrDefaultAsync<(string, string, int)>(query);
        }

        // 2. Método para verificar el estado del check - CORREGIDO
        public async Task<int> ObtenerCheckUltimoRegistro()
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"SELECT TOP 1 [check] FROM ultimos_registros ORDER BY id DESC";

            var result = await dbConn.ExecuteScalarAsync<int?>(query);
            return result ?? 0;
        }

        // 5. Método para insertar o actualizar en ultimos_registros - CORREGIDO
        public async Task<int> InsertarUltimoRegistro(string codigo, string scandos, int check = 0)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"
        INSERT INTO ultimos_registros (codigo, scandos, [check], fecha_creacion) 
        VALUES (@Codigo, @Scandos, @Check, GETDATE());
        SELECT CAST(SCOPE_IDENTITY() as int);";

            return await dbConn.ExecuteScalarAsync<int>(query, new
            {
                Codigo = codigo,
                Scandos = scandos,
                Check = check
            });
        }

        // 6. Método para actualizar el check del último registro - CORREGIDO
        public async Task<bool> ActualizarCheckUltimoRegistro(int check)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"
        UPDATE TOP (1) ultimos_registros 
        SET [check] = @Check 
        WHERE id = (SELECT TOP 1 id FROM ultimos_registros ORDER BY id DESC)";

            var affectedRows = await dbConn.ExecuteAsync(query, new { Check = check });
            return affectedRows > 0;
        }

        // En CodigoBarrasRepository - Método para verificar cambios específicos
        public async Task<(bool HayCambios, string Codigo, string Scandos)> VerificarCambiosEnUltimoRegistro(string ultimoCodigo, string ultimoScandos, int linea)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();
            string query = string.Empty;
            if (linea == 1)
                query = @"SELECT TOP 1 codigo, scandos FROM ultimos_registros where codigo <> 0 ORDER BY id DESC";
            else
                query = @"SELECT TOP 1 codigo2, scandos2 FROM ultimos_registros where codigo2 <> 0 ORDER BY id DESC";

            var resultado = await dbConn.QueryFirstOrDefaultAsync<(string Codigo, string Scandos)>(query);

            bool hayCambios = resultado.Codigo != ultimoCodigo || resultado.Scandos != ultimoScandos;

            return (hayCambios, resultado.Codigo, resultado.Scandos);
        }

        // NUEVO MÉTODO: Eliminar el último registro de la tabla ultimos_registros
        public async Task<bool> EliminarUltimoRegistro(int linea)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();
            string query = string.Empty;
            if (linea == 1)
            {
                query = @"update ultimos_registros set codigo = 0
                          where codigo <> 0";
            }
            else
            {
                query = @"update ultimos_registros set codigo2 = 0
                          where codigo2 <> 0";
            }

            var affectedRows = await dbConn.ExecuteAsync(query);
            return affectedRows > 0;
        }

        // MÉTODO ALTERNATIVO: Eliminar último registro con información de retorno
        public async Task<(bool Eliminado, string CodigoEliminado)> EliminarUltimoRegistroConInfo()
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();
            using var transaction = await dbConn.BeginTransactionAsync();

            try
            {
                // Primero obtener el código que se va a eliminar
                var codigoEliminado = await dbConn.ExecuteScalarAsync<string>(
                    "SELECT TOP 1 codigo FROM ultimos_registros ORDER BY id DESC",
                    transaction: transaction);

                if (string.IsNullOrEmpty(codigoEliminado))
                {
                    await transaction.RollbackAsync();
                    return (false, null);
                }

                // Eliminar el registro
                var query = @"
                    DELETE FROM ultimos_registros 
                    WHERE id = (SELECT TOP 1 id FROM ultimos_registros ORDER BY id DESC)";

                var affectedRows = await dbConn.ExecuteAsync(query, transaction: transaction);

                await transaction.CommitAsync();

                return (affectedRows > 0, codigoEliminado);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // MÉTODO ADICIONAL: Limpiar todos los registros de ultimos_registros (usar con precaución)
        public async Task<int> LimpiarTodosLosUltimosRegistros()
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = "DELETE FROM ultimos_registros";
            return await dbConn.ExecuteAsync(query);
        }

        // MÉTODO ADICIONAL: Eliminar registros antiguos (mantener solo los últimos N)
        public async Task<int> LimpiarRegistrosAntiguos(int mantenerUltimos = 100)
        {
            using var dbConn = new SqlConnection(_connectionString);
            await dbConn.OpenAsync();

            var query = @"
                DELETE FROM ultimos_registros 
                WHERE id NOT IN (
                    SELECT TOP (@Cantidad) id 
                    FROM ultimos_registros 
                    ORDER BY id DESC
                )";

            return await dbConn.ExecuteAsync(query, new { Cantidad = mantenerUltimos });
        }

        public async Task<int> RegistrarCodigoBarras(string codigo, string linea, List<FileUploadModel> filesToUpload)
        {
            if (filesToUpload == null || filesToUpload.Count == 0)
                return 0;

            var registrosInsertados = 0;

            using (var conn = new SqlConnection(_connectionString)) // asume que tienes _connectionString
            {
                await conn.OpenAsync();

                foreach (FileUploadModel file in filesToUpload)
                {
                    // Validar que tenga categoría
                    if (!file.CategoriaId.HasValue)
                        throw new InvalidOperationException($"El archivo {file.FileName} no tiene CategoriaId.");

                    // 1) Verificar si YA existe un documento con esa combinación
                    var existe = await ExisteDocumentoAsync(
                        conn,
                        codigo,
                        linea,
                        file.FileName,
                        file.CategoriaId.Value
                    );

                    if (existe)
                    {
                        // Marcarlo como existente para que arriba puedas mandar el mensaje
                        file.EsExistente = true;
                        // No insertamos nada
                        continue;
                    }

                    file.EsExistente = false;

                    // 2) (Opcional) Obtener o crear el registro en CodigosBarras
                    var codigoBarrasId = await ObtenerOCrearCodigoBarrasIdAsync(conn, codigo, linea, file.Descripcion);

                    // 3) Insertar el documento
                    await RegistrarDocumentoMasivo(codigoBarrasId, file);
                    registrosInsertados++;
                }
            }

            return registrosInsertados;
        }
        private async Task<bool> ExisteDocumentoAsync(
    SqlConnection conn,
    string codigoBarras,
    string lineaProduccion,
    string nombreArchivo,
    int categoriaId,
    int? documentoIdExcluir = null)
        {
            var sql = @"
        SELECT COUNT(*)
        FROM Documentos d
        INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
        WHERE cb.codigo_barras    = @CodigoBarras
          AND cb.linea_produccion = @LineaProduccion
          AND d.nombre_archivo    = @NombreArchivo
          AND d.categoria_id      = @CategoriaId
    ";

            if (documentoIdExcluir.HasValue)
            {
                sql += " AND d.id <> @DocumentoIdExcluir";
            }

            var count = await conn.ExecuteScalarAsync<int>(sql, new
            {
                CodigoBarras = codigoBarras,
                LineaProduccion = lineaProduccion,
                NombreArchivo = nombreArchivo,
                CategoriaId = categoriaId,
                DocumentoIdExcluir = documentoIdExcluir
            });

            return count > 0;
        }

        private async Task<int> ObtenerOCrearCodigoBarrasIdAsync(SqlConnection conn, string codigoBarras, string lineaProduccion, string desc)
        {
            // 1) Intentar obtenerlo primero (VALIDACIÓN)
            using (var cmdSelect = new SqlCommand(@"
        SELECT id
        FROM CodigosBarras
        WHERE codigo_barras = @Codigo
          AND linea_produccion = @Linea;
    ", conn))
            {
                cmdSelect.Parameters.Add("@Codigo", SqlDbType.NVarChar, 50).Value = codigoBarras;
                cmdSelect.Parameters.Add("@Linea", SqlDbType.NVarChar, 100).Value = lineaProduccion;

                var existingIdObj = await cmdSelect.ExecuteScalarAsync();
                if (existingIdObj != null && existingIdObj != DBNull.Value)
                {
                    // Ojo: si la columna id es INT, Convert.ToInt32 funciona bien
                    return Convert.ToInt32(existingIdObj);
                }
            }

            // 2) Si no existe, lo insertas
            using (var cmdInsert = new SqlCommand(@"
        INSERT INTO CodigosBarras (codigo_barras, descripcion, linea_produccion)
        VALUES (@Codigo, @Descripcion, @Linea);

        SELECT SCOPE_IDENTITY();
    ", conn))
            {
                cmdInsert.Parameters.Add("@Codigo", SqlDbType.NVarChar, 50).Value = codigoBarras;
                cmdInsert.Parameters.Add("@Linea", SqlDbType.NVarChar, 100).Value = lineaProduccion;
                cmdInsert.Parameters.Add("@Descripcion", SqlDbType.NVarChar, 250).Value =
                    (object?)desc ?? DBNull.Value;

                var newIdObj = await cmdInsert.ExecuteScalarAsync();
                // SCOPE_IDENTITY() regresa DECIMAL, por eso el Convert.ToInt32
                return Convert.ToInt32(newIdObj);
            }
        }

        public async Task ActualizarDocumentoDuplicadoAsync(string codigo, string linea, FileUploadModel file)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                var sql = @"
                UPDATE d
                SET 
                    d.tipo_archivo  = @TipoArchivo,
                    d.ruta_archivo  = @RutaArchivo,
                    d.descripcion   = @Descripcion,
                    d.categoria_id  = @CategoriaId,
                    d.fecha_subida  = GETDATE()
                FROM Documentos d
                INNER JOIN CodigosBarras cb ON d.codigo_barras_id = cb.id
                WHERE cb.codigo_barras    = @Codigo
                  AND cb.linea_produccion = @Linea
                  AND d.nombre_archivo    = @NombreArchivo
                  AND d.categoria_id      = @CategoriaId;
                ";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Codigo", codigo);
                    cmd.Parameters.AddWithValue("@Linea", linea);
                    cmd.Parameters.AddWithValue("@NombreArchivo", file.FileName);
                    cmd.Parameters.AddWithValue("@CategoriaId", file.CategoriaId!.Value);

                    cmd.Parameters.AddWithValue("@TipoArchivo",
                        (object?)file.ContentType ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@RutaArchivo",
                        (object?)file.TempFilePath ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Descripcion",
                        (object?)file.Descripcion ?? DBNull.Value);

                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }


    }

    // Clase auxiliar para mapear el primer SELECT
    public class DocumentoCodigoInfo
    {
        public string CodigoBarras { get; set; }
        public string LineaActual { get; set; }
        public int CategoriaId { get; set; }
    }

}