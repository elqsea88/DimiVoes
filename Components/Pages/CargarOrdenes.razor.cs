using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Repositories;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace DimiVoestalpine.Components.Pages
{
    public partial class CargarOrdenes
    {
        internal List<OrdenProduccion> Collection { get; set; } = default!;
        Grid<OrdenProduccion> grid = default!;
        internal string ErrorMessage { get; set; } = string.Empty;
        internal string ValidationMessage { get; set; } = string.Empty;
        internal string ErrorDetails { get; set; } = string.Empty;

        internal string SuccessMessage { get; set; } = string.Empty;

        internal bool DisableButton { get; set; } = true;
        private bool ShowConfirmation { get; set; } = false;
        private bool ShowValidation { get; set; } = false;


        private async Task<GridDataProviderResult<OrdenProduccion>> OrdenesDataProvider(GridDataProviderRequest<OrdenProduccion> request)
        {
            if (Collection is null)
            {
                Collection = (await GetOrdenProductionsAsync()).ToList();
            }

            return await Task.FromResult(request.ApplyTo(Collection));
        }

        private async Task<IEnumerable<OrdenProduccion>> GetOrdenProductionsAsync()
        {
            return await ordenesRepository.GetOrdenesAsync();
        }

        public async Task SaveOrder()
        {
            try
            {
                Collection.Where(x => x.IsDouble).ToList().ForEach(x =>
                {
                    double resultado = x.NoMezcla / 2;
                    if (resultado % 1 != 0)  // Verifica si hay parte decimal
                    {
                        x.NoMezcla = Math.Ceiling(resultado);  // Redondea hacia el siguiente entero
                    }
                    else
                    {
                        x.NoMezcla = resultado;
                    }
                });

                var ordenesCargadas = await ordenesRepository.ValidityOrdenesAsync(Collection);
                if (ordenesCargadas.Any())
                {
                    // Mostrar mensaje de confirmación para sobreescribir
                    ShowConfirmation = true;
                    ValidationMessage = "Las siguientes órdenes ya están cargadas:\n ! si sobreescriben afectara tambien la bitacora de eventos!\n" ;
                   

                    foreach (var orden in ordenesCargadas)
                    {
                        ValidationMessage += $"Orden: {orden.Orden}, Lote: {orden.Lote} , Fecha de carga: {orden.Fecha_Registro}\n";
                    }
                    return;
                }
                else
                {
                    await SaveOrdenesAsync();  // Guardar en la tabla principal
                }
            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Órdenes no guardadas. \n {ex.Message}");
            }
        }
        private async Task SaveOrdenesHistorialAsync()
        {
            try
            {
                await ordenesRepository.SaveOrdenesHistorialAsync(Collection);
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al guardar en la tabla secundaria: {ex.Message}");


            }
        }
        public async Task LoadTxtFilesAsync(InputFileChangeEventArgs e)
        {
            try
            {
                var internalList = new List<OrdenProduccion>();
                this.DisableButton = false;
                this.ErrorMessage = string.Empty;
                this.SuccessMessage = string.Empty;
                var file = e.File;

                // Abre el flujo de lectura
                using (var stream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024)) // Limita a 5 MB
                {
                    using (var reader = new StreamReader(stream))
                    {
                        // Lee línea por línea de manera asincrónica
                        while (true)
                        {
                            var line = await reader.ReadLineAsync();
                            if (line == null)
                            {
                                break;
                            }
                            else
                            {
                                internalList.Add(CreateRecord(line.Split("\t")));
                            }
                        }
                    }
                }

                if (internalList.Count > 0)
                {
                    string mensaje = string.Empty;

                    mensaje += Validate(internalList);
                    //Lista de tubulares que estan en BD
                    var lstTubulares = await tubularesRepository.GetMatTubularesAsync(internalList);
                    //Validar esta lista que concuerde la seca con la que existe en BD
                    var lstTubularSeca = from a in lstTubulares
                                         join b in internalList on a.NpSap equals b.Item.ToString()
                                         select new { a, b };
                    foreach (var item in lstTubularSeca)
                    {
                        if (!string.IsNullOrEmpty(item.b.Binder))
                        {
                            mensaje += $"Los Items tipo tubular no deben contener binder. \n";

                        }
                        if (item.a.NpMezcla != item.b.Seca)
                        {
                            mensaje += $"La OP: {item.b.Orden} contiene una combinacion {item.b.Item} con {item.b.Seca} que no existe. \n";
                        }
                    }
                    // Crear una lista de NpSap desde lstTubulares
                    var lstTubularesNpSap = lstTubulares.Select(b => b.NpSap).ToList();

                    // Filtrar internalList para obtener elementos que no están en lstTubulares
                    var lstinternal = internalList
                                      .Where(a => !lstTubularesNpSap.Contains(a.Item.ToString()))
                                      .ToList();


                    var validItems = lstinternal.Where(op => string.IsNullOrEmpty(op.Seca) || string.IsNullOrEmpty(op.Binder)).ToList();
                    if (validItems.Any())
                    {
                        string secasFaltantes = string.Join(", ", validItems.Where(o => string.IsNullOrEmpty(o.Seca)).Select(o => $"OP: {o.Orden}"));
                        string bindersFaltantes = string.Join(", ", validItems.Where(o => string.IsNullOrEmpty(o.Binder)).Select(o => $"OP: {o.Orden}"));
                        if (!string.IsNullOrEmpty(secasFaltantes))
                        {
                            mensaje += $"Existen secas vacias: \n{secasFaltantes} \n";
                        }
                        if (!string.IsNullOrEmpty(bindersFaltantes))
                        {
                            mensaje += $"Existen binder vacios : \n{bindersFaltantes} \n";
                        }
                    }

                    var validate = await ordenesRepository.ValidateSecaOrBinder(lstinternal);
                    if (!validate.Any() && string.IsNullOrEmpty(mensaje))
                    {
                        this.Collection = internalList;
                        await InvokeAsync(StateHasChanged);
                    }
                    else
                    {
                        string secasFaltantes = string.Join(", ", validate.Where(o => !string.IsNullOrEmpty(o.Seca)).Select(o => $"OP: {o.Orden} Seca: {o.Seca}"));
                        string bindersFaltantes = string.Join(", ", validate.Where(o => !string.IsNullOrEmpty(o.Binder)).Select(o => $"OP: {o.Orden} Binder: {o.Binder}"));
                        if (!string.IsNullOrEmpty(secasFaltantes))
                        {
                            mensaje += $"No existen las siguientes secas: \n{secasFaltantes} \n";
                        }
                        if (!string.IsNullOrEmpty(bindersFaltantes))
                        {
                            mensaje += $"No existen los siguientes binders: \n{bindersFaltantes} \n";
                        }
                        ValidationMessage = mensaje;
                        ShowValidation = true;
                        this.DisableButton = true;

                        if (Collection != null && Collection.Any())
                        {
                            Collection = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al cargar archivo. \n {ex.InnerException?.Message!}");
            }
        }
        private string Validate(List<OrdenProduccion> lst)
        {
            StringBuilder mensaje = new StringBuilder();
            foreach (var item in lst)
            {
                if (string.IsNullOrWhiteSpace(item.Orden.ToString()) || !int.TryParse(item.Orden.ToString(), out int orden) || orden <= 0)
                {
                    mensaje.AppendLine($"El campo OP es obligatorio, debe ser un número válido y mayor a cero, N# Item {item.Item}");
                }
                if (string.IsNullOrWhiteSpace(item.Lote.ToString()) || !int.TryParse(item.Lote.ToString(), out int lote) || lote <= 0)
                {
                    mensaje.AppendLine($"El campo OP.SAP es obligatorio, debe ser un número válido y mayor a cero, N# Item {item.Item}");
                }
            }
            return mensaje.ToString();
        }


        private OrdenProduccion CreateRecord(string[] record)
        {
            var orden = new OrdenProduccion();
            try
            {
                //[Item]
                int.TryParse(CleanRecordValue(record[0]), out int itemValue);
                orden.Item = itemValue;
                //[Less]
                orden.Less = CleanRecordValue(record[1]);
                //[Descripcion]
                orden.Descripcion = record[2].Trim();
                //[KgProgramados]
                string kgs = CleanRecordValue(record[3]);
                int.TryParse(kgs, out int kgValue);
                orden.KgProgramados = kgValue;
                //[NoMezcla]
                double.TryParse(CleanRecordValue(record[4]), out double mezclaValue);
                orden.NoMezcla = mezclaValue;
                //[Orden]
                int.TryParse(CleanRecordValue(record[5]), out int ordenValue);
                orden.Orden = ordenValue;
                //[Lote]
                int.TryParse(CleanRecordValue(record[6]), out int loteValue);
                orden.Lote = loteValue;
                //[Pedido]
                orden.Pedido = CleanRecordValue(record[7]);
                //[Comentario]
                orden.Comentario = CleanRecordValue(record[8]);
                //[Diametro]
                double.TryParse(CleanRecordValue(record[9]), out double diametroValue);
                orden.Diametro = diametroValue;
                //[Seca]
                orden.Seca = CleanRecordValue(record[10]);
                //[Binder]
                orden.Binder = CleanRecordValue(record[11]);
                orden.IsDouble = false;

                return orden;
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error al crear registro.";
                ErrorDetails = ex.InnerException?.Message!;
                throw;
            }
        }

        private string CleanRecordValue(string data)
        {
            data = data.Replace(",", "");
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
            ShowValidation = false;
            ShowConfirmation = false;

        }
        private async Task ConfirmOverwrite()
        {
            ShowConfirmation = false;

            await UpdateInsertOrdenesAsync();
        }

        private async Task SaveOrdenesAsync()
        {
            try
            {
                var result = await ordenesRepository.SaveOrdenesAsync(Collection);
                if (result)
                {
                    await MostrarMensajeSuccess("Registros guardados");
                }
            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Órdenes no guardadas. {ex.Message}");
            }
        }



        private async Task UpdateInsertOrdenesAsync()
        {
            try
            {
                var result = await ordenesRepository.UpdateInsertOrdenesAsync(Collection);
                if (result)
                {
                    await MostrarMensajeSuccess("Registros guardados");
                }

            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Órdenes no guardadas. {ex.Message}");
            }
        }
    }
}
