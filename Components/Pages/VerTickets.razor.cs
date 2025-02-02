using Azure.Core;
using BlazorBootstrap;
using DimiVoestalpine.Components.Layout;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Microsoft.Maui.Animations;
using NetBarcode;
using System;
using System.Collections.Generic;
using System.Globalization;

using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using ZXing;
using ZXing.Common;
using IronBarCode;
using System.IO;
using System.Drawing.Imaging;
using Microsoft.IdentityModel.Tokens;
using BarcodeWriter = IronBarCode.BarcodeWriter;





namespace DimiVoestalpine.Components.Pages
{
    public partial class VerTickets
    {
        

        internal List<ViewTickets> Collection { get; set; } = default!;
        internal List<ViewTicketsDetails> CollectionDetails { get; set; } = default!;

        internal string ErrorMessage { get; set; } = string.Empty;
        internal string ErrorDetails { get; set; } = string.Empty;
        internal string SuccessMessage { get; set; } = string.Empty;
        internal string SuccessTest { get; set; } = string.Empty;
        internal bool DisableButton { get; set; } = true;
        internal bool DisableSearch { get; set; } = false;
        internal string LoteToSearch { get; set; } = string.Empty;
        internal bool HideGrid { get; set; } = false;
        internal ViewTickets? Ticket { get; set; }
        private List<ViewTickets>? Tickets { get; set; }
        public string BarCodeImage { get; set; } = string.Empty;
        public string BarCodeBinderImage { get; set; } = string.Empty;

        private HashSet<ViewTickets> selectedTickets = new();
        private HashSet<ViewTicketsDetails> selectedTicketsDetails = new();
        private DateOnly date = DateOnly.FromDateTime(DateTime.Now);
        private bool ShowConfirmation { get; set; } = false;
        private string FormattedDate()
        {
            var cultureInfo = new CultureInfo("es-ES");
            cultureInfo.DateTimeFormat.AbbreviatedMonthGenitiveNames = new string[]
            {
            "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic", ""
            };

            return DateTime.Now.ToString("dd/MMM/yyyy", cultureInfo);
        }
        protected void OnAfterRender()
        {
            CollectionDetails.ForEach(x =>
            {
                x.IsSelected = false;
            });
        }
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                CollectionDetails.ForEach(x =>
                {
                    x.IsSelected = false;
                });
            }
        }

        protected override async Task OnInitializedAsync()
        {
            try
            {
                CollectionDetails = new List<ViewTicketsDetails>();
                this.Collection = new List<ViewTickets>();
                var list = await ticketsRepository.GetTicketsAsync();
                if (list != null)
                {
                    this.Collection = list.ToList();
                    foreach (var item in Collection)
                    {
                        CollectionDetails.AddRange(GetTicketsDetail(item.OP));
                    }
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await MostrarMensajeError("No hay ordenes de produccion cargadas.");
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error en cargar ordernes. {ex.Message}");
            }
        }

        private async Task<GridDataProviderResult<ViewTickets>> TicketsDataProvider(GridDataProviderRequest<ViewTickets> request)
        {
            Collection ??= (await GetTicketsAsync()).ToList();

            return await Task.FromResult(request.ApplyTo(Collection));
        }

        private async Task<IEnumerable<ViewTickets>> GetTicketsAsync()
        {
            return await this.ticketsRepository.GetTicketsAsync();
        }
        //private async Task GetTicketByLoteAsync()
        //{
        //    int.TryParse(LoteToSearch, out var result);
        //    if (!string.IsNullOrEmpty(LoteToSearch))
        //    {
        //        Ticket = await this.ticketsRepository.GetTicketByLoteAsync(result);
        //        if (Ticket == null)
        //        {
        //            await MostrarMensajeError("Orden no cargada en sistema.");
        //            return;
        //        }
        //        else
        //        {
        //            Tickets = new List<ViewTickets>();
        //            DisableButton = false;
        //            HideGrid = true;
        //            Collection.Where(x => x.OP == Ticket.OP).ToList().ForEach(x =>
        //            {
        //                x.IsSelected = true;
        //            });

        //        }
        //        Tickets = Collection.Where(x => x.IsSelected).ToList();
        //        foreach (var item in Tickets)
        //        {
        //            CollectionDetails.Where(x => x.OP == item.OP).ToList().ForEach(x =>
        //            {
        //                x.IsSelected = true;
        //            });
        //        }
        //        var details = CollectionDetails.Where(x => x.IsSelected).ToList();
        //        Tickets = Transfor(details);
        //        if (Tickets != null && Tickets.Any())
        //        {
        //            foreach (var tickets in Tickets)
        //            {
        //                tickets.BarCodeImage = GenerateBarCode(tickets);
        //            }
        //            DisableButton = false;
        //            HideGrid = true;
        //        }
        //    }
        //    else
        //    {
        //        var details = CollectionDetails.Where(x => x.IsSelected).ToList();
        //        Tickets = Transfor(details);
        //        if (Tickets != null && Tickets.Any())
        //        {
        //            foreach (var tickets in Tickets)
        //            {
        //                tickets.BarCodeImage = GenerateBarCode(tickets);
        //            }
        //            DisableButton = false;
        //            HideGrid = true;
        //        }
        //    }
        //}

        public async Task PrintTickets()
        {
            await jsRuntime.InvokeVoidAsync("printSection", "receipt");
        }


        //2 codigos

        private async Task GetTicketByLoteAsync()
        {
            int.TryParse(LoteToSearch, out var result);
            if (!string.IsNullOrEmpty(LoteToSearch))
            {
                Ticket = await this.ticketsRepository.GetTicketByLoteAsync(result);
                if (Ticket == null)
                {
                    await MostrarMensajeError("Orden no cargada en sistema.");
                    return;
                }
                else
                {
                    Tickets = new List<ViewTickets>();
                    DisableButton = false;
                    HideGrid = true;
                    Collection.Where(x => x.OP == Ticket.OP).ToList().ForEach(x =>
                    {
                        x.IsSelected = true;
                    });
                }
                Tickets = Collection.Where(x => x.IsSelected).ToList();
                foreach (var item in Tickets)
                {
                    CollectionDetails.Where(x => x.OP == item.OP).ToList().ForEach(x =>
                    {
                        x.IsSelected = true;
                    });
                }
                var details = CollectionDetails.Where(x => x.IsSelected).ToList();
                Tickets = Transfor(details);
                if (Tickets != null && Tickets.Any())
                {
                    foreach (var tickets in Tickets)
                    {
                        // Generar primer código de barras con la información completa
                        tickets.BarCodeImage = GenerateBarCode(tickets);

                        // Generar segundo código de barras con solo el Binder
                        tickets.BarCodeBinderImage = GenerateBarCodeForBinder(tickets);
                    }
                    DisableButton = false;
                    HideGrid = true;
                }
            }
            else
            {
                var details = CollectionDetails.Where(x => x.IsSelected).ToList();
                Tickets = Transfor(details);
                if (Tickets != null && Tickets.Any())
                {
                    foreach (var tickets in Tickets)
                    {
                        // Generar primer código de barras con la información completa
                        tickets.BarCodeImage = GenerateBarCode(tickets);

                        // Generar segundo código de barras con solo el Binder
                        tickets.BarCodeBinderImage = GenerateBarCodeForBinder(tickets);
                    }
                    DisableButton = false;
                    HideGrid = true;
                }
            }
        }

        private void CloseModal()
        {
            ShowConfirmation = false;
        }
        private async Task ConfirmOverwrite()
        {
            ShowConfirmation = false;

            await Update();
        }
        private async Task Update()
        {
            try
            {
                string mensaje = string.Empty;

                //Lista de tubulares que estan en BD
                var lstV = new List<OrdenProduccion>();
                foreach (var item in Collection)
                {
                    OrdenProduccion op = new OrdenProduccion();
                    op.Item = item.Item;
                    op.Binder = item.Binder;
                    op.Seca = item.Seca;
                    lstV.Add(op);
                }
                var lstTubulares = await tubularesRepository.GetMatTubularesAsync(lstV);
                //Validar esta lista que concuerde la seca con la que existe en BD
                var lstTubularSeca = from a in lstTubulares
                                     join b in lstV on a.NpSap equals b.Item.ToString()
                                     select new { a, b };
                foreach (var item in lstTubularSeca)
                {
                    if (!string.IsNullOrEmpty(item.b.Binder))
                    {
                        mensaje += $"Los Items tipo tubular no deben contener binder. \n";

                    }
                    if (item.a.NpMezcla != item.b.Seca)
                    {
                        mensaje += $"La combinacion {item.b.Item} con {item.b.Seca} no existe. \n";
                    }
                }
                // Crear una lista de NpSap desde lstTubulares
                var lstTubularesNpSap = lstTubulares.Select(b => b.NpSap).ToList();

                // Filtrar internalList para obtener elementos que no están en lstTubulares
                var lstinternal = Collection
                                  .Where(a => !lstTubularesNpSap.Contains(a.Item.ToString()))
                                  .ToList();


                var validItems = lstinternal.Where(op => string.IsNullOrEmpty(op.Seca) || string.IsNullOrEmpty(op.Binder)).ToList();
                if (!validItems.Any())
                {
                    if (await ticketsRepository.ValidateSecaOrBinder(lstinternal))
                    {
                        if (!string.IsNullOrEmpty(mensaje))
                        {
                            await MostrarMensajeError(mensaje);
                            return;
                        }
                        var result = await ticketsRepository.UpdateTickets(Collection);
                        if (result)
                        {
                            await MostrarMensajeSuccess(mensaje + "Registros actualizados correctamente");
                            await OnInitializedAsync();
                        }
                    }
                    else
                    {
                        await MostrarMensajeError($"No existe alguna de las siguientes combinaciones Seca/Binder.");
                    }
                }
                else
                {
                    await MostrarMensajeError(mensaje + "No existe alguna de las siguientes combinaciones Seca/Binder.");

                }
            }
            catch (Exception ex)
            {
                this.DisableButton = false;
                await MostrarMensajeError($"Error al actualizar los registros. {ex.Message}");
            }
        }

        private async Task UpdateModal()
        {
            // Mostrar mensaje de confirmación para sobreescribir
            ShowConfirmation = true;
            return;
        }


        private async Task Clean()
        {
            //OnAfterRender();
            date = DateOnly.FromDateTime(DateTime.Now);
            HideGrid = false;
            DisableSearch = false;
            DisableButton = true;
            LoteToSearch = "";
            Tickets = new List<ViewTickets>();
            selectedTickets = new HashSet<ViewTickets>();
            await OnInitializedAsync();
        }
        private async Task Search()
        {
            var list = await ticketsRepository.GetAllTicketByLoteAsync(date);
            CollectionDetails = new List<ViewTicketsDetails>();
            this.Collection = new List<ViewTickets>();
            if (list != null && list.Any())
            {
                this.Collection = list.ToList();
                foreach (var item in Collection)
                {
                    CollectionDetails.AddRange(GetTicketsDetail(item.OP));
                }
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await MostrarMensajeError("No hay ordenes de produccion cargadas.");
            }
        }
        private async Task SearchTest()
        {
            var list = await ticketsRepository.GetAllTicketByLoteAsync(date);
            CollectionDetails = new List<ViewTicketsDetails>();
            this.Collection = new List<ViewTickets>();
            if (list != null && list.Any())
            {
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await MostrarMensajeTest("");
            }
        }
        //private string GenerateBarCode()
        //{
        //    string BarCodeNumber = string.Empty;
        //    if (Ticket != null)
        //    {
        //        BarCodeNumber += Ticket.OP.ToString();
        //        BarCodeNumber += "001";
        //        BarCodeNumber += Ticket.Mezclas.ToString("D3");
        //        long.TryParse(BarCodeNumber, out var result);
        //        // 243614  OP
        //        // 001     No consecutivo de mezcla impresa
        //        // 0190    Total de mezclas
        //        var barcode = new Barcode(result.ToString());
        //        BarCodeImage = barcode.GetBase64Image();
        //    }

        //    return BarCodeImage;
        //}

        private string GenerateBarCode(ViewTickets tickets)
        {
            string BarCodeNumber = string.Empty;
            if (tickets != null)
            {
                // Asegúrate de que la concatenación sea adecuada
                BarCodeNumber += tickets.OpSap.ToString(); // Orden
              //  BarCodeNumber += tickets.Binder; // Orden

                // Formateamos el número de mezcla con dos dígitos si es necesario
                string mezclaFormateada = (tickets.Mezclas < 10) ? "0" + tickets.Mezclas.ToString() : tickets.Mezclas.ToString();
                BarCodeNumber += mezclaFormateada;  // Número de mezclas con formato "01", "02", ..., "10", "11"

                // Convertimos IsDouble a 1 o 0
                BarCodeNumber += (tickets.IsDouble ? "1" : "0");  // Cambia true/false a 1/0

                // Aquí generamos el código de barras
                var barcodeWriter = new ZXing.BarcodeWriter
                {
                    // Format = ZXing.BarcodeFormat.CODE_39,  // Si quieres un formato distinto
                    // Format = ZXing.BarcodeFormat.QR_CODE,
                    // Format = ZXing.BarcodeFormat.DATA_MATRIX,
                    Format = ZXing.BarcodeFormat.CODE_128,  // Cambiar a CODE_128
                    Options = new ZXing.Common.EncodingOptions
                    {
                        Width = 400, // Ajustar el tamaño si es necesario
                        Height = 100 // Ajustar el alto si es necesario
                    }
                };

                var barcodeBitmap = barcodeWriter.Write(BarCodeNumber);
                using (var ms = new MemoryStream())
                {
                    barcodeBitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var base64Image = Convert.ToBase64String(ms.ToArray());
                    BarCodeImage = base64Image;
                }
            }

            return BarCodeImage;
        }

        private string GenerateBarCodeForBinder(ViewTickets tickets)
        {
            string BarCodeNumber = string.Empty;
            if (tickets != null)
            {
                // Solo concatenamos el valor de Binder
                BarCodeNumber += tickets.Binder.ToString();

                // Aquí generamos el código de barras
                var barcodeWriter = new ZXing.BarcodeWriter
                {
                    Format = ZXing.BarcodeFormat.CODE_128,  // Cambiar a CODE_128
                    Options = new ZXing.Common.EncodingOptions
                    {
                        Width = 400, // Ajustar el tamaño si es necesario
                        Height = 100 // Ajustar el alto si es necesario
                    }
                };

                var barcodeBitmap = barcodeWriter.Write(BarCodeNumber);
                using (var ms = new MemoryStream())
                {
                    barcodeBitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var base64Image = Convert.ToBase64String(ms.ToArray());
                    BarCodeImage = base64Image;
                }
            }

            return BarCodeImage;
        }

        //private string GenerateBarCode(ViewTickets tickets)
        //{
        //    if (tickets == null || string.IsNullOrEmpty(tickets.OP.ToString()) ||
        //        string.IsNullOrEmpty(tickets.Item.ToString()) ||
        //        string.IsNullOrEmpty(tickets.Binder.ToString()))
        //    {
        //        throw new ArgumentException("Los datos del ticket son inválidos.");
        //    }

        //    try
        //    {
        //        // Concatenar los datos del ticket
        //        string barCodeNumber = $"{tickets.OP}{tickets.Item}{tickets.Binder}";

        //        // Crear el código de barras
        //        var barcode = BarcodeWriter.CreateBarcode(barCodeNumber, BarcodeWriterEncoding.Code39);//code39,128

        //        // Mostrar los números debajo del código de barras
        //        barcode.AddBarcodeValueTextBelowBarcode();

        //        // Ajustar márgenes para más espacio
        //        // Ajustar tamaño del código de barras
        //        barcode.ResizeTo(800, 200);

        //        // Guardar como imagen Base64
        //        byte[] barcodeBytes = barcode.ToPngBinaryData();
        //        return Convert.ToBase64String(barcodeBytes);
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Error al generar el código de barras: {ex.Message}");
        //        return null;
        //    }
        //}



        private void OnSelectedItemsChanged(HashSet<ViewTickets> tickets)
        {
            if (tickets != null && tickets.Any())
            {

                selectedTickets = tickets is not null && tickets.Any() ? tickets : new();
                CollectionDetails.ForEach(x =>
                {
                    x.IsSelected = false;
                });
                if (selectedTickets.Count() > 0)
                {
                    foreach (var item in selectedTickets)
                    {
                        CollectionDetails.Where(x => x.OP == item.OP).ToList().ForEach(x =>
                        {
                            x.IsSelected = true;
                        });
                    }

                    DisableSearch = true;
                    LoteToSearch = string.Empty;
                }
                else
                {
                    DisableSearch = false;
                }
            }
            else
            {
                CollectionDetails.ForEach(x =>
                {
                    x.IsSelected = false;
                });
            }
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
        private async Task MostrarMensajeTest(string mensaje)
        {
            ErrorMessage = mensaje;
            await InvokeAsync(StateHasChanged);

            var timer = new System.Timers.Timer(100);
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
        private IEnumerable<ViewTicketsDetails> GetTicketsDetail(int idTicket)
        {
            List<ViewTicketsDetails> ticketsDetails = new List<ViewTicketsDetails>();
            var lst = Collection.Where(i => i.OP == idTicket).FirstOrDefault();
            for (int i = 0; i < lst.Mezclas; i++)
            {
                ViewTicketsDetails viewTicketsDetails = new ViewTicketsDetails();
                viewTicketsDetails.Id = lst.Id;
                viewTicketsDetails.Item = lst.Item;
                viewTicketsDetails.OP = lst.OP;
                viewTicketsDetails.OpSap = lst.OpSap;
                viewTicketsDetails.Descripcion = lst.Descripcion;
                viewTicketsDetails.Diametro = lst.Diametro;
                viewTicketsDetails.Seca = lst.Seca;
                viewTicketsDetails.TotalSeca = lst.TotalSeca;
                viewTicketsDetails.Binder = lst.Binder;
                viewTicketsDetails.TotalBinder = lst.TotalBinder;
                viewTicketsDetails.IsDouble = lst.IsDouble;
                viewTicketsDetails.Mezclas = i + 1;
                ticketsDetails.Add(viewTicketsDetails);
            }
            return ticketsDetails;
        }
        private List<ViewTickets> Transfor(List<ViewTicketsDetails> details)
        {
            List<ViewTickets> tickets = new List<ViewTickets>();
            foreach (var lst in details)
            {
                ViewTickets viewTicketsDetails = new ViewTickets();
                viewTicketsDetails.Id = lst.Id;
                viewTicketsDetails.Item = lst.Item;
                viewTicketsDetails.OP = lst.OP;
                viewTicketsDetails.OpSap = lst.OpSap;
                viewTicketsDetails.Descripcion = lst.Descripcion;
                viewTicketsDetails.Diametro = lst.Diametro;
                viewTicketsDetails.Seca = lst.Seca;
                viewTicketsDetails.TotalSeca = lst.TotalSeca;
                viewTicketsDetails.Binder = lst.Binder;
                viewTicketsDetails.IsDouble = lst.IsDouble;
                viewTicketsDetails.TotalBinder = lst.TotalBinder;
                viewTicketsDetails.Mezclas = lst.Mezclas;
                viewTicketsDetails.MezclaTotal = Collection.Where(x => x.OP == lst.OP).Select(x => x.Mezclas).FirstOrDefault();
                tickets.Add(viewTicketsDetails);
            }
            return tickets;
        }
        private IEnumerable<ViewTicketsDetails> GetIngredients(int op)
        {
            return CollectionDetails.Where(i => i.OP == op);
        }
    }
}
