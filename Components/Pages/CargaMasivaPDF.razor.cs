using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Repositories;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace DimiVoestalpine.Components.Pages
{
    public partial class CargaMasivaPDF : ComponentBase
    {
        [Inject] public CodigoBarrasRepository CodigoBarrasRepo { get; set; } = default!;
        [Inject] public IJSRuntime JSRuntime { get; set; } = default!;

        private IBrowserFile? excelFile;
        private bool isProcessing = false;
        private string statusMessage = string.Empty;
        private bool hasErrors = false;

        // Usado para forzar el reset visual del InputFile en el .razor
        private string fileInputKey = Guid.NewGuid().ToString();

        private readonly List<FilaResultado> resultados = new();
        private List<CategoriaDocumento> categorias = new();

        private const long MaxExcelSize = 20 * 1024 * 1024; // 20 MB
        [Inject]
        private ParametrosGeneralesRepository ParametrosRepo { get; set; } = default!;

        private string CarpetaDestino = string.Empty;
        protected override async Task OnInitializedAsync()
        {
            CarpetaDestino = await ParametrosRepo.ObtenerPathFilesAsync();
            // aquí ya puedes usar _pathFiles como ruta base
        }

        // BlazorBootstrap Grid
        private Grid<FilaResultado>? resultadosGrid;

        private class FilaResultado
        {
            public int Fila { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string NombreArchivo { get; set; } = string.Empty;
            public string Categoria { get; set; } = string.Empty;
            public string Linea { get; set; } = string.Empty;
            public string Accion { get; set; } = string.Empty;
            public string Mensaje { get; set; } = string.Empty;
            public bool EsError { get; set; }
        }

        private string GetRowClass(FilaResultado row)
        {
            return row.EsError ? "table-danger" : "table-success";
        }

        private Task OnExcelSelected(InputFileChangeEventArgs e)
        {
            excelFile = e.File;
            statusMessage = string.Empty;
            hasErrors = false;
            resultados.Clear();
            return Task.CompletedTask;
        }

        private static string NormalizarTexto(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            var trimmed = input.Trim().ToUpperInvariant();
            var formD = trimmed.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();

            foreach (var ch in formD)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch == '\u00A0' ? ' ' : ch);
                }
            }

            var sinAcentos = sb.ToString().Normalize(NormalizationForm.FormC);
            // Reemplazar múltiples espacios por uno solo
            return Regex.Replace(sinAcentos, "\\s+", " ");
        }

        private static string ExtraerNumeroLinea(string? textoLinea)
        {
            if (string.IsNullOrWhiteSpace(textoLinea))
                return string.Empty;

            var digits = new string(textoLinea.Where(char.IsDigit).ToArray());
            return string.IsNullOrEmpty(digits) ? textoLinea.Trim() : digits;
        }

        private async Task ProcesarExcel()
        {
            if (excelFile is null)
            {
                statusMessage = "Seleccione primero un archivo de Excel.";
                hasErrors = true;
                return;
            }

            isProcessing = true;
            statusMessage = string.Empty;
            hasErrors = false;
            resultados.Clear();

            // Para detectar duplicados dentro del archivo (mismo Codigo + NombreArchivo + Categoria + Linea)
            var registrosProcesados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Para aplicar borrado una sola vez por combinación Codigo + Linea
            var gruposCodigoLineaProcesados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                if (!Directory.Exists(CarpetaDestino))
                {
                    Directory.CreateDirectory(CarpetaDestino);
                }

                categorias = await CodigoBarrasRepo.ObtenerCategorias();

                // Diccionario por nombre normalizado de categoría para empatar encabezados de Excel
                var categoriasPorNombreNormalizado = categorias
                    .GroupBy(c => NormalizarTexto(c.Nombre))
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                // ExcelDataReader requiere un Stream que soporte Seek; BrowserFileStream no lo soporta.
                // Copiamos el contenido del archivo a un MemoryStream antes de procesarlo.
                await using var uploadStream = excelFile.OpenReadStream(MaxExcelSize);
                using var memoryStream = new MemoryStream();
                await uploadStream.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                var extension = Path.GetExtension(excelFile.Name).ToLowerInvariant();
                using ExcelDataReader.IExcelDataReader reader =
                    extension == ".csv"
                        ? ExcelDataReader.ExcelReaderFactory.CreateCsvReader(
                            memoryStream,
                            new ExcelDataReader.ExcelReaderConfiguration
                            {
                                FallbackEncoding = Encoding.UTF8
                            })
                        : ExcelDataReader.ExcelReaderFactory.CreateReader(memoryStream);

                // === 1) Leer fila 1: encabezados de LINEA ===
                if (!reader.Read())
                {
                    statusMessage = "El archivo está vacío o no tiene filas.";
                    hasErrors = true;
                    return;
                }

                var totalColumnas = reader.FieldCount;
                var lineaPorColumna = new string[totalColumnas];
                string? lineaActual = null;

                for (int col = 0; col < totalColumnas; col++)
                {
                    var valor = reader.GetValue(col)?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(valor))
                    {
                        lineaActual = valor;
                    }
                    lineaPorColumna[col] = lineaActual ?? string.Empty;
                }

                // === 2) Leer fila 2: encabezados de Articulo / Categorías ===
                if (!reader.Read())
                {
                    statusMessage = "El archivo no tiene fila de encabezados de categorías.";
                    hasErrors = true;
                    return;
                }

                int? indiceArticulo = null;
                var columnasCategoria = new List<(int Index, string CategoriaNombreExcel, CategoriaDocumento? Categoria, string Linea)>();

                for (int col = 0; col < totalColumnas; col++)
                {
                    var header = reader.GetValue(col)?.ToString()?.Trim();
                    if (string.IsNullOrEmpty(header))
                        continue;

                    var headerNorm = NormalizarTexto(header);

                    if (headerNorm.StartsWith("ARTICULO"))
                    {
                        indiceArticulo = col;
                        continue;
                    }

                    var textoLinea = lineaPorColumna[col];
                    var linea = ExtraerNumeroLinea(textoLinea);

                    categoriasPorNombreNormalizado.TryGetValue(headerNorm, out var categoria);

                    columnasCategoria.Add((col, header, categoria, linea));
                }

                if (indiceArticulo is null)
                {
                    statusMessage = "No se encontró la columna 'Articulo' en el encabezado.";
                    hasErrors = true;
                    return;
                }

                if (!columnasCategoria.Any())
                {
                    statusMessage = "No se encontraron columnas de categorías en el encabezado.";
                    hasErrors = true;
                    return;
                }

                // === 3) Leer filas de datos (a partir de la fila 3 real) ===
                var fila = 2; // ya leímos 2 filas de encabezado

                do
                {
                    while (reader.Read())
                    {
                        fila++;

                        var codigo = reader.GetValue(indiceArticulo.Value)?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(codigo))
                        {
                            // Fila vacía o sin código: la ignoramos
                            continue;
                        }

                        foreach (var colInfo in columnasCategoria)
                        {
                            var nombreArchivo = reader.GetValue(colInfo.Index)?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(nombreArchivo))
                            {
                                continue;
                            }

                            var resultado = new FilaResultado
                            {
                                Fila = fila,
                                Codigo = codigo,
                                NombreArchivo = nombreArchivo,
                                Categoria = colInfo.CategoriaNombreExcel,
                                Linea = colInfo.Linea
                            };

                            try
                            {
                                // Validar extensión PDF
                                if (!nombreArchivo.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                                {
                                    resultado.EsError = true;
                                    resultado.Mensaje = "El archivo debe tener extensión .pdf";
                                    resultados.Add(resultado);
                                    continue;
                                }

                                // Validar categoría existente en BD
                                if (colInfo.Categoria is null)
                                {
                                    resultado.EsError = true;
                                    resultado.Mensaje = $"No se encontró la categoría '{colInfo.CategoriaNombreExcel}' en la base de datos (revise acentos y espacios).";
                                    resultados.Add(resultado);
                                    continue;
                                }

                                // Validar línea
                                if (string.IsNullOrWhiteSpace(colInfo.Linea))
                                {
                                    resultado.EsError = true;
                                    resultado.Mensaje = "No se pudo determinar la línea desde el encabezado.";
                                    resultados.Add(resultado);
                                    continue;
                                }

                                var safeFileName = Path.GetFileName(nombreArchivo);
                                var destino = Path.Combine(CarpetaDestino, safeFileName);

                                if (!File.Exists(destino))
                                {
                                    resultado.EsError = true;
                                    resultado.Mensaje = $"El archivo PDF no existe en la carpeta de documentos: {destino}";
                                    resultados.Add(resultado);
                                    continue;
                                }

                                // 2) Validar duplicados dentro del mismo archivo
                                var claveRegistro = $"{codigo}|{safeFileName}|{colInfo.Categoria.Id}|{colInfo.Linea}";
                                if (registrosProcesados.Contains(claveRegistro))
                                {
                                    resultado.EsError = true;
                                    resultado.Accion = "Duplicado";
                                    resultado.Mensaje = "Registro duplicado en el archivo. Se omitió el procesamiento.";
                                    resultados.Add(resultado);
                                    continue;
                                }

                                registrosProcesados.Add(claveRegistro);

                                // 3) Borrado por grupo: solo la primera vez por (Codigo + Linea)
                                var claveGrupo = $"{codigo}|{colInfo.Linea}";
                                if (!gruposCodigoLineaProcesados.Contains(claveGrupo))
                                {
                                    await CodigoBarrasRepo.EliminarDocumentosPorCodigoYLinea(codigo, colInfo.Linea);
                                    gruposCodigoLineaProcesados.Add(claveGrupo);
                                }

                                var fileInfo = new FileInfo(destino);

                                var fileModel = new FileUploadModel
                                {
                                    FileName = safeFileName,
                                    ContentType = "pdf",
                                    Size = fileInfo.Length,
                                    TempFilePath = destino,
                                    CategoriaId = colInfo.Categoria.Id,
                                    Descripcion = string.Empty
                                };

                                var files = new List<FileUploadModel> { fileModel };

                                // Usa lógica existente: inserta nuevos y marca duplicados mediante EsExistente
                                var insertados = await CodigoBarrasRepo.RegistrarCodigoBarras(codigo, colInfo.Linea, files);

                                if (files[0].EsExistente)
                                {
                                    await CodigoBarrasRepo.ActualizarDocumentoDuplicadoAsync(codigo, colInfo.Linea, fileModel);
                                    resultado.Accion = "Actualizado";
                                    resultado.Mensaje = "Documento existente actualizado (sin duplicidad).";
                                }
                                else if (insertados > 0)
                                {
                                    resultado.Accion = "Insertado";
                                    resultado.Mensaje = "Documento registrado correctamente.";
                                }
                                else
                                {
                                    resultado.Accion = "Sin cambio";
                                    resultado.Mensaje = "No se detectaron cambios para este registro.";
                                }

                                resultado.EsError = false;
                                resultados.Add(resultado);
                            }
                            catch (Exception exFila)
                            {
                                resultado.EsError = true;
                                resultado.Mensaje = $"Error procesando fila: {exFila.Message}";
                                resultados.Add(resultado);
                            }
                        }
                    }
                } while (reader.NextResult());

                hasErrors = resultados.Any(r => r.EsError);

                var exitos = resultados.Count(r => !r.EsError);
                var errores = resultados.Count(r => r.EsError);

                statusMessage = $"Proceso terminado. Éxitos: {exitos}, Errores: {errores}.";
            }
            catch (Exception ex)
            {
                hasErrors = true;
                statusMessage = $"Error general al procesar el Excel: {ex.Message}";
            }
            finally
            {
                isProcessing = false;

                // Limpiar el archivo seleccionado en el InputFile
                excelFile = null;
                fileInputKey = Guid.NewGuid().ToString();

                await InvokeAsync(StateHasChanged);
            }
        }
    }
}
