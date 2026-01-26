using Microsoft.AspNetCore.Components;
using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using DimiVoestalpine.Repositories;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using System;

public partial class Home : ComponentBase, IDisposable
{
    [Inject] private HomeRepository HomeRepository { get; set; }

    private int TotalRegistros;
    private int TotalActivos;
    private int ProgresoActivos;
    private IEnumerable<IGrouping<int?, ViewRegistros>> GroupedOrders;
    private string ConnectionStatus = "Verificando...";
    private string ConnectionAlertClass = "alert-warning";
    private List<ViewRegistros> CompletedTickets = new List<ViewRegistros>();
    private List<ViewRegistros> TicketsHoy = new List<ViewRegistros>();
    private bool showTable = true;
    private bool showAllTickets = false;

    private Timer dataRefreshTimer;
    private bool _isLoadingData;

    //protected override async Task OnInitializedAsync()
    //{
    //    await CheckDatabaseConnectionAsync();
    //    await LoadDataAsync();

    //    //Configurar el temporizador para actualizar los datos cada 2 segundos
    //    //dataRefreshTimer = new Timer(2000); // 2000 milisegundos = 2 segundos
    //    //dataRefreshTimer.Elapsed += async (sender, e) => await InvokeAsync(LoadDataAsync);
    //    //dataRefreshTimer.AutoReset = true;
    //    //dataRefreshTimer.Start();
    //}

    //private async Task LoadDataAsync()
    //{
    //    if (_isLoadingData) return;   // evita solapamientos

    //    _isLoadingData = true;
    //    try
    //    {

    //        var data = await HomeRepository.GetBitacorasAsync();

    //        if (data == null || !data.Any())
    //        {
    //            Console.WriteLine("No se encontraron datos.");
    //            TotalRegistros = 0;
    //            TotalActivos = 0;
    //            ProgresoActivos = 0;
    //            GroupedOrders = Enumerable.Empty<IGrouping<int?, ViewRegistros>>();
    //            CompletedTickets.Clear();
    //            TicketsHoy.Clear();
    //        }
    //        else
    //        {
    //            Console.WriteLine($"Datos cargados: {data.Count()} registros.");
    //            TotalRegistros = data.Count();
    //            TotalActivos = data.Count(d => d.Estatus == 1);
    //            ProgresoActivos = TotalRegistros > 0 ? (int)Math.Ceiling((TotalActivos * 100.0) / TotalRegistros) : 0;

    //            // Agrupar los datos por Orden
    //            GroupedOrders = data.GroupBy(d => d.Orden);
    //            Console.WriteLine($"Órdenes agrupadas: {GroupedOrders.Count()} grupos.");

    //            // Filtrar tickets terminados hoy
    //            var hoy = DateTime.Today;
    //            TicketsHoy = data.Where(d => d.Estatus == 1 && d.FechaHora?.Date == hoy).ToList();
    //            Console.WriteLine($"Tickets terminados hoy: {TicketsHoy.Count} tickets.");

    //            // Actualizar la lista de todos los tickets terminados
    //            var newCompletedTickets = data.Where(d => d.Estatus == 1).ToList();
    //            if (!newCompletedTickets.SequenceEqual(CompletedTickets))
    //            {
    //                CompletedTickets = newCompletedTickets;
    //            }
    //        }

    //        // Indicar a Blazor que actualice la interfaz de usuario
    //        await InvokeAsync(StateHasChanged);
    //    }
    //    finally
    //    {
    //        _isLoadingData = false;
    //    }
    //}

    //private async Task CheckDatabaseConnectionAsync()
    //{
    //    var isConnected = await HomeRepository.CheckDatabaseConnectionAsync();
    //    if (isConnected)
    //    {
    //        ConnectionStatus = "Conectado";
    //        ConnectionAlertClass = "alert-success";
    //    }
    //    else
    //    {
    //        ConnectionStatus = "Desconectado";
    //        ConnectionAlertClass = "alert-danger";
    //    }
    //    await InvokeAsync(StateHasChanged);
    //}

    public void Dispose()
    {
        // Detener y liberar el temporizador cuando el componente se desmonte
        dataRefreshTimer?.Stop();
        dataRefreshTimer?.Dispose();
    }
}