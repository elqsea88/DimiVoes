using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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

        private readonly List<FilaResultado> resultados = new();
        private List<CategoriaDocumento> categorias = new();

        private const long MaxExcelSize = 20 * 1024 * 1024; // 20 MB
        private const string CarpetaDestino = @"C:\Musica\pdfs_doc"; // misma carpeta usada en Registrolineaempaques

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

        private Task OnExcelSelected(InputFileChangeEventArgs e)
        {
            excelFile = e.File;
            statusMessage = string.Empty;
            resultados.Clear();
            return Task.CompletedTask;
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

            try
            {
                if (!Directory.Exists(CarpetaDestino))
                {
                    Directory.CreateDirectory(CarpetaDestino);
                }

                categorias = await CodigoBarrasRepo.ObtenerCategorias();

                // ExcelDataReader requiere un Stream que soporte Seek; BrowserFileStream no lo soporta.
                // Copiamos el contenido del archivo a un MemoryStream antes de procesarlo.
                await using var uploadStream = excelFile.OpenReadStream(MaxExcelSize);
                using var memoryStream = new MemoryStream();
                await uploadStream.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                using var reader = ExcelDataReader.ExcelReaderFactory.CreateReader(memoryStream);

                var fila = 0;
                do
                {
                    while (reader.Read())
                    {
                        fila++;
                        if (fila == 1)
                        {
                            // Se asume encabezado en la primera fila
                            continue;
                        }

                        var filePath = reader.GetValue(0)?.ToString()?.Trim();
                        var codigo = reader.GetValue(1)?.ToString()?.Trim();
                        var nombreArchivo = reader.GetValue(2)?.ToString()?.Trim();
                        var descripcion = reader.GetValue(3)?.ToString()?.Trim();
                        var categoriaNombre = reader.GetValue(4)?.ToString()?.Trim();
                        var linea = reader.GetValue(5)?.ToString()?.Trim();

                        var resultado = new FilaResultado
                        {
                            Fila = fila,
                            Codigo = codigo ?? string.Empty,
                            NombreArchivo = nombreArchivo ?? string.Empty,
                            Categoria = categoriaNombre ?? string.Empty,
                            Linea = linea ?? string.Empty
                        };

                        try
                        {
                            if (string.IsNullOrWhiteSpace(filePath) ||
                                string.IsNullOrWhiteSpace(codigo) ||
                                string.IsNullOrWhiteSpace(categoriaNombre) ||
                                string.IsNullOrWhiteSpace(linea))
                            {
                                resultado.EsError = true;
                                resultado.Mensaje = "Campos obligatorios vacíos (FilePath, Código, Categoría, Línea).";
                                resultados.Add(resultado);
                                continue;
                            }

                            if (!File.Exists(filePath))
                            {
                                resultado.EsError = true;
                                resultado.Mensaje = $"El archivo especificado no existe: {filePath}";
                                resultados.Add(resultado);
                                continue;
                            }

                            var categoria = categorias
                                .FirstOrDefault(c => c.Nombre.Equals(categoriaNombre, StringComparison.OrdinalIgnoreCase));

                            if (categoria is null)
                            {
                                resultado.EsError = true;
                                resultado.Mensaje = $"No se encontró la categoría '{categoriaNombre}' en la tabla CategoriasDocumentos.";
                                resultados.Add(resultado);
                                continue;
                            }

                            var safeFileName = string.IsNullOrWhiteSpace(nombreArchivo)
                                ? Path.GetFileName(filePath)
                                : nombreArchivo;

                            var destino = Path.Combine(CarpetaDestino, safeFileName);

                            File.Copy(filePath, destino, overwrite: true);

                            var fileInfo = new FileInfo(destino);

                            var fileModel = new FileUploadModel
                            {
                                FileName = safeFileName,
                                ContentType = "application/pdf",
                                Size = fileInfo.Length,
                                TempFilePath = destino,
                                CategoriaId = categoria.Id,
                                Descripcion = descripcion ?? string.Empty
                            };

                            var files = new List<FileUploadModel> { fileModel };

                            // Usa lógica existente: inserta nuevos y marca duplicados mediante EsExistente
                            var insertados = await CodigoBarrasRepo.RegistrarCodigoBarras(codigo, linea, files);

                            if (files[0].EsExistente)
                            {
                                await CodigoBarrasRepo.ActualizarDocumentoDuplicadoAsync(codigo, linea, fileModel);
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
                await InvokeAsync(StateHasChanged);
            }
        }
    }
}