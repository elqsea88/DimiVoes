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
    public partial class Catalogo
    {
        internal List<Fantasma> Collection { get; set; } = default!;
        internal string ErrorMessage { get; set; } = string.Empty;
        internal string ErrorDetails { get; set; } = string.Empty;
        internal string SuccessMessage { get; set; } = string.Empty;
        internal bool DisableButton { get; set; } = true;
        internal bool MaterialLoaded { get; set; }
        private bool ShowWarning { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                var data = (await fantasmaRepository.GetFantasmasAsync()).ToList();
                if (data != null && data.Count != 0)
                {
                    this.MaterialLoaded = true;
                    Collection = data;
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al cargar catalogo. \n {ex.InnerException?.Message!}");
            }
        }

        private async Task<GridDataProviderResult<Fantasma>> FantasmasDataProvider(GridDataProviderRequest<Fantasma> request)
        {
            Collection ??= (await GetOrdenProductionsAsync()).ToList();
            return await Task.FromResult(request.ApplyTo(Collection));
        }

        private async Task<IEnumerable<Fantasma>> GetOrdenProductionsAsync()
        {
            return await fantasmaRepository.GetFantasmasAsync();
        }

        public async Task SaveCatalog()
        {
            ShowWarning = false;
            this.DisableButton = true;
            try
            {
                var saved = await this.fantasmaRepository.SaveFantasmasAsync(Collection);
                if (saved)
                {
                    await MostrarMensajeSuccess("Lista de ingenieria guardada.");
                    this.MaterialLoaded = true;
                }
            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Lista de ingenieria no guardada. \n {ex.InnerException?.Message!}");
            }
        }
        private void CloseModal()
        {
            ShowWarning = false;
            this.DisableButton = true;

        }
        public async Task ConfirmSave()
        {
            ShowWarning = true;
        }
        public async Task LoadTxtFilesAsync(InputFileChangeEventArgs e)
        {
            try
            {
                var internalList = new List<Fantasma>();
                DisableButton = false;

                var file = e.File;

                using (var stream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024)) // Limita a 5 MB
                {
                    using (var reader = new StreamReader(stream))
                    {
                        while (true)
                        {
                            var line = await reader.ReadLineAsync();
                            if (line == null)
                            {
                                break;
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
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al leer archivo de ingenieria. \n {ex.InnerException?.Message!}");
                DisableButton = true;
            }
        }

        internal Fantasma CreateRecord(string[] record)
        {
            var orden = new Fantasma();
            try
            {
                int.TryParse(CleanRecordValue(record[1]), out int itemValue);
                orden.Lmatal = itemValue;
                orden.Material = CleanRecordValue(record[2]);
                orden.Descripcion = CleanRecordValue(record[3]);
                orden.Pos = CleanRecordValue(record[4]);
                orden.Componente = CleanRecordValue(record[5]);
                string kgs = CleanRecordValue(record[6]);
                orden.Cantidad = decimal.Parse(kgs);

                return orden;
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
                    return int.TryParse(row[1], out int mat);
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
    }
}
