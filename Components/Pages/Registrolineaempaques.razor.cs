using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Helpers;
using DimiVoestalpine.Repositories;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Windows.Services.Maps;

namespace DimiVoestalpine.Components.Pages
{
    public partial class Registrolineaempaques : ComponentBase
    {
        public class BarcodeRegistration
        {
            public string Barcode { get; set; }
            public string Description { get; set; }
            public string Linea { get; set; }
            public DateTime RegistrationDate { get; set; }
            public List<string> AssociatedFiles { get; set; } = new();
            public List<DocumentoRegistro> ArchivosExistentesSeleccionados { get; set; } = new();
        }

        private string currentBarcode = "";
        private bool showRegistrationForm = false;
        private BarcodeRegistration newRegistration = new();
        private List<FileUploadModel> filesToUpload = new();
        private List<BarcodeRegistration> registeredBarcodes = new();
        private List<DocumentoRegistro> documentosRegistrados = new();
        private string uploadStatus = "";
        private bool isUploading = false;
        private string barcodeImageId = "barcode-registration-image";
        private bool isError = false;
        private DocumentoRegistro docEditado;
        private List<CategoriaDocumento> categorias = new();
        private int? categoriaGlobalId;
        private int? categoriaSeleccionada;
        private string errorMessage = "";
        private string duplicateFileName = "";

        // Variables para el desplegable de archivos existentes
        private List<DocumentoRegistro> archivosPorCategoria = new();
        private bool mostrarDesplegableArchivos = false;
        private List<string> archivosSeleccionadosDesplegable = new();

        private void ClearError()
        {
            errorMessage = "";
            StateHasChanged();
        }

        [Inject] public CodigoBarrasRepository CodigoBarrasRepo { get; set; }
        [Inject] public IJSRuntime JSRuntime { get; set; }
        [Inject] public NavigationManager NavigationManager { get; set; }
        [Inject]
        private ParametrosGeneralesRepository ParametrosRepo { get; set; } = default!;

        private bool vistaAgrupada = false;
        private string? codigoExpandido = null;

        private async Task CambiarVista(bool agrupada)
        {
            try
            {
                vistaAgrupada = agrupada;
                codigoExpandido = null;

                await Task.Delay(100);
                await JSRuntime.InvokeVoidAsync("destroyDataTableIfExists");
                await Task.Delay(50);
                await JSRuntime.InvokeVoidAsync("initializeDataTable", vistaAgrupada);
            }
            catch (Exception ex)
            {
                errorMessage = $"Error al cambiar vista: {ex.Message}";
                StateHasChanged();
            }
        }

        private async Task ExpandirGrupo(string codigo)
        {
            try
            {
                codigoExpandido = codigo;
                vistaAgrupada = false;

                await Task.Delay(100);
                await JSRuntime.InvokeVoidAsync("destroyDataTableIfExists");
                await Task.Delay(50);
                await JSRuntime.InvokeVoidAsync("initializeDataTable", false);
            }
            catch (Exception ex)
            {
                errorMessage = $"Error al expandir grupo: {ex.Message}";
                StateHasChanged();
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && documentosRegistrados != null && documentosRegistrados.Any())
            {
                try
                {
                    await Task.Delay(200);
                    await JSRuntime.InvokeVoidAsync("initializeDataTable", vistaAgrupada);
                }
                catch (Exception ex)
                {
                    errorMessage = $"Error inicializando tabla: {ex.Message}";
                    StateHasChanged();
                }
            }
        }

        private bool allExpanded = true;

        private void ToggleCollapseAll()
        {
            allExpanded = !allExpanded;
            allExpanded = !allExpanded;
        }

        private string GetCategoryColor(int categoriaId)
        {
            var colors = new List<string> { "#4e73df", "#1cc88a", "#36b9cc", "#f6c23e", "#e74a3b" };
            return colors[categoriaId % colors.Count];
        }

        private string GetFileColor(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "#e74a3b",
                ".doc" or ".docx" => "#2c5ec4",
                ".xls" or ".xlsx" => "#1cc88a",
                ".jpg" or ".jpeg" or ".png" or ".gif" => "#f6c23e",
                _ => "#858796"
            };
        }

        protected override async Task OnInitializedAsync()
        {
            try
            {
                categorias = await CodigoBarrasRepo.ObtenerCategorias();
                var categoriaEmpaque = categorias?.FirstOrDefault(c => c.Nombre.Contains("EMPAQUE"));
                if (categoriaEmpaque != null)
                {
                    categoriaGlobalId = categoriaEmpaque.Id;
                }
                documentosRegistrados = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en inicialización: {ex.Message}");
            }
        }

        private string GetFileIcon(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLower();
            return ext switch
            {
                ".pdf" => "fa-file-pdf text-danger",
                ".doc" or ".docx" => "fa-file-word text-primary",
                ".xls" or ".xlsx" => "fa-file-excel text-success",
                ".jpg" or ".jpeg" or ".png" or ".gif" => "fa-file-image text-info",
                _ => "fa-file"
            };
        }

        public static class MimeTypes
        {
            private static readonly Dictionary<string, string> MimeTypeMap = new()
            {
                {".pdf", "application/pdf"},
                {".png", "image/png"},
                {".jpg", "image/jpeg"},
                {".jpeg", "image/jpeg"},
                {".gif", "image/gif"},
                {".doc", "application/msword"},
                {".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"},
                {".xls", "application/vnd.ms-excel"},
                {".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"}
            };

            public static string GetMimeType(string fileName)
            {
                var extension = Path.GetExtension(fileName).ToLowerInvariant();
                return MimeTypeMap.TryGetValue(extension, out var mimeType) ? mimeType : "application/octet-stream";
            }
        }

        private async Task CargarArchivosPorCategoria()
        {
            if (categoriaSeleccionada.HasValue)
            {
                try
                {
                    var todosDocumentos = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();
                    archivosPorCategoria = todosDocumentos
                        .Where(d => d.CategoriaId == categoriaSeleccionada.Value)
                        .ToList();

                    mostrarDesplegableArchivos = archivosPorCategoria.Any();

                    archivosSeleccionadosDesplegable.Clear();
                    newRegistration.ArchivosExistentesSeleccionados.Clear();
                }
                catch (Exception ex)
                {
                    errorMessage = $"Error al cargar archivos de la categoría: {ex.Message}";
                    StateHasChanged();
                }
            }
            else
            {
                archivosPorCategoria.Clear();
                mostrarDesplegableArchivos = false;
            }
        }

        private async Task OnCategoriaChange(ChangeEventArgs e)
        {
            if (int.TryParse(e.Value?.ToString(), out int nuevaCategoria))
            {
                categoriaSeleccionada = nuevaCategoria;
                await CargarArchivosPorCategoria();
            }
            else
            {
                categoriaSeleccionada = null;
                archivosPorCategoria.Clear();
                mostrarDesplegableArchivos = false;
            }
            StateHasChanged();
        }

        private void ToggleArchivoExistente(string nombreArchivo, ChangeEventArgs e)
        {
            var isChecked = (bool)e.Value;

            if (isChecked)
            {
                if (!archivosSeleccionadosDesplegable.Contains(nombreArchivo))
                {
                    archivosSeleccionadosDesplegable.Add(nombreArchivo);

                    var archivo = archivosPorCategoria.FirstOrDefault(a => a.NombreArchivo == nombreArchivo);
                    if (archivo != null && !newRegistration.ArchivosExistentesSeleccionados.Any(a => a.NombreArchivo == nombreArchivo))
                    {
                        newRegistration.ArchivosExistentesSeleccionados.Add(archivo);
                    }
                }
            }
            else
            {
                archivosSeleccionadosDesplegable.Remove(nombreArchivo);
                newRegistration.ArchivosExistentesSeleccionados.RemoveAll(a => a.NombreArchivo == nombreArchivo);
            }
        }

        //private async Task AsignarArchivosExistentes(int codigoId)
        //{
        //    if (!newRegistration.ArchivosExistentesSeleccionados.Any()) return;

        //    try
        //    {
        //        // Eliminar una sola vez todos los documentos asociados a este código
        //        // antes de volver a insertarlos desde la lista de seleccionados.
        //        await CodigoBarrasRepo.EliminarDocumentosPorCodigoId(codigoId);

        //        foreach (var archivoExistente in newRegistration.ArchivosExistentesSeleccionados)
        //        {
        //            var ruta = GetRutaArchivoFromDoc(archivoExistente);
        //            long size = 0;
        //            if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta))
        //            {
        //                try { size = new FileInfo(ruta).Length; } catch { size = 0; }
        //            }

        //            var fileModel = new FileUploadModel
        //            {
        //                FileName = archivoExistente.NombreArchivo,
        //                ContentType = MimeTypes.GetMimeType(archivoExistente.NombreArchivo),
        //                Size = size,
        //                TempFilePath = ruta,
        //                CategoriaId = archivoExistente.CategoriaId,
        //                Descripcion = archivoExistente.Descripcion
        //            };

        //            await CodigoBarrasRepo.RegistrarDocumento(codigoId, fileModel);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception($"Error al asignar archivos existentes: {ex.Message}");
        //    }
        //}

        private async Task StartRegistration()
        {
            if (string.IsNullOrWhiteSpace(currentBarcode))
            {
                uploadStatus = "Debe ingresar un código de barras válido.";
                isError = true;
                return;
            }

            if (!currentBarcode.All(char.IsDigit))
            {
                uploadStatus = "El código de barras solo puede contener números.";
                isError = true;
                return;
            }

            try
            {
                // SOLUCIÓN PUNTO 1: Siempre permitir el registro sin verificar existencia global
                newRegistration = new BarcodeRegistration
                {
                    Barcode = currentBarcode,
                    Description = "",
                    RegistrationDate = DateTime.Now,
                    AssociatedFiles = new List<string>(),
                    ArchivosExistentesSeleccionados = new List<DocumentoRegistro>()
                };

                uploadStatus = "✅ Código listo para registrar en la línea seleccionada";
                isError = false;

                filesToUpload.Clear();
                showRegistrationForm = true;

                if (categoriaSeleccionada.HasValue)
                {
                    await CargarArchivosPorCategoria();
                }
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al verificar el código: {ex.Message}";
                isError = true;
            }
            finally
            {
                StateHasChanged();
            }
        }

        private async Task HandleFileUpload(InputFileChangeEventArgs e)
        {
            if (!categoriaSeleccionada.HasValue) return;

            const long maxFileSize = 52_428_800; // 50 MB aprox
            isUploading = true;
            StateHasChanged();

            try
            {
                var uploadsFolder = await ParametrosRepo.ObtenerPathFilesAsync();
                Directory.CreateDirectory(uploadsFolder);

                int archivosNuevos = 0;
                int archivosActualizados = 0;
                int archivosSinCambios = 0;

                foreach (var file in e.GetMultipleFiles())
                {
                    if (file.Size > maxFileSize)
                    {
                        uploadStatus = $"Error: '{file.Name}' excede el límite de 50 MB";
                        isError = true;
                        continue;
                    }

                    var safeFileName = Path.GetFileName(file.Name);
                    var filePath = Path.Combine(uploadsFolder, safeFileName);

                    // Buscar si ya tenemos un archivo con el mismo nombre y categoría en filesToUpload
                    var existente = filesToUpload
                        .FirstOrDefault(f =>
                            f.FileName.Equals(safeFileName, StringComparison.OrdinalIgnoreCase) &&
                            f.CategoriaId == categoriaSeleccionada.Value);

                    if (existente != null)
                    {
                        // Comparar si es exactamente el mismo archivo (mismo tamaño y tipo de contenido)
                        bool mismaFirma =
                            existente.Size == file.Size &&
                            string.Equals(existente.ContentType, file.ContentType, StringComparison.OrdinalIgnoreCase);

                        if (mismaFirma)
                        {
                            // Mismo archivo: NO sobrescribir, solo mensaje informativo
                            archivosSinCambios++;
                            // Opcional: puedes guardar el último nombre duplicado
                            duplicateFileName = safeFileName;
                            continue;
                        }
                        else
                        {
                            // Cambió algo (por ejemplo el tamaño): SOBRESCRIBIR archivo físico
                            using (var fileStream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.OpenReadStream(maxFileSize).CopyToAsync(fileStream);
                            }

                            // Actualizar el modelo existente
                            existente.ContentType = file.ContentType;
                            existente.Size = file.Size;
                            existente.TempFilePath = filePath;
                            // La categoría es la misma (ya se filtró por ella)
                            // La descripción la puedes dejar como esté, o resetear si quieres

                            archivosActualizados++;
                            continue;
                        }
                    }

                    // No existía en la lista: archivo NUEVO
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.OpenReadStream(maxFileSize).CopyToAsync(fileStream);
                    }

                    filesToUpload.Add(new FileUploadModel
                    {
                        FileName = safeFileName,
                        ContentType = file.ContentType,
                        Size = file.Size,
                        TempFilePath = filePath,
                        CategoriaId = categoriaSeleccionada.Value,
                        Descripcion = string.Empty
                    });
                    archivosNuevos++;
                }

                var categoriaNombre = categorias
                    .FirstOrDefault(c => c.Id == categoriaSeleccionada.Value)?.Nombre;

                // Construimos un mensaje más completo
                if (archivosNuevos > 0 || archivosActualizados > 0 || archivosSinCambios > 0)
                {
                    var partes = new List<string>();

                    if (archivosNuevos > 0)
                        partes.Add($"{archivosNuevos} archivo(s) nuevo(s) cargado(s) para {categoriaNombre}");

                    if (archivosActualizados > 0)
                        partes.Add($"{archivosActualizados} archivo(s) existente(s) sobrescrito(s)");

                    if (archivosSinCambios > 0)
                        partes.Add($"{archivosSinCambios} archivo(s) ya estaban cargados y no se detectaron cambios");

                    uploadStatus = string.Join(". ", partes) + ".";
                    isError = false;
                }
                else
                {
                    uploadStatus = "No se seleccionaron archivos válidos para subir.";
                    isError = true;
                }

                // Si quieres, puedes limpiar el nombre duplicado aquí
                // duplicateFileName = "";
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al cargar archivos: {ex.Message}";
                isError = true;
            }
            finally
            {
                isUploading = false;
                StateHasChanged();
            }
        }


        private void RemoveFile(FileUploadModel file)
        {
            var rutaDocEditado = docEditado != null ? GetRutaArchivoFromDoc(docEditado) : null;

            if (docEditado != null && rutaDocEditado == file.TempFilePath && filesToUpload.Count == 1)
            {
                uploadStatus = "No puedes eliminar el único archivo existente";
                isError = true;
                StateHasChanged();
                return;
            }

            if (docEditado == null || file.TempFilePath != rutaDocEditado)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(file.TempFilePath) && File.Exists(file.TempFilePath))
                    {
                        File.Delete(file.TempFilePath);
                    }
                }
                catch { }
            }

            filesToUpload.Remove(file);
            uploadStatus = "Archivo removido de la lista";
            isError = false;
            StateHasChanged();
        }

        private async Task CompleteRegistration()
        {
            if (filesToUpload.Count == 0 && !newRegistration.ArchivosExistentesSeleccionados.Any())
            {
                uploadStatus = "Error: Debes subir al menos un archivo o seleccionar archivos existentes";
                isError = true;
                StateHasChanged();
                return;
            }

            if (string.IsNullOrWhiteSpace(newRegistration.Linea))
            {
                uploadStatus = "Error: Debe seleccionar una línea para el registro";
                isError = true;
                StateHasChanged();
                return;
            }

            try
            {
                isUploading = true;
                uploadStatus = "Procesando registro...";
                StateHasChanged();

                bool esEdicion = docEditado != null;
                int codigoId;


                if (esEdicion)
                {
                    // En edición, obtenemos el ID existente
                    codigoId = docEditado.Id;

                    // Actualizamos descripción y línea
                    if (!string.IsNullOrWhiteSpace(newRegistration.Description) || !string.IsNullOrWhiteSpace(newRegistration.Linea))
                    {
                        var actualizado = await CodigoBarrasRepo.ActualizarDocumento(
                                     codigoId,
                                     docEditado.Codigo,
                                     newRegistration.Linea, filesToUpload);

                        if (!actualizado)
                        {
                            // Aquí ya sabes que NO se actualizó porque existe otro registro
                            uploadStatus = "Ya existe un registro con este mismo código de barras y línea. No se actualizó la línea.";
                            isError = true;
                            StateHasChanged();
                            return;
                        }
                    }
                }
                else
                {
                    // SOLUCIÓN PUNTO 1: Si no existe en esta línea, creamos nuevo registro
                    uploadStatus = "Registrando nuevo código en la línea seleccionada...";
                    StateHasChanged();

                    // IMPORTANTE: Registrar como nuevo código aunque el código sea el mismo
                    // Esto crea una nueva entrada para esta combinación código+línea
                    //codigoId = await CodigoBarrasRepo.RegistrarCodigoBarras(
                    //    newRegistration.Barcode,
                    //    newRegistration.Description,
                    //    newRegistration.Linea);
                    codigoId = await CodigoBarrasRepo.RegistrarCodigoBarras(
                       newRegistration.Barcode,
                       newRegistration.Linea, filesToUpload);
                }

                // Aquí revisamos cuáles archivos ya existían
                var duplicados = filesToUpload
                    .Where(f => f.EsExistente)
                    .ToList();

                if (duplicados.Any())
                {
                    var nombres = string.Join(", ", duplicados.Select(f => f.FileName));

                    // Ejemplo simple usando window.confirm vía JS
                    bool deseaActualizar = await JSRuntime.InvokeAsync<bool>(
                        "confirm",
                        $"Los siguientes archivos ya existen para este código y línea:\n\n{nombres}\n\n¿Deseas actualizarlos?"
                    );

                    if (deseaActualizar)
                    {
                        await ActualizarDocumentosDuplicados(
                            newRegistration.Barcode,
                            newRegistration.Linea,
                            duplicados
                        );
                    }
                }
                // Asignar archivos existentes si los hay
                //if (newRegistration.ArchivosExistentesSeleccionados.Any())
                //{
                //    await AsignarArchivosExistentes(codigoId);
                //}

                // Registrar nuevos archivos
                //foreach (var file in filesToUpload)
                //{
                //    var rutaDoc = docEditado != null ? GetRutaArchivoFromDoc(docEditado) : null;
                //    bool esArchivoExistente = esEdicion && !string.IsNullOrWhiteSpace(rutaDoc) && file.TempFilePath == rutaDoc;

                //    if (!esArchivoExistente)
                //    {
                //        await CodigoBarrasRepo.RegistrarDocumento(codigoId, file);
                //    }
                //    else
                //    {
                //        int categoriaId = file.CategoriaId ?? 0;
                //        if (file.Descripcion != docEditado.Descripcion || categoriaId != docEditado.CategoriaId)
                //        {
                //            await CodigoBarrasRepo.ActualizarDocumento(
                //                docEditado.Id,
                //                file.Descripcion,
                //                categoriaId);
                //        }
                //    }
                //}

                // Actualizar lista de documentos
                documentosRegistrados = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();

                // Limpiar formulario
                var codigoGuardado = currentBarcode;
                currentBarcode = "";
                showRegistrationForm = false;
                filesToUpload.Clear();
                newRegistration = new BarcodeRegistration();
                archivosSeleccionadosDesplegable.Clear();
                archivosPorCategoria.Clear();
                mostrarDesplegableArchivos = false;
                categoriaSeleccionada = null;
                docEditado = null;

                string mensajeExito = esEdicion ?
                    "Registro actualizado exitosamente" :
                    "Nuevo registro completado exitosamente";

                uploadStatus = mensajeExito;
                isError = false;

                //StateHasChanged();
                //await Task.Delay(150);
                await RefreshTableAsync();
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al guardar en la base de datos: {ex.Message}";
                isError = true;
                Console.WriteLine($"Error en CompleteRegistration: {ex}");
            }
            finally
            {
                isUploading = false;
                StateHasChanged();
            }
        }
        private async Task ActualizarDocumentosDuplicados(string codigo, string linea, List<FileUploadModel> duplicados)
        {
            foreach (var file in duplicados)
            {
                await CodigoBarrasRepo.ActualizarDocumentoDuplicadoAsync(
                    codigo,
                    linea,
                    file
                );
            }
        }

        // HELPERS PARA REFLEXIÓN (sin cambios)
        private string GetLineaFromDoc(object doc)
        {
            if (doc == null) return null;
            try
            {
                var tipo = doc.GetType();
                var posiblesPropsTexto = new[]
                {
                    "Linea", "LineaNombre", "LineaName", "Line", "LineName", "NombreLinea", "LineaDescripcion", "LineaCodigo", "CodigoLinea"
                };
                foreach (var propName in posiblesPropsTexto)
                {
                    var prop = tipo.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null) continue;
                    var val = prop.GetValue(doc);
                    if (val == null) continue;
                    var s = val.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(s)) return s;
                }
                var posiblesPropsId = new[]
                {
                    "LineaId", "LineaID", "LineId", "LineID", "IdLinea", "IdLine", "Linea_Id"
                };
                foreach (var propName in posiblesPropsId)
                {
                    var prop = tipo.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null) continue;
                    var val = prop.GetValue(doc);
                    if (val == null) continue;
                    return val.ToString();
                }
                var props = tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .Where(p => p.Name.IndexOf("line", StringComparison.OrdinalIgnoreCase) >= 0);
                foreach (var p in props)
                {
                    var val = p.GetValue(doc);
                    if (val == null) continue;
                    var s = val.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(s)) return s;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error leyendo línea via reflexión: {ex.Message}");
            }
            return null;
        }

        private string GetPropString(object doc, string[] posiblesNombres)
        {
            if (doc == null) return null;
            try
            {
                var tipo = doc.GetType();
                foreach (var name in posiblesNombres)
                {
                    var prop = tipo.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null) continue;
                    var val = prop.GetValue(doc);
                    if (val == null) continue;
                    var s = val.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(s)) return s;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetPropString error: {ex.Message}");
            }
            return null;
        }

        private int? GetPropIntNullable(object doc, string[] posiblesNombres)
        {
            if (doc == null) return null;
            try
            {
                var tipo = doc.GetType();
                foreach (var name in posiblesNombres)
                {
                    var prop = tipo.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null) continue;
                    var val = prop.GetValue(doc);
                    if (val == null) continue;
                    if (int.TryParse(val.ToString(), out int v)) return v;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetPropIntNullable error: {ex.Message}");
            }
            return null;
        }

        private DateTime? GetPropDateTimeNullable(object doc, string[] posiblesNombres)
        {
            if (doc == null) return null;
            try
            {
                var tipo = doc.GetType();
                foreach (var name in posiblesNombres)
                {
                    var prop = tipo.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null) continue;
                    var val = prop.GetValue(doc);
                    if (val == null) continue;
                    if (val is DateTime dt) return dt;
                    if (DateTime.TryParse(val.ToString(), out DateTime parsed)) return parsed;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetPropDateTimeNullable error: {ex.Message}");
            }
            return null;
        }

        private string GetRutaArchivoFromDoc(object doc)
        {
            return GetPropString(doc, new[]
            {
                "RutaArchivo", "Ruta", "FilePath", "Path", "ArchivoRuta", "FileLocation", "Url", "FileUrl", "RutaFisica", "RutaArchivoFisica"
            });
        }

        private string GetNombreArchivoFromDoc(object doc)
        {
            return GetPropString(doc, new[] { "NombreArchivo", "FileName", "Nombre", "Title", "Titulo", "DocumentName" });
        }

        private string GetCodigoFromDoc(object doc)
        {
            return GetPropString(doc, new[] { "Codigo", "Code", "Barcode", "CodigoBarras" });
        }

        private string GetDescripcionFromDoc(object doc)
        {
            return GetPropString(doc, new[] { "Descripcion", "Description", "Detalle" });
        }

        private int? GetCategoriaIdFromDoc(object doc)
        {
            return GetPropIntNullable(doc, new[] { "CategoriaId", "CategoryId", "Categoria", "CategoriaID" });
        }

        private DateTime? GetFechaCreacionFromDoc(object doc)
        {
            return GetPropDateTimeNullable(doc, new[] { "FechaCreacion", "CreatedAt", "CreationDate", "FechaCreacionUtc" });
        }

        // SOLUCIÓN PUNTO 1: Verificar por combinación código+línea específica
        private async Task<bool> CodigoExisteEnLinea(string codigo, string linea)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(linea))
                    return false;

                var documentos = await CodigoBarrasRepo.ObtenerDocumentosPorCodigo(codigo);
                if (documentos == null || !documentos.Any()) return false;

                string lineaTrim = linea.Trim();

                return documentos.Any(doc =>
                {
                    var lineaDoc = GetLineaFromDoc(doc);
                    return !string.IsNullOrWhiteSpace(lineaDoc) &&
                           string.Equals(lineaDoc.Trim(), lineaTrim, StringComparison.OrdinalIgnoreCase);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CodigoExisteEnLinea: {ex.Message}");
                return false;
            }
        }

        // SOLUCIÓN PUNTO 2: Eliminar específicamente por código y línea
        private async Task EliminarCodigoPorLinea(string codigo, string linea)
        {
            if (isUploading) return;

            try
            {
                var confirmar = await JSRuntime.InvokeAsync<bool>("confirm",
                    $"¿Estás seguro que deseas eliminar el código '{codigo}' específicamente para la línea '{linea}'?");

                if (!confirmar) return;

                isUploading = true;
                uploadStatus = "Eliminando código específico de la línea...";
                StateHasChanged();
                await Task.Delay(50);

                // Obtener documentos específicos de esta combinación código+línea
                var documentos = await CodigoBarrasRepo.ObtenerDocumentosPorCodigo(codigo);
                var documentosEnLinea = documentos?.Where(doc =>
                {
                    var lineaDoc = GetLineaFromDoc(doc);
                    return !string.IsNullOrWhiteSpace(lineaDoc) &&
                           string.Equals(lineaDoc.Trim(), linea.Trim(), StringComparison.OrdinalIgnoreCase);
                }).ToList();

                if (documentosEnLinea == null || !documentosEnLinea.Any())
                {
                    uploadStatus = $"No se encontró el código {codigo} para la línea {linea}.";
                    isError = true;
                    StateHasChanged();
                    return;
                }

                // Eliminar cada documento de esta línea específica
                foreach (var doc in documentosEnLinea)
                {
                    var ruta = GetRutaArchivoFromDoc(doc);
                    if (!string.IsNullOrWhiteSpace(ruta))
                    {
                        // Eliminar de la base de datos
                        await CodigoBarrasRepo.EliminarDocumentoPorRuta(ruta);

                        // Eliminar archivo físico
                        try
                        {
                            if (File.Exists(ruta))
                            {
                                File.Delete(ruta);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error al eliminar archivo físico: {ex.Message}");
                        }
                    }
                }

                // Verificar si quedan otros documentos para este código
                var documentosRestantes = await CodigoBarrasRepo.ObtenerDocumentosPorCodigo(codigo);
                var quedanDocumentos = documentosRestantes != null && documentosRestantes.Any();

                if (!quedanDocumentos)
                {
                    // Si no quedan documentos, eliminar el código también
                    await CodigoBarrasRepo.EliminarCodigoDeBarrasYDocumentos(codigo);
                    uploadStatus = $"Código {codigo} eliminado completamente de la línea {linea} (no quedaban más registros).";
                    registeredBarcodes.RemoveAll(r => r.Barcode == codigo);
                }
                else
                {
                    uploadStatus = $"Código {codigo} eliminado específicamente para la línea {linea}. Otros registros mantenidos.";
                }

                isError = false;
                documentosRegistrados = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();

                StateHasChanged();
                await Task.Delay(100);
                await RefreshTableAsync();
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al eliminar código específico: {ex.Message}";
                isError = true;
                Console.WriteLine($"Error en EliminarCodigoPorLinea: {ex}");
            }
            finally
            {
                isUploading = false;
                StateHasChanged();
            }
        }

        // MÉTODOS DE ELIMINACIÓN EXISTENTES (modificados para trabajar correctamente)
        private async Task EliminarTodoPorCodigo(string codigo)
        {
            if (isUploading) return;

            try
            {
                var confirmar = await JSRuntime.InvokeAsync<bool>("confirm",
                    $"¿Estás seguro que deseas eliminar TODOS los registros del código '{codigo}' en TODAS las líneas?");

                if (!confirmar) return;

                isUploading = true;
                uploadStatus = "Eliminando código completo...";
                StateHasChanged();
                await Task.Delay(50);

                var eliminado = await CodigoBarrasRepo.EliminarCodigoDeBarrasYDocumentos(codigo);

                if (eliminado)
                {
                    documentosRegistrados = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();
                    registeredBarcodes.RemoveAll(r => r.Barcode == codigo);

                    uploadStatus = $"Código de barras {codigo} y todos sus registros fueron eliminados completamente.";
                    isError = false;

                    //StateHasChanged();
                    //await Task.Delay(100);
                    await RefreshTableAsync();
                }
                else
                {
                    uploadStatus = $"No se encontró el código {codigo} para eliminar.";
                    isError = true;
                }
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error: {ex.Message}";
                isError = true;
                Console.WriteLine($"Error en EliminarTodoPorCodigo: {ex}");
            }
            finally
            {
                isUploading = false;
                StateHasChanged();
            }
        }

        private async Task EliminarRegistro(DocumentoRegistro doc)
        {
            if (isUploading) return;

            try
            {
                var confirmar = await JSRuntime.InvokeAsync<bool>("confirm",
                    $"¿Eliminar el documento {doc.NombreArchivo} del código {doc.Codigo}?");

                if (!confirmar) return;

                isUploading = true;
                uploadStatus = "Eliminando documento...";
                StateHasChanged();
                await Task.Delay(50);


                var documentoEliminado = await CodigoBarrasRepo.EliminarDocumento(doc.Id);

                if (!documentoEliminado)
                {
                    uploadStatus = "No se pudo eliminar el documento de la base de datos.";
                    isError = true;
                    StateHasChanged();
                    return;
                }

                var codigoDoc = GetCodigoFromDoc(doc) ?? doc.Codigo;

                // Verificar si quedan documentos para este código
                var documentosRestantes = await CodigoBarrasRepo.ObtenerDocumentosPorCodigo(codigoDoc);
                var quedanDocumentos = documentosRestantes != null && documentosRestantes.Any();

                if (!quedanDocumentos)
                {
                    await CodigoBarrasRepo.EliminarCodigoDeBarrasYDocumentos(codigoDoc);
                    uploadStatus = $"Documento eliminado correctamente. Código de barras {codigoDoc} también fue eliminado (no quedaban más documentos).";
                    registeredBarcodes.RemoveAll(r => r.Barcode == codigoDoc);
                }
                else
                {
                    uploadStatus = "Documento eliminado correctamente.";
                }

                isError = false;
                documentosRegistrados = await CodigoBarrasRepo.ObtenerTodosLosDocumentos();

                StateHasChanged();
                //await Task.Delay(100);
                //await InvokeAsync(StateHasChanged);
                await RefreshTableAsync();
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al eliminar: {ex.Message}";
                isError = true;
                Console.WriteLine($"Error en EliminarRegistro: {ex}");
            }
            finally
            {
                isUploading = false;
                StateHasChanged();
            }
        }

        // MÉTODOS COMPATIBILIDAD
        private async Task EliminarSoloCodigo(string codigo)
        {
            await EliminarTodoPorCodigo(codigo);
        }

        private async Task DeleteRegistration(BarcodeRegistration registration)
        {
            await EliminarTodoPorCodigo(registration.Barcode);
        }

        private void CancelRegistration()
        {
            foreach (var file in filesToUpload)
            {
                try
                {
                    if (File.Exists(file.TempFilePath))
                    {
                        File.Delete(file.TempFilePath);
                    }
                }
                catch { }
            }

            showRegistrationForm = false;
            filesToUpload.Clear();
            newRegistration = new BarcodeRegistration();
            archivosSeleccionadosDesplegable.Clear();
            archivosPorCategoria.Clear();
            mostrarDesplegableArchivos = false;
            categoriaSeleccionada = null;
            docEditado = null;
            currentBarcode = "";
            uploadStatus = "Registro cancelado";
            StateHasChanged();
        }

        private void ViewRegisteredBarcode(string barcode)
        {
            NavigationManager.NavigateTo($"/codigo-de-barras?barcode={barcode}");
        }

        private void NavigateToScanner()
        {
            NavigationManager.NavigateTo("/codigo-de-barras");
        }

        private async Task RefreshTableAsync()
        {
            NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);
        }

        private async Task EditarRegistro(DocumentoRegistro doc)
        {
            try
            {
                Console.WriteLine("=== INICIANDO EDICIÓN ===");

                showRegistrationForm = false;
                filesToUpload.Clear();
                docEditado = null;
                categoriaSeleccionada = null;
                newRegistration = new BarcodeRegistration();
                archivosSeleccionadosDesplegable.Clear();
                archivosPorCategoria.Clear();
                mostrarDesplegableArchivos = false;

                StateHasChanged();
                await Task.Delay(10);

                docEditado = doc;
                currentBarcode = doc.Codigo;
                categoriaSeleccionada = doc.CategoriaId;

                newRegistration = new BarcodeRegistration
                {
                    Barcode = doc.Codigo,
                    Description = doc.Descripcion,
                    Linea = GetLineaFromDoc(doc) ?? "",
                    RegistrationDate = doc.FechaCreacion,
                    ArchivosExistentesSeleccionados = new List<DocumentoRegistro>()
                };

                long fileSize = 0;
                bool fileExists = false;

                try
                {
                    var ruta = GetRutaArchivoFromDoc(doc);
                    if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta))
                    {
                        fileSize = new FileInfo(ruta).Length;
                        fileExists = true;
                    }
                    else
                    {
                        Console.WriteLine($"ADVERTENCIA: Archivo no encontrado: {ruta}");
                        fileSize = 0;
                    }

                    var fileModel = new FileUploadModel
                    {
                        FileName = doc.NombreArchivo,
                        TempFilePath = ruta,
                        Descripcion = doc.Descripcion,
                        CategoriaId = doc.CategoriaId,
                        ContentType = MimeTypes.GetMimeType(doc.NombreArchivo),
                        Size = fileSize
                    };

                    filesToUpload.Add(fileModel);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al obtener información del archivo: {ex.Message}");
                    fileSize = 0;
                }

                showRegistrationForm = true;

                Console.WriteLine($"DEBUG - showRegistrationForm: {showRegistrationForm}");
                Console.WriteLine($"DEBUG - currentBarcode: {currentBarcode}");
                Console.WriteLine($"DEBUG - filesToUpload count: {filesToUpload.Count}");
                Console.WriteLine($"DEBUG - Archivo existe: {fileExists}");

                StateHasChanged();
                await Task.Delay(50);
                StateHasChanged();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR en EditarRegistro: {ex.Message}");
                uploadStatus = $"Error al cargar registro para edición: {ex.Message}";
                isError = true;
                StateHasChanged();
            }
        }

        private List<FileUploadModel> ObtenerArchivosDeRuta(string rutaArchivo)
        {
            var files = new List<FileUploadModel>();

            try
            {
                if (!string.IsNullOrEmpty(rutaArchivo) && File.Exists(rutaArchivo))
                {
                    var fileInfo = new FileInfo(rutaArchivo);

                    files.Add(new FileUploadModel
                    {
                        FileName = fileInfo.Name,
                        ContentType = MimeTypes.GetMimeType(fileInfo.Name),
                        Size = fileInfo.Length,
                        TempFilePath = rutaArchivo
                    });
                }
            }
            catch (Exception ex)
            {
                uploadStatus = $"Error al cargar archivos existentes: {ex.Message}";
                isError = true;
                StateHasChanged();
            }

            return files;
        }
    }
}