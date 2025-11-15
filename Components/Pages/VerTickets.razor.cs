    using Azure.Core;
    using BlazorBootstrap;
    using DimiVoestalpine.Components.Layout;
    using DimiVoestalpine.Domain.Entities;
    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Forms;
    using Microsoft.AspNetCore.Components.Web;
    using Microsoft.IdentityModel.Tokens;
    using Microsoft.JSInterop;
    using Microsoft.Maui.Animations;
    //using NetBarcode;
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Imaging;
    using System.Globalization;
    //using IronBarCode;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Threading.Tasks;
    using System.Timers;
    using ZXing;
    using ZXing.Common;
    using ZXing.Windows.Compatibility;
    // Alias para evitar conflictos con Bitmap e ImageFormat
    using SD = System.Drawing;
    using SDImaging = System.Drawing.Imaging;

    // Alias para IronBarCode BarcodeWriter
    //using BarcodeWriter = IronBarCode.BarcodeWriter;



    namespace DimiVoestalpine.Components.Pages
    {
        public partial class VerTickets
        {

            private System.Timers.Timer _refreshTimer;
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
            private readonly Dictionary<int, List<ViewTicketsDetails>> _ingredientsCache = new();
            private ViewTicketsDetails? Ticketlock { get; set; } // <-- Esta es la correcta
            private ViewTicketsDetails? TicketToUnlock { get; set; } // <-- Esta es la correcta
            private bool ShowUnlockConfirmation { get; set; } // <-- Esta es la correcta
            private bool ShowlockConfirmation { get; set; } // <-- Esta es la correcta

            private DateOnly date = DateOnly.FromDateTime(DateTime.Now);
            private bool ShowConfirmation { get; set; } = false;
            private Grid<ViewTickets> mainGridRef;
            private Grid<ViewTicketsDetails> detailsGridRef;

            private bool ShowTicketActionModal { get; set; } = false;
            private ViewTicketsDetails? CurrentActionTicket { get; set; }
            private bool IsBlockAction { get; set; } = true;

        // Agrega esta propiedad en la clase VerTickets
        protected Modal? actionModalRef { get; set; }



        private void OnSelectedDetailsChanged(HashSet<ViewTicketsDetails> selectedItems)
            {
                // Mantener el estado de selección previo
                foreach (var item in selectedTicketsDetails)
                {
                    item.IsSelected = false;
                }

                selectedTicketsDetails = selectedItems;

                foreach (var item in selectedTicketsDetails)
                {
                    item.IsSelected = true;
                }

                StateHasChanged();
            }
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
                    DisableButton = true;
                    CollectionDetails = new List<ViewTicketsDetails>();
                    this.Collection = new List<ViewTickets>();

                    // Cargar datos iniciales
                    await LoadData();

                    // Configurar timer para actualización automática
                    _refreshTimer = new System.Timers.Timer(300000); // 2 segundos
                    _refreshTimer.Elapsed += async (sender, e) => await RefreshData();
                    _refreshTimer.AutoReset = true;
                    _refreshTimer.Enabled = true;
                }
                catch (Exception ex)
                {
                    await MostrarMensajeError($"Error en cargar ordenes. {ex.Message}");
                }
            }

            private async Task LoadData()
            {
                try
                {
                    var ticketsFromDb = (await ticketsRepository.GetTicketsAsync())?.ToList();

                    if (ticketsFromDb == null || !ticketsFromDb.Any())
                    {
                        Collection = new List<ViewTickets>();
                        CollectionDetails = new List<ViewTicketsDetails>();
                        return;
                    }

                    // Tickets principales (agrupados por OP y OpSap)
                    Collection = ticketsFromDb
                        .GroupBy(t => new { t.OP, t.OpSap })
                        .Select(g => g.First())
                        .ToList();

                    // Detalles (todos los registros)
                    CollectionDetails = ticketsFromDb
                        .Select(t => new ViewTicketsDetails
                        {
                            Id = t.Id,
                            OP = t.OP,
                            OpSap = t.OpSap,
                            Item = t.Item,
                            Descripcion = t.Descripcion,
                            Diametro = t.Diametro,
                            Mezclas = t.NoTicket,
                            Seca = t.Seca,
                            TotalSeca = t.TotalSeca,
                            Binder = t.Binder,
                            TotalBinder = t.TotalBinder,
                            IsDouble = t.IsDouble,
                            Fecha_Registro = t.Fecha_Registro,
                            Estatus = t.Estatus,
                            NoTicket = t.NoTicket
                        })
                        .ToList();

                    Console.WriteLine($"Datos cargados: {Collection.Count} tickets principales, {CollectionDetails.Count} detalles");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error en LoadData: {ex.Message}");
                    ErrorMessage = $"Error al cargar datos: {ex.Message}";
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            }

            private async Task RefreshData()
            {
                try
                {
                    await InvokeAsync(async () =>
                    {
                        await LoadData();
                        StateHasChanged();
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al actualizar datos: {ex.Message}");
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


            public async Task PrintTickets()
            {
                await jsRuntime.InvokeVoidAsync("printSection", "receipt");
            }


            //2 codigos

            private async Task GetTicketByLoteAsync()
            {
                try
                {
                    if (!string.IsNullOrEmpty(LoteToSearch))
                    {
                        int.TryParse(LoteToSearch, out var result);
                        Ticket = await this.ticketsRepository.GetTicketByLoteAsync(result);
                        if (Ticket == null)
                        {
                            await MostrarMensajeError("Orden no cargada en sistema.");
                            ShowIndividualTickets = false;
                            return;
                        }

                        // Seleccionar todos los tickets con la misma OP
                        Collection.Where(x => x.OP == Ticket.OP).ToList().ForEach(x => x.IsSelected = true);
                    }

                    // Obtener todos los detalles seleccionados (de cualquier OP)
                    var selectedDetails = CollectionDetails.Where(x => x.IsSelected).ToList();

                    if (selectedDetails.Any())
                    {
                        // Agrupar por número de mezcla y tomar el primero de cada grupo
                        var mezclasUnicas = selectedDetails
                            .GroupBy(d => d.Mezclas)  // Agrupar por número de mezcla
                            .Select(g => g.First())    // Tomar el primer ticket de cada mezcla
                            .OrderBy(d => d.Mezclas);  // Ordenar por número de mezcla

                        // Transformar a ViewTickets
                        Tickets = mezclasUnicas.Select(d => new ViewTickets
                        {
                            Id = d.Id,
                            Item = d.Item,
                            OP = d.OP,
                            OpSap = d.OpSap,
                            Descripcion = d.Descripcion,
                            Diametro = d.Diametro,
                            Seca = d.Seca,
                            TotalSeca = d.TotalSeca,
                            Binder = d.Binder,
                            TotalBinder = d.TotalBinder,
                            IsDouble = d.IsDouble,
                            Fecha_Registro = d.Fecha_Registro,
                            Mezclas = d.Mezclas,
                            MezclaTotal = Collection.FirstOrDefault(x => x.OP == d.OP)?.Mezclas ?? 0,
                            BarCodeImage = GenerateBarCode(new ViewTickets
                            {
                                OpSap = d.OpSap,
                                Mezclas = d.Mezclas,
                                IsDouble = d.IsDouble
                            })
                        }).ToList();

                        ShowIndividualTickets = true;
                        HideGrid = true;

                        // Debug: Verificar en consola
                        Console.WriteLine($"Mostrando {Tickets.Count} tickets únicos por mezcla:");
                        foreach (var t in Tickets)
                        {
                            Console.WriteLine($"OP: {t.OP}, Mezcla: {t.Mezclas}");
                        }
                    }
                    else
                    {
                        await MostrarMensajeError("No hay tickets seleccionados para mostrar.");
                    }
                }
                catch (Exception ex)
                {
                    await MostrarMensajeError($"Error al generar vista previa: {ex.Message}");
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
            string mensaje = string.Empty;


            private async Task Update()
            {
                try
                {
                    // Obtener la lista de tickets desde el repositorio
                    var list = await ticketsRepository.GetAllTicketsAsync();




                    // Lista de tubulares que están en BD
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

                    // Validar esta lista que concuerde la seca con la que existe en BD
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
                            mensaje += $"La combinación {item.b.Item} con {item.b.Seca} no existe. \n";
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

                            // Verificar si algún ticket se ha desmarcado como doble
                            var unmarkedTickets = Collection.Where(t => !t.IsDouble && list.Any(x => x.Id == t.Id && x.IsDouble)).ToList();
                            if (unmarkedTickets.Any())
                            {
                                await MostrarMensajeSuccess("Los siguientes tickets se han desmarcado como doble y el número de mezclas se ha actualizado: " + string.Join(", ", unmarkedTickets.Select(t => t.OP)));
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
            //filtro de rango por fechas
            private DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
            private DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

            private async Task SearchByDateRangeAsync()
            {
                if (StartDate > EndDate)
                {
                    await MostrarMensajeError("La fecha de inicio no puede ser mayor que la fecha de fin.");
                    return;
                }

                // Realizar la búsqueda por rango de fechas
                var filteredTickets = await ticketsRepository.GetTicketsByDateRangeAsync(StartDate, EndDate);

                if (filteredTickets == null || !filteredTickets.Any())
                {
                    await MostrarMensajeError("No se encontraron resultados para el rango de fechas seleccionado.");
                    return;
                }

                // Actualizar la colección con los resultados filtrados
                Collection = filteredTickets.ToList();
                HideGrid = false; // Mostrar la tabla
                ShowIndividualTickets = false; // Ocultar botones en la vista de la tabla filtrada
            }

            private async Task Clean()
            {
                date = DateOnly.FromDateTime(DateTime.Now);
                StartDate = DateOnly.FromDateTime(DateTime.Now); // Restablecer fecha de inicio
                EndDate = DateOnly.FromDateTime(DateTime.Now); // Restablecer fecha de fin
                HideGrid = false;
                DisableSearch = false;
                ShowIndividualTickets = false; // Ocultar botones al limpiar
                LoteOrOrdenToSearch = "";
                Tickets = new List<ViewTickets>();
                selectedTickets = new HashSet<ViewTickets>();
                await OnInitializedAsync(); // Recargar la lista completa de tickets
            }

            private DateOnly startDate = DateOnly.FromDateTime(DateTime.Now);
            private DateOnly endDate = DateOnly.FromDateTime(DateTime.Now);

            private async Task Search()
            {
                var list = await ticketsRepository.GetAllTicketByLoteAsync(startDate, endDate);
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


            private string GenerateBarCode(ViewTickets tickets)
            {
                if (tickets == null || tickets.OpSap == null)
                {
                    Console.WriteLine("Ticket u OpSap es nulo");
                    return string.Empty;
                }

                try
                {
                    // 1. Preparación del texto del código de barras
                    string barcodeText = $"{tickets.OpSap}{tickets.Mezclas.ToString().PadLeft(3, '0')}{(tickets.IsDouble ? "1" : "0")}";

                    // 2. Validación del texto de entrada
                    if (string.IsNullOrWhiteSpace(barcodeText) || barcodeText.Length > 30)
                    {
                        Console.WriteLine($"Texto inválido para código de barras: {barcodeText}");
                        return string.Empty;
                    }

                    // 3. Configuración del escritor
                    var encodingOptions = new EncodingOptions
                    {
                        Width = 250,   // Ancho reducido
                        Height = 80,    // Alto ajustado
                        Margin = 5,     // Margen reducido
                        PureBarcode = false   // Mostrar texto debajo
                    };

                    // Configurar hints directamente en el writer
                    var barcodeWriter = new BarcodeWriter<Bitmap>
                    {
                        Format = BarcodeFormat.CODE_128,
                        Options = encodingOptions,
                        Renderer = new BitmapRenderer()
                    };

                    // 4. Generación de la imagen
                    Bitmap barcodeBitmap;
                    try
                    {
                        barcodeBitmap = barcodeWriter.Write(barcodeText);
                    }
                    catch (Exception writeEx)
                    {
                        Console.WriteLine($"Error al generar código: {writeEx.Message}");
                        return string.Empty;
                    }

                    // 5. Conversión a base64
                    using var ms = new MemoryStream();
                    try
                    {
                        barcodeBitmap.Save(ms, ImageFormat.Png);
                        var base64 = Convert.ToBase64String(ms.ToArray());

                        if (string.IsNullOrEmpty(base64) || base64.Length < 100)
                        {
                            Console.WriteLine("Base64 resultante inválido");
                            return string.Empty;
                        }

                        return base64;
                    }
                    catch (Exception convertEx)
                    {
                        Console.WriteLine($"Error en conversión: {convertEx.Message}");
                        return string.Empty;
                    }
                }
                catch (Exception globalEx)
                {
                    Console.WriteLine($"Error inesperado: {globalEx.Message}");
                    return string.Empty;
                }
            }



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

            private IEnumerable<ViewTicketsDetails> GetTicketsDetail(int idTicket)
            {
                List<ViewTicketsDetails> ticketsDetails = new List<ViewTicketsDetails>();
                var ticketPrincipal = Collection.FirstOrDefault(i => i.OP == idTicket);

                if (ticketPrincipal == null)
                    return ticketsDetails;

                // Solo agregamos un registro resumen con el total de mezclas
                ticketsDetails.Add(new ViewTicketsDetails
                {
                    Id = ticketPrincipal.Id,
                    Item = ticketPrincipal.Item,
                    OP = ticketPrincipal.OP,
                    OpSap = ticketPrincipal.OpSap,
                    Descripcion = ticketPrincipal.Descripcion,
                    Diametro = ticketPrincipal.Diametro,
                    Seca = ticketPrincipal.Seca,
                    TotalSeca = ticketPrincipal.TotalSeca,
                    Binder = ticketPrincipal.Binder,
                    TotalBinder = ticketPrincipal.TotalBinder,
                    IsDouble = ticketPrincipal.IsDouble,
                    Fecha_Registro = ticketPrincipal.Fecha_Registro,
                    Mezclas = ticketPrincipal.Mezclas,  // Mostramos el total de mezclas
                    Estatus = ticketPrincipal.Estatus,
                    NoTicket = ticketPrincipal.NoTicket
                });

                return ticketsDetails;
            }
            private List<ViewTickets> Transfor(List<ViewTicketsDetails> details)
            {
                List<ViewTickets> tickets = new List<ViewTickets>();
                // Agrupar por OP para evitar duplicados
                var groupedDetails = details.GroupBy(d => d.OP);

                foreach (var group in groupedDetails)
                {
                    var firstDetail = group.First(); // Tomamos el primer detalle de cada grupo
                    ViewTickets viewTicketsDetails = new ViewTickets();
                    viewTicketsDetails.Id = firstDetail.Id;
                    viewTicketsDetails.Item = firstDetail.Item;
                    viewTicketsDetails.OP = firstDetail.OP;
                    viewTicketsDetails.OpSap = firstDetail.OpSap;
                    viewTicketsDetails.Descripcion = firstDetail.Descripcion;
                    viewTicketsDetails.Diametro = firstDetail.Diametro;
                    viewTicketsDetails.Seca = firstDetail.Seca;
                    viewTicketsDetails.TotalSeca = firstDetail.TotalSeca;
                    viewTicketsDetails.Binder = firstDetail.Binder;
                    viewTicketsDetails.IsDouble = firstDetail.IsDouble;
                    viewTicketsDetails.Fecha_Registro = firstDetail.Fecha_Registro;
                    viewTicketsDetails.TotalBinder = firstDetail.TotalBinder;
                    viewTicketsDetails.Mezclas = firstDetail.Mezclas;
                    viewTicketsDetails.MezclaTotal = Collection.Where(x => x.OP == firstDetail.OP).Select(x => x.Mezclas).FirstOrDefault();
                    tickets.Add(viewTicketsDetails);
                }
                return tickets;
            }
            private IEnumerable<ViewTicketsDetails> GetIngredients(int op)
            {
                try
                {
                    if (CollectionDetails == null || !CollectionDetails.Any())
                    {
                        Console.WriteLine("CollectionDetails está vacío o es nulo");
                        return Enumerable.Empty<ViewTicketsDetails>();
                    }

                    // Usar una lista cacheada si está disponible
                    if (_ingredientsCache.TryGetValue(op, out var cached) &&
                        cached.Any(i => i.OP == op))
                    {
                        Console.WriteLine($"Retornando ingredientes cacheados para OP {op}");
                        return cached;
                    }

                    // Obtener los detalles para este OP
                    var detalles = CollectionDetails
                        .Where(i => i.OP == op)
                        .OrderBy(i => i.Mezclas)
                        .ToList();

                    // Mantener referencia a los objetos seleccionados
                    var selectedIds = selectedTicketsDetails.Select(s => s.Id).ToHashSet();
                    foreach (var detalle in detalles)
                    {
                        detalle.IsSelected = selectedIds.Contains(detalle.Id);
                    }

                    // Actualizar cache
                    _ingredientsCache[op] = detalles;

                    Console.WriteLine($"Retornando {detalles.Count} ingredientes para OP {op}");
                    return detalles;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error en GetIngredients para OP {op}: {ex.Message}");
                    return Enumerable.Empty<ViewTicketsDetails>();
                }
            }
            private string LoteOrOrdenToSearch { get; set; } = string.Empty;

            private async Task SearchByLoteOrOrdenAsync()
            {
                if (string.IsNullOrEmpty(LoteOrOrdenToSearch))
                {
                    await MostrarMensajeError("Por favor, ingresa un número de lote o orden.");
                    ShowIndividualTickets = false; // Ocultar botones si no hay entrada
                    return;
                }

                int.TryParse(LoteOrOrdenToSearch, out var searchValue);

                // Buscar por lote o por orden
                var filteredTickets = await ticketsRepository.GetTicketsByLoteOrOrdenAsync(searchValue);

                if (filteredTickets == null || !filteredTickets.Any())
                {
                    await MostrarMensajeError("No se encontraron resultados para la búsqueda.");
                    ShowIndividualTickets = false; // Ocultar botones si no hay resultados
                    return;
                }

                // Actualizar la colección con los resultados filtrados
                Collection = filteredTickets.ToList();
                HideGrid = false; // Mostrar la tabla
                ShowIndividualTickets = false; // Ocultar botones en la vista de la tabla filtrada
            }


            private async Task BloquearTicketEspecifico(int noTicket, int ordenSap, int lote)
            {
                // Busca y asigna directamente la referencia del objeto en CollectionDetails
                Ticketlock = CollectionDetails.FirstOrDefault(t =>
                    t.OP == lote &&
                    t.OpSap == ordenSap &&
                    t.NoTicket == noTicket);

                if (Ticketlock != null)
                {

                    ShowlockConfirmation = true;
                    await InvokeAsync(StateHasChanged);
                }
            }

            private async Task DesbloquearTicketEspecifico(int noTicket, int ordenSap, int lote)
            {
                // Buscar el ticket a desbloquear en CollectionDetails
                var ticketToUnlock = CollectionDetails.FirstOrDefault(t =>
                    t.OP == lote &&
                    t.OpSap == ordenSap &&
                    t.NoTicket == noTicket);

                if (ticketToUnlock != null)
                {
                    TicketToUnlock = ticketToUnlock;
                    ShowUnlockConfirmation = true;
                    await InvokeAsync(StateHasChanged); // Forzar actualización de la UI
                }
            }

       

            private void CloseUnlockModal()
            {
                ShowUnlockConfirmation = false;
                TicketToUnlock = null;
                StateHasChanged();
            }
            private void CloselockModal()
            {
                ShowlockConfirmation = false;
                Ticketlock = null;
                StateHasChanged();
            }
            private async Task Confirmlock()
            {
                if (Ticketlock != null)
                {
                    try
                    {
                        var resultado = await ticketsRepository.bloquearTicketIndividualAsync(
                            Ticketlock.NoTicket,
                            Ticketlock.OpSap,
                            Ticketlock.OP);

                        if (resultado)
                        {
                            // Encontrar el índice del ticket en la colección
                            var index = CollectionDetails.FindIndex(t =>
                                t.NoTicket == Ticketlock.NoTicket &&
                                t.OpSap == Ticketlock.OpSap &&
                                t.OP == Ticketlock.OP);

                            if (index >= 0)
                            {
                                // Crear una nueva lista para forzar la actualización
                                var newCollection = new List<ViewTicketsDetails>(CollectionDetails);

                                // Clonar el ticket y actualizar su estado
                                var updatedTicket = new ViewTicketsDetails
                                {
                                    Id = newCollection[index].Id,
                                    Item = newCollection[index].Item,
                                    OP = newCollection[index].OP,
                                    OpSap = newCollection[index].OpSap,
                                    Descripcion = newCollection[index].Descripcion,
                                    Diametro = newCollection[index].Diametro,
                                    Mezclas = newCollection[index].Mezclas,
                                    Seca = newCollection[index].Seca,
                                    TotalSeca = newCollection[index].TotalSeca,
                                    Binder = newCollection[index].Binder,
                                    TotalBinder = newCollection[index].TotalBinder,
                                    IsDouble = newCollection[index].IsDouble,
                                    Fecha_Registro = newCollection[index].Fecha_Registro,
                                    IsSelected = newCollection[index].IsSelected,
                                    Estatus = 1, // Estado actualizado a Bloqueado
                                    NoTicket = newCollection[index].NoTicket
                                };

                                // Reemplazar el elemento en la lista
                                newCollection[index] = updatedTicket;

                                // Actualizar la colección principal
                                CollectionDetails = newCollection;

                                // Actualizar también en el cache si existe
                                if (_ingredientsCache.TryGetValue(Ticketlock.OP, out var cachedTickets))
                                {
                                    var cachedIndex = cachedTickets.FindIndex(t => t.NoTicket == Ticketlock.NoTicket);
                                    if (cachedIndex >= 0)
                                    {
                                        var newCached = new List<ViewTicketsDetails>(cachedTickets);
                                        newCached[cachedIndex] = updatedTicket;
                                        _ingredientsCache[Ticketlock.OP] = newCached;
                                    }
                                }

                                // Forzar actualización de la UI
                                await InvokeAsync(StateHasChanged);

                                await MostrarMensajeSuccess("Ticket bloqueado correctamente");
                            }
                        }
                        else
                        {
                            await MostrarMensajeError("No se pudo bloquear el ticket");
                        }
                    }
                    catch (Exception ex)
                    {
                        await MostrarMensajeError($"Error al bloquear: {ex.Message}");
                    }
                    finally
                    {
                        ShowlockConfirmation = false;
                        Ticketlock = null;
                        await InvokeAsync(StateHasChanged);
                    }
                }
            }
            private async Task ConfirmUnlock()
            {
                if (TicketToUnlock != null)
                {
                    try
                    {
                        var resultado = await ticketsRepository.DesbloquearTicketIndividualAsync(
                            TicketToUnlock.NoTicket,
                            TicketToUnlock.OpSap,
                            TicketToUnlock.OP);

                        if (resultado)
                        {
                            // Actualizar el objeto existente en CollectionDetails
                            var ticketExistente = CollectionDetails.FirstOrDefault(t =>
                                t.NoTicket == TicketToUnlock.NoTicket &&
                                t.OpSap == TicketToUnlock.OpSap &&
                                t.OP == TicketToUnlock.OP);

                            if (ticketExistente != null)
                            {
                                ticketExistente.Estatus = 0; // Estado actualizado a Disponible

                                // Actualizar también en el cache si existe
                                if (_ingredientsCache.TryGetValue(TicketToUnlock.OP, out var cachedTickets))
                                {
                                    var cachedTicket = cachedTickets.FirstOrDefault(t =>
                                        t.NoTicket == TicketToUnlock.NoTicket);
                                    if (cachedTicket != null)
                                    {
                                        cachedTicket.Estatus = 0;
                                    }
                                }

                                // Forzar actualización de la UI
                                CollectionDetails = new List<ViewTicketsDetails>(CollectionDetails);
                                StateHasChanged();

                                await MostrarMensajeSuccess($"Ticket {TicketToUnlock.NoTicket} - Orden {TicketToUnlock.OpSap} desbloqueado correctamente");
                            }
                        }
                        else
                        {
                            await MostrarMensajeError("No se pudo desbloquear el ticket");
                        }
                    }
                    catch (Exception ex)
                    {
                        await MostrarMensajeError($"Error al desbloquear: {ex.Message}");
                    }
                    finally
                    {
                        ShowUnlockConfirmation = false;
                        TicketToUnlock = null;
                        await InvokeAsync(StateHasChanged);
                    }
                }
            }

            private IEnumerable<ViewTicketsDetails> GetMezclasUnicasPorOP(int op)
            {
                try
                {
                    if (CollectionDetails == null)
                    {
                        Console.WriteLine("CollectionDetails es null");
                        return Enumerable.Empty<ViewTicketsDetails>();
                    }

                    // Obtener todos los registros para este OP y agrupar por número de mezcla
                    var mezclasUnicas = CollectionDetails
                        .Where(i => i.OP == op)
                        .GroupBy(m => m.Mezclas)  // Agrupar solo por número de mezcla
                        .Select(g =>
                        {
                            // Priorizar registros con estatus 0, si no hay ninguno, tomar el primero
                            var conEstatus0 = g.FirstOrDefault(x => x.Estatus == 0);
                            return conEstatus0 ?? g.First();
                        })
                        .OrderBy(m => m.Mezclas); // Ordenar por número de mezcla

                    Console.WriteLine($"Mezclas únicas encontradas para OP {op}: {mezclasUnicas.Count()}");

                    return mezclasUnicas;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error en GetMezclasUnicasPorOP: {ex.Message}");
                    return Enumerable.Empty<ViewTicketsDetails>();
                }
            }
          





        #region Métodos de Bloqueo/Desbloqueo

        private async Task ShowActionModal(ViewTicketsDetails ticket, bool isBlockAction)
        {
            try
            {
                CurrentActionTicket = ticket;
                IsBlockAction = isBlockAction;
                ShowTicketActionModal = true;

                await Task.Delay(50); // Pequeño delay para asegurar renderizado

                if (actionModalRef != null)
                {
                    await actionModalRef.ShowAsync();
                }

                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al mostrar modal: {ex.Message}");
            }
        }

        private async Task ConfirmTicketAction()
        {
            if (CurrentActionTicket == null) return;

            try
            {
                bool result;
                string operation = IsBlockAction ? "bloqueo" : "desbloqueo";

                // Ejecutar la acción en el repositorio
                if (IsBlockAction)
                {
                    result = await ticketsRepository.bloquearTicketIndividualAsync(
                        CurrentActionTicket.NoTicket,
                        CurrentActionTicket.OpSap,
                        CurrentActionTicket.OP);
                }
                else
                {
                    result = await ticketsRepository.DesbloquearTicketIndividualAsync(
                        CurrentActionTicket.NoTicket,
                        CurrentActionTicket.OpSap,
                        CurrentActionTicket.OP);
                }

                if (result)
                {
                    // Método mejorado para actualizar el estado
                    await UpdateTicketStatusAndRefreshUI(CurrentActionTicket, IsBlockAction ? 1 : 0);

                    await MostrarMensajeSuccess($"Ticket {operation} correctamente");
                }
                else
                {
                    await MostrarMensajeError($"No se pudo realizar el {operation} del ticket");
                }
            }
            catch (Exception ex)
            {
                await MostrarMensajeError($"Error al procesar la solicitud: {ex.Message}");
            }
            finally
            {
                ShowTicketActionModal = false;
                CurrentActionTicket = null;
            }
        }
        private async Task UpdateTicketStatusAndRefreshUI(ViewTicketsDetails ticket, int newStatus)
        {
            // 1. Actualizar la colección principal
            var updatedDetails = CollectionDetails.Select(t =>
                t.OP == ticket.OP && t.OpSap == ticket.OpSap && t.NoTicket == ticket.NoTicket
                    ? new ViewTicketsDetails
                    {
                        Id = t.Id,
                        OP = t.OP,
                        OpSap = t.OpSap,
                        Item = t.Item,
                        Descripcion = t.Descripcion,
                        Diametro = t.Diametro,
                        Mezclas = t.Mezclas,
                        Seca = t.Seca,
                        TotalSeca = t.TotalSeca,
                        Binder = t.Binder,
                        TotalBinder = t.TotalBinder,
                        IsDouble = t.IsDouble,
                        Fecha_Registro = t.Fecha_Registro,
                        Estatus = newStatus, // Actualizamos solo el estado
                        NoTicket = t.NoTicket,
                        IsSelected = t.IsSelected
                    }
                    : t
            ).ToList();

            CollectionDetails = updatedDetails;

            // 2. Actualizar la caché si existe
            if (_ingredientsCache.TryGetValue(ticket.OP, out var cachedTickets))
            {
                _ingredientsCache[ticket.OP] = cachedTickets.Select(t =>
                    t.NoTicket == ticket.NoTicket
                        ? new ViewTicketsDetails
                        {
                            Id = t.Id,
                            OP = t.OP,
                            OpSap = t.OpSap,
                            Item = t.Item,
                            Descripcion = t.Descripcion,
                            Diametro = t.Diametro,
                            Mezclas = t.Mezclas,
                            Seca = t.Seca,
                            TotalSeca = t.TotalSeca,
                            Binder = t.Binder,
                            TotalBinder = t.TotalBinder,
                            IsDouble = t.IsDouble,
                            Fecha_Registro = t.Fecha_Registro,
                            Estatus = newStatus, // Actualizamos solo el estado
                            NoTicket = t.NoTicket,
                            IsSelected = t.IsSelected
                        }
                        : t
                ).ToList();
            }

            // 3. Forzar actualización del grid
            if (detailsGridRef != null)
            {
                await detailsGridRef.RefreshDataAsync();
            }

            // 4. Forzar renderizado completo
            await InvokeAsync(StateHasChanged);
        }

        private async Task UpdateTicketStatusInCollection(ViewTicketsDetails ticket, int newStatus)
        {
            try
            {
                // Crear una nueva lista para forzar la actualización
                var updatedDetails = new List<ViewTicketsDetails>(CollectionDetails);

                // Encontrar y actualizar el ticket
                var index = updatedDetails.FindIndex(t =>
                    t.OP == ticket.OP &&
                    t.OpSap == ticket.OpSap &&
                    t.NoTicket == ticket.NoTicket);

                if (index >= 0)
                {
                    // Crear una copia actualizada del ticket
                    var updatedTicket = new ViewTicketsDetails
                    {
                        Id = updatedDetails[index].Id,
                        OP = updatedDetails[index].OP,
                        OpSap = updatedDetails[index].OpSap,
                        Item = updatedDetails[index].Item,
                        Descripcion = updatedDetails[index].Descripcion,
                        Diametro = updatedDetails[index].Diametro,
                        Mezclas = updatedDetails[index].Mezclas,
                        Seca = updatedDetails[index].Seca,
                        TotalSeca = updatedDetails[index].TotalSeca,
                        Binder = updatedDetails[index].Binder,
                        TotalBinder = updatedDetails[index].TotalBinder,
                        IsDouble = updatedDetails[index].IsDouble,
                        Fecha_Registro = updatedDetails[index].Fecha_Registro,
                        Estatus = newStatus, // Actualizar el estado
                        NoTicket = updatedDetails[index].NoTicket,
                        IsSelected = updatedDetails[index].IsSelected
                    };

                    // Reemplazar en la lista
                    updatedDetails[index] = updatedTicket;

                    // Actualizar la colección principal
                    CollectionDetails = updatedDetails;

                    // Actualizar la caché si existe
                    if (_ingredientsCache.TryGetValue(ticket.OP, out var cachedTickets))
                    {
                        var cachedIndex = cachedTickets.FindIndex(t => t.NoTicket == ticket.NoTicket);
                        if (cachedIndex >= 0)
                        {
                            var newCached = new List<ViewTicketsDetails>(cachedTickets);
                            newCached[cachedIndex] = updatedTicket;
                            _ingredientsCache[ticket.OP] = newCached;
                        }
                    }

                    // Forzar renderizado
                    await InvokeAsync(StateHasChanged);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al actualizar estado: {ex.Message}");
            }
        }

        private void CloseActionModal()
        {
            ShowTicketActionModal = false;
            CurrentActionTicket = null;
            StateHasChanged();
        }

        #endregion

        #region Métodos Auxiliares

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

            var timer = new System.Timers.Timer(300000);
            timer.Elapsed += async (sender, e) =>
            {
                SuccessMessage = string.Empty;
                await InvokeAsync(StateHasChanged);
                timer.Dispose();
            };
            timer.Start();
        }

        public void Dispose()
        {
            _refreshTimer?.Stop();
            _refreshTimer?.Dispose();
            GC.SuppressFinalize(this);
        }

        #endregion




        //public void Dispose()
        //    {
        //        _refreshTimer?.Stop();
        //        _refreshTimer?.Dispose();
        //    }
            private bool ShowIndividualTickets { get; set; } = false;

        }



    }
