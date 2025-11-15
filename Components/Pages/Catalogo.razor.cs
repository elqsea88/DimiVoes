using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DimiVoestalpine.Components.Pages
{
    public partial class Catalogo
    {
        // Datos
        private List<Fantasma> _allData = new();
        public List<Fantasma> FilteredData { get; private set; } = new();

        // Búsqueda
        private string _searchTerm = string.Empty;
        public string SearchTerm
        {
            get => _searchTerm;
            set
            {
                _searchTerm = value;
                InvokeAsync(StateHasChanged); // Actualiza UI al escribir
            }
        }

        // Estado
        internal string ErrorMessage { get; set; } = string.Empty;
        internal string SuccessMessage { get; set; } = string.Empty;
        internal bool DisableButton { get; set; } = true;
        internal bool MaterialLoaded { get; set; }
        private bool ShowWarning { get; set; }

        // Carga inicial
        protected override async Task OnInitializedAsync()
        {
            try
            {
                _allData = (await fantasmaRepository.GetFantasmasAsync()).ToList();
                FilteredData = new List<Fantasma>(_allData);
                MaterialLoaded = _allData.Any();
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al cargar catálogo. \n{ex.InnerException?.Message}");
            }
        }

        // Búsqueda
        private async Task ApplySearch()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SearchTerm))
                {
                    FilteredData = new List<Fantasma>(_allData);
                }
                else
                {
                    var term = SearchTerm.Trim();
                    FilteredData = _allData
                        .Where(item =>
                            item.Lmatal.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                            (item.Material?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                            (item.Descripcion?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                            (item.Pos?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                            (item.Componente?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                            item.Cantidad.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al buscar: {ex.Message}");
            }
        }

        // Limpiar búsqueda
        private async Task ClearSearch()
        {
            SearchTerm = string.Empty;
            FilteredData = new List<Fantasma>(_allData);
            await InvokeAsync(StateHasChanged);
        }

        private bool ShowDuplicatesModal { get; set; } = false;
        private List<Fantasma> DuplicateRecords { get; set; } = new List<Fantasma>();
        private string DuplicatesMessage { get; set; } = string.Empty;

        // Cargar archivo TXT
        public async Task LoadTxtFilesAsync(InputFileChangeEventArgs e)
        {
            try
            {
                var internalList = new List<Fantasma>();
                DuplicateRecords = new List<Fantasma>();
                DisableButton = false;

                using (var stream = e.File.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024))
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = await reader.ReadLineAsync()) != null)
                    {
                        string[] row = line.Split("|");
                        if (row.Length >= 7 && int.TryParse(row[1], out _))
                        {
                            var newItem = new Fantasma
                            {
                                Lmatal = int.Parse(CleanRecordValue(row[1])),
                                Material = CleanRecordValue(row[2]),
                                Descripcion = CleanRecordValue(row[3]),
                                Pos = CleanRecordValue(row[4]),
                                Componente = CleanRecordValue(row[5]),
                                Cantidad = decimal.Parse(CleanRecordValue(row[6]))
                            };

                            // Verificar duplicados COMPLETOS (todos los campos)
                            if (internalList.Any(existing =>
                                existing.Lmatal == newItem.Lmatal &&
                                existing.Material == newItem.Material &&
                                existing.Descripcion == newItem.Descripcion &&
                                existing.Pos == newItem.Pos &&
                                existing.Componente == newItem.Componente &&
                                existing.Cantidad == newItem.Cantidad))
                            {
                                DuplicateRecords.Add(newItem);
                            }
                            else
                            {
                                internalList.Add(newItem);
                            }
                        }
                    }
                }

                if (DuplicateRecords.Any())
                {
                    DuplicatesMessage = $"Se encontraron {DuplicateRecords.Count} registros idénticos en el archivo.";
                    ShowDuplicatesModal = true;
                }

                if (internalList.Any())
                {
                    _allData = internalList;
                    FilteredData = new List<Fantasma>(internalList);
                    await InvokeAsync(StateHasChanged);
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al procesar archivo: {ex.Message}");
            }
        }

        public async Task SaveCatalog()
        {
            ShowWarning = false; // Cierra el modal de confirmación

            // Última verificación antes de guardar
            var finalCheck = _allData
                .GroupBy(x => new { x.Lmatal, x.Material, x.Descripcion, x.Pos, x.Componente, x.Cantidad })
                .Where(g => g.Count() > 1)
                .SelectMany(g => g.ToList())
                .ToList();

            if (finalCheck.Any())
            {
                DuplicateRecords = finalCheck;
                DuplicatesMessage = $"⚠️ Advertencia: {finalCheck.Count} registros duplicados encontrados. ¿Desea guardar de todos modos?";
                ShowDuplicatesModal = true;
                return;
            }

            await ExecuteSave();
        }

        private async Task ContinueSaving()
        {
            ShowDuplicatesModal = false;
            ShowWarning = false; // Añade esta línea
            await ExecuteSave();
        }
        private async Task ExecuteSave()
        {
            try
            {
                var saved = await fantasmaRepository.SaveFantasmasAsync(_allData);
                if (saved) await MostrarMensajeSuccess("Datos guardados correctamente.");
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al guardar: {ex.Message}");
            }
        }

        private void CloseDuplicatesModal()
        {
            ShowDuplicatesModal = false;
            DuplicateRecords.Clear();
        }








        // Guardar catálogo
        //public async Task SaveCatalog()
        //{
        //    ShowWarning = false;
        //    DisableButton = true;
        //    try
        //    {
        //        var saved = await fantasmaRepository.SaveFantasmasAsync(_allData);
        //        if (saved)
        //        {
        //            await MostrarMensajeSuccess("Lista de ingeniería guardada correctamente.");
        //            MaterialLoaded = true;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        DisableButton = false;
        //        await MostrarMensajeError($"Error al guardar: {ex.Message}");
        //    }
        //}

        // Métodos auxiliares
        private string CleanRecordValue(string data)
        {
            return data?.Replace(",", ".").Trim() ?? string.Empty;
        }

        private async Task MostrarMensajeError(string mensaje)
        {
            ErrorMessage = mensaje;
            await InvokeAsync(StateHasChanged);
            await Task.Delay(12000);
            ErrorMessage = string.Empty;
            await InvokeAsync(StateHasChanged);
        }

        private async Task MostrarMensajeSuccess(string mensaje)
        {
            SuccessMessage = mensaje;
            await InvokeAsync(StateHasChanged);
            await Task.Delay(12000);
            SuccessMessage = string.Empty;
            await InvokeAsync(StateHasChanged);
        }

        // Modal de confirmación
        public void ConfirmSave()
        {
            ShowWarning = true;
        }

        public void CloseModal()
        {
            ShowWarning = false;
            DisableButton = true;
        }
    }
}