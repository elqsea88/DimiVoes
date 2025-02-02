using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components.Forms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Transactions;

namespace DimiVoestalpine.Components.Pages
{
    public partial class CatalogoIng
    {
        internal List<CatalogoIngEntity> Collection { get; set; } = default!;

        internal string ErrorMessage { get; set; } = string.Empty;

        internal string ErrorDetails { get; set; } = string.Empty;

        internal string SuccessMessage { get; set; } = string.Empty;

        internal bool DisableButton { get; set; } = true;
        internal bool MaterialLoaded { get; set; } = true;
        private bool ShowConfirmation { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                var data = (await catalogoIngRepository.GetCatalogoIngAsync()).ToList();
                if (data != null && data.Count != 0)
                {
                    Collection = data;
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al cargar catalogo de ingenieria. \n {ex.InnerException?.Message!}");
            }
        }

        private async Task<GridDataProviderResult<CatalogoIngEntity>> CatalogoIngDataProvider(GridDataProviderRequest<CatalogoIngEntity> request)
        {
            Collection ??= (await GetCatalogoIngAsync()).ToList();
            return await Task.FromResult(request.ApplyTo(Collection));
        }

        private async Task<IEnumerable<CatalogoIngEntity>> GetCatalogoIngAsync()
        {
            return await catalogoIngRepository.GetCatalogoIngAsync();
        }

        public async Task SaveCatalog()
        {
            this.DisableButton = true;
            try
            {
                var saved = await this.catalogoIngRepository.SaveCatalogoIngAsync(Collection);
                if (saved)
                {
                    await MostrarMensajeSuccess("Lista de catalogo de ingenieria guardada.");
                    this.MaterialLoaded = true;
                }
            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Lista de catalogo de ingenieria no guardada. \n {ex.InnerException?.Message!}");
            }
        }

        public async Task LoadTxtFilesAsync(InputFileChangeEventArgs e)
        {
            try
            {
                var internalList = new List<CatalogoIngEntity>();
                DisableButton = false;

                var file = e.File;

                using (var stream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024)) // Limita a 5 MB
                {
                    using (var reader = new StreamReader(stream))
                    {
                        int lineNumber = 0; // Contador de líneas
                        while (true)
                        {
                            var line = await reader.ReadLineAsync();
                            if (line == null)
                            {
                                break;
                            }
                            lineNumber++; // Incrementar el contador
                            // Saltar la primera línea
                            if (lineNumber == 1 || lineNumber == 2)
                            {
                                continue;
                            }
                            else
                            {
                                string[] row = null!;
                                if (IsValidRow(line, ref row))
                                {
                                    internalList.Add(CreateRecord(row));
                                }
                            }
                        }
                    }
                }

                if (internalList.Any())
                {
                    this.Collection = internalList;
                }
                else
                {
                    this.Collection = null;
                    await MostrarMensajeError($"Error al leer archivo de catalogo de ingenieria.");
                }

            }
            catch (Exception ex)
            {
                this.Collection = null;
                await MostrarMensajeError($"Error al leer archivo de catalogo de ingenieria. \n {ex.InnerException?.Message!}");
                DisableButton = true;
            }
        }

        internal CatalogoIngEntity CreateRecord(string[] record)
        {
            var cat = new CatalogoIngEntity();
            try
            {
                cat.ItemMaterial = CleanRecordValue(record[1]);
                cat.Seca = CleanRecordValue(record[2]);
                cat.Binder = CleanRecordValue(record[3]);
                return cat;
            }
            catch (Exception)
            {

                throw;
            }
        }

        internal bool IsValidRow(string line, ref string[] row)
        {
            try
            {
                if (string.IsNullOrEmpty(line))
                {
                    return false;
                }

                row = line.Split("|");
                if (row.Any())
                {
                    return !string.IsNullOrEmpty(row[1]);
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        internal string CleanRecordValue(string data)
        {
            data = data.Replace(",", ".");
            data = data.Trim();
            return data;
        }

        private async Task MostrarMensajeError(string mensaje)
        {
            ErrorMessage = mensaje;
            await InvokeAsync(StateHasChanged);

            var timer = new System.Timers.Timer(12000);
            timer.Elapsed += async (sender, e) =>
            {
                ErrorMessage = string.Empty;
                await InvokeAsync(StateHasChanged);
                timer.Dispose();
            };
            timer.Start();
        }
        private async Task MostrarMensajeSuccess(string mensaje)
        {
            SuccessMessage = mensaje;
            await InvokeAsync(StateHasChanged);

            var timer = new System.Timers.Timer(12000);
            timer.Elapsed += async (sender, e) =>
            {
                SuccessMessage = string.Empty;
                await InvokeAsync(StateHasChanged);
                timer.Dispose();
            };
            timer.Start();
        }
        private void CloseModal()
        {
            ShowConfirmation = false;
        }
        private async Task ConfirmOverwrite()
        {
            ShowConfirmation = false;

            //await UpdateInsertOrdenesAsync();
        }
    }
}
