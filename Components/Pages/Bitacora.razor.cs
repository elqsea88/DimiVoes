using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers; // Añadir para usar el temporizador


namespace DimiVoestalpine.Components.Pages
{
    public partial class Bitacora
    {
        internal List<ViewRegistros> Collection { get; set; } = new();
       // private Dictionary<int?, bool> ExpandedGroups = new();
        private ILookup<int?, ViewRegistros> GroupedCollection { get; set; }
        private string searchQuery = "";
        private DateTime? filterDate = DateTime.Today;
        private IEnumerable<IGrouping<int?, ViewRegistros>> FilteredCollection { get; set; } = new List<IGrouping<int?, ViewRegistros>>();
        private IEnumerable<IGrouping<int?, ViewRegistros>> PagedCollection { get; set; } = new List<IGrouping<int?, ViewRegistros>>();
        private int currentPage = 1;
        private int pageSize = 25; // órdenes por página
        private int totalPages = 1;

        // Timer para actualizar los datos cada cierto tiempo (en este caso cada 10 segundos)
        private bool _isRefreshing;

        // Contador de actualizaciones
        private int updateCount = 0;
        private Timer turnoTimer; // Temporizador para generar el archivo TXT al final del turno

        protected override async Task OnInitializedAsync()
        {
            Collection = (await GetbitacoraAsync()).ToList();
            GroupedCollection = Collection.ToLookup(x => x.Orden);
            ApplyFilters(); // Inicializa la tabla con todos los datos

            // Configurar el temporizador
            //dataRefreshTimer = new Timer(2000); // 10000 milisegundos = 10 segundos
            //dataRefreshTimer.Elapsed += OnDataRefresh;
            //dataRefreshTimer.AutoReset = true; // Que se ejecute cada vez

            //dataRefreshTimer.Start();
            // Configurar el temporizador para generar el archivo TXT al final de cada turno
            StartTurnoTimer();
        }
        private void StartTurnoTimer()
        {
            var timeUntilEndOfTurn = GetTimeUntilEndOfTurn();
            turnoTimer = new Timer(timeUntilEndOfTurn.TotalMilliseconds);
            turnoTimer.Elapsed += OnTurnoEnd;
            turnoTimer.AutoReset = false; // Solo se ejecuta una vez
            turnoTimer.Start();
        }

        private TimeSpan GetTimeUntilEndOfTurn()
        {
            var now = DateTime.Now.TimeOfDay;

            // Horarios de finalización de los turnos
            var turno1End = new TimeSpan(14, 30, 0); // 12:30:00
            var turno2End = new TimeSpan(22, 15, 0);  // 22:00:00
            var turno3End = new TimeSpan(6, 00, 00); // 06:00:00

            // Calcular el tiempo restante para el final del turno actual
            if (now < turno1End)
            {
                return turno1End - now;
            }
            else if (now < turno2End)
            {
                return turno2End - now;
            }
            else if (now < turno3End)
            {
                return turno3End - now;
            }
            else
            {
                // Si es después del Turno 3, calcular para el final del Turno 1 del día siguiente
                return turno1End + TimeSpan.FromHours(24) - now;
            }
        }
        private int CountDuplicateComponentsByTicket(IGrouping<string, ViewRegistros> ticketGroup)
        {
            // Cuenta los componentes duplicados dentro del mismo NoTicket
            var duplicateCount = ticketGroup
                .GroupBy(g => g.Componente) // Agrupa por componente dentro del mismo NoTicket
                .Where(g => g.Count() > 1)  // Filtra solo los duplicados
                .Select(g => g.Count() - 1) // Obtiene la cantidad de duplicados
                .Sum(); // Suma los duplicados

            return duplicateCount;
        }


        //duplicados
        //      private async Task GenerarArchivoTxtManual()
        //{
        //    var data = await bitacoraRepository.GetbitacoraAsync();

        //    if (data == null || !data.Any())
        //    {
        //        return;
        //    }

        //    // Usar la fecha seleccionada o la fecha actual si no se proporciona ninguna
        //    var fechaFiltro = filterDate ?? DateTime.Today;

        //    // Filtrar los registros por la fecha seleccionada y por estado 1
        //    var registrosFiltrados = data.Where(registro =>
        //    {
        //        var fechaRegistro = registro.FechaHora?.Date;
        //        return fechaRegistro == fechaFiltro.Date && registro.Estatus == 1; // Solo registros con Estatus == 1
        //    }).ToList();

        //    // Si se seleccionó un turno, aplicar el filtro de turno
        //    if (!string.IsNullOrEmpty(selectedTurno))
        //    {
        //        registrosFiltrados = registrosFiltrados.Where(registro =>
        //        {
        //            var horaRegistro = registro.FechaHora?.TimeOfDay;
        //            if (!horaRegistro.HasValue) return false;

        //            switch (selectedTurno)
        //            {
        //                case "1":
        //                    return horaRegistro >= new TimeSpan(6, 0, 0) && horaRegistro <= new TimeSpan(14, 30, 0);
        //                case "2":
        //                    return horaRegistro >= new TimeSpan(14, 30, 0) && horaRegistro <= new TimeSpan(22, 15, 0);
        //                case "3":
        //                    // Para el Turno 3, considerar las horas desde las 22:15 hasta las 06:00 del día siguiente
        //                    return horaRegistro >= new TimeSpan(22, 15, 0) || horaRegistro <= new TimeSpan(6, 0, 0);
        //                default:
        //                    return true;
        //            }
        //        }).ToList();
        //    }

        //    // Crear el contenido del archivo TXT
        //    var contenidoTxt = new System.Text.StringBuilder();
        //    contenidoTxt.AppendLine($"Fecha seleccionada: {fechaFiltro.ToString("dd/MM/yyyy")}");
        //    contenidoTxt.AppendLine($"Turno: {GetTurnoDescription(selectedTurno)}");
        //    contenidoTxt.AppendLine($"Fecha de generación: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")}");
        //    contenidoTxt.AppendLine();

        //    // Filtrar componentes válidos (que empiecen con letra)
        //    bool EsComponenteValido(string componente)
        //    {
        //        return !string.IsNullOrEmpty(componente) && char.IsLetter(componente[0]);
        //    }

        //    // Eliminar duplicados (igual que en la tabla)
        //    var registrosUnicos = registrosFiltrados
        //        .Where(r => EsComponenteValido(r.Componente))
        //        .GroupBy(r => new { r.Orden, r.Componente }) // Agrupar por Orden y Componente
        //        .Select(g => g.OrderBy(r => r.NoTicket).First()) // Tomar el primero de cada grupo
        //        .OrderBy(r => r.Orden)
        //        .ThenBy(r => int.TryParse(r.NoTicket, out int num) ? num : 0)
        //        .ThenBy(r => r.Componente);

        //    foreach (var registro in registrosUnicos)
        //    {
        //        var fecha = registro.FechaHora?.ToString("dd/MM/yyyy") ?? "";
        //        var hora = registro.FechaHora?.ToString("HH:mm:ss") ?? "";

        //        contenidoTxt.AppendLine(
        //            fecha + ", " + // Fecha (dd/MM/yyyy)
        //            hora + ", " + // Hora (HH:mm:ss)
        //            (registro.Orden?.ToString() ?? "") + ", " + // Orden (int?)
        //            (registro.Material ?? "") + ", " + ", " + // Tipo Material (string?)
        //            (registro.Componente ?? "") + ", " + // Componente (string?)
        //            (registro.PesoReal?.ToString("F2") + " Kgs") // Peso Neto (decimal?)
        //        );
        //    }

        //    // Crear el nombre del archivo con la fecha y el turno
        //    var fileName = $"Bitacora_{fechaFiltro.ToString("yyyyMMdd")}_{GetTurnoDescription(selectedTurno).Replace(" ", "_")}.txt";

        //    // Descargar el archivo
        //    var fileContent = System.Text.Encoding.UTF8.GetBytes(contenidoTxt.ToString());
        //    await JSRuntime.InvokeVoidAsync("BlazorDownloadFile", fileName, "text/plain", fileContent);
        //}


        //no duplicados



        private async Task GenerarArchivoTxtManual()
        {
            var data = await bitacoraRepository.GetbitacoraAsync();

            if (data == null || !data.Any())
            {
                return;
            }

            // Determinar fecha para filtrar y mostrar
            var fechaFiltro = filterDate.HasValue ? filterDate.Value.Date : DateTime.Today;
            var fechaMostrar = filterDate.HasValue ? filterDate.Value : DateTime.Today;

            // Filtrar:
            // 1. Siempre por estado 1
            // 2. Por fecha (la seleccionada o hoy si no hay filtro)
            var registrosFiltrados = data.Where(registro =>
                registro.Estatus == 1 &&
                registro.FechaHora?.Date == fechaFiltro
            ).ToList();

            // Crear contenido (formato original)
            var contenidoTxt = new System.Text.StringBuilder();
            contenidoTxt.AppendLine($"Fecha seleccionada: {fechaMostrar.ToString("dd/MM/yyyy")}");
            contenidoTxt.AppendLine($"Turno: {GetTurnoDescription(selectedTurno)}");
            contenidoTxt.AppendLine($"Fecha de generación: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")}");
            contenidoTxt.AppendLine();

            // Ordenar registros
            var registrosOrdenados = registrosFiltrados
                .OrderBy(r => r.Orden)
                .ThenBy(r => int.Parse(r.NoTicket))
                .ToList();

            foreach (var registro in registrosOrdenados)
            {
                contenidoTxt.AppendLine(
                    (registro.FechaHora?.ToString("dd/MM/yyyy") ?? "") + ", " +
                    (registro.FechaHora?.ToString("HH:mm:ss") ?? "") + ", " +
                    (registro.Orden?.ToString() ?? "") + ", " +
                    (registro.Material ?? "") + ", " +
                    (registro.Componente ?? "") + ", " +
                    (registro.PesoReal?.ToString("F2") + " Kgs")
                );
            }

            var fileName = $"Bitacora_{DateTime.Now.ToString("yyyyMMdd_HHmmss")}.txt";
            var fileContent = System.Text.Encoding.UTF8.GetBytes(contenidoTxt.ToString());
            await JSRuntime.InvokeVoidAsync("BlazorDownloadFile", fileName, "text/plain", fileContent);
        }


        // con filtro de orden a generar




        //private async Task GenerarArchivoTxtManual()
        //{
        //    try
        //    {
        //        // Obtener todos los registros
        //        var todosRegistros = await bitacoraRepository.GetbitacoraAsync();

        //        if (todosRegistros == null || !todosRegistros.Any())
        //        {
        //            await JSRuntime.InvokeVoidAsync("alert", "No hay registros disponibles");
        //            return;
        //        }

        //        // Aplicar filtros básicos (estatus activo)
        //        var registrosFiltrados = todosRegistros.Where(r => r.Estatus == 1).ToList();

        //        // 1. FILTRADO POR FECHA (si hay fecha seleccionada)
        //        if (filterDate.HasValue)
        //        {
        //            registrosFiltrados = registrosFiltrados
        //                .Where(r => r.FechaHora?.Date == filterDate.Value.Date)
        //                .ToList();
        //        }

        //        // 2. FILTRADO POR TURNO (si hay turno seleccionado)
        //        if (!string.IsNullOrEmpty(selectedTurno))
        //        {
        //            registrosFiltrados = registrosFiltrados.Where(registro =>
        //            {
        //                if (!registro.FechaHora.HasValue) return false;

        //                var horaRegistro = registro.FechaHora.Value.TimeOfDay;

        //                switch (selectedTurno)
        //                {
        //                    case "1": // Turno 1: 06:00 - 14:30
        //                        return horaRegistro >= new TimeSpan(6, 0, 0) &&
        //                               horaRegistro <= new TimeSpan(14, 30, 0);

        //                    case "2": // Turno 2: 14:30 - 22:15
        //                        return horaRegistro >= new TimeSpan(14, 30, 0) &&
        //                               horaRegistro <= new TimeSpan(22, 15, 0);

        //                    case "3": // Turno 3: 22:15 - 06:00 (del día siguiente)
        //                        return horaRegistro >= new TimeSpan(22, 15, 0) ||
        //                               horaRegistro <= new TimeSpan(6, 0, 0);

        //                    default:
        //                        return true;
        //                }
        //            }).ToList();
        //        }

        //        // 3. FILTRADO POR ORDEN (si hay búsqueda)
        //        bool tieneBusquedaOrden = !string.IsNullOrWhiteSpace(searchQuery);
        //        if (tieneBusquedaOrden)
        //        {
        //            registrosFiltrados = registrosFiltrados
        //                .Where(r => r.Orden.ToString().Contains(searchQuery.Trim()))
        //                .ToList();

        //            if (!registrosFiltrados.Any())
        //            {
        //                await JSRuntime.InvokeVoidAsync("alert", $"No se encontró la orden {searchQuery} con los filtros aplicados");
        //                return;
        //            }
        //        }

        //        // Verificar si hay registros después de los filtros
        //        if (!registrosFiltrados.Any())
        //        {
        //            await JSRuntime.InvokeVoidAsync("alert", "No hay registros que coincidan con los filtros");
        //            return;
        //        }

        //        // Crear contenido del archivo (manteniendo formato original)
        //        var contenidoTxt = new StringBuilder();

        //        // Encabezado con filtros aplicados (igual que en tu versión original)
        //        contenidoTxt.AppendLine($"Fecha seleccionada: {(filterDate.HasValue ? filterDate.Value.ToString("dd/MM/yyyy") : DateTime.Today.ToString("dd/MM/yyyy"))}");
        //        contenidoTxt.AppendLine($"Turno: {GetTurnoDescription(selectedTurno)}");
        //        contenidoTxt.AppendLine($"Fecha de generación: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")}");
        //        contenidoTxt.AppendLine();

        //        // Filtrar componentes válidos (que empiecen con letra) - como en tu original
        //        bool EsComponenteValido(string componente)
        //        {
        //            return !string.IsNullOrEmpty(componente) && char.IsLetter(componente[0]);
        //        }

        //        // Procesar registros (manteniendo formato original)
        //        var registrosUnicos = registrosFiltrados
        //            .Where(r => EsComponenteValido(r.Componente))
        //            .GroupBy(r => new { r.Orden, r.Componente })
        //            .Select(g => g.OrderBy(r => r.NoTicket).First())
        //            .OrderBy(r => r.Orden)
        //            .ThenBy(r => int.TryParse(r.NoTicket, out int num) ? num : 0)
        //            .ThenBy(r => r.Componente);

        //        foreach (var registro in registrosUnicos)
        //        {
        //            var fecha = registro.FechaHora?.ToString("dd/MM/yyyy") ?? "";
        //            var hora = registro.FechaHora?.ToString("HH:mm:ss") ?? "";

        //            // Manteniendo exactamente el mismo formato que en tu versión original
        //            contenidoTxt.AppendLine(
        //                fecha + ", " +
        //                hora + ", " +
        //                (registro.Orden?.ToString() ?? "") + ", " +
        //                (registro.Material ?? "") + ", " + ", " +
        //                (registro.Componente ?? "") + ", " +
        //                (registro.PesoReal?.ToString("F2") + " Kgs")
        //            );
        //        }

        //        // Generar nombre del archivo (similar a tu versión original)
        //        var fileName = string.IsNullOrEmpty(searchQuery)
        //            ? $"Bitacora_{(filterDate.HasValue ? filterDate.Value.ToString("yyyyMMdd") : DateTime.Today.ToString("yyyyMMdd"))}_{GetTurnoDescription(selectedTurno).Replace(" ", "_")}.txt"
        //            : $"Bitacora_Orden_{searchQuery}_{(filterDate.HasValue ? filterDate.Value.ToString("yyyyMMdd") : DateTime.Today.ToString("yyyyMMdd"))}.txt";

        //        // Descargar archivo
        //        var fileContent = System.Text.Encoding.UTF8.GetBytes(contenidoTxt.ToString());
        //        await JSRuntime.InvokeVoidAsync("BlazorDownloadFile", fileName, "text/plain", fileContent);
        //    }
        //    catch (Exception ex)
        //    {
        //        await JSRuntime.InvokeVoidAsync("alert", $"Error al generar archivo: {ex.Message}");
        //    }
        //}
        private async void OnTurnoEnd(object sender, ElapsedEventArgs e)
        {
            // Obtener el turno que acaba de terminar
            var turnoAnterior = GetPreviousTurno();

            // Generar el archivo TXT para el turno que acaba de terminar
            await GenerarArchivoTxtAutomatico(turnoAnterior);

            // Reprogramar el temporizador para el final del próximo turno
            StartTurnoTimer();
        }


        // Método que será llamado por el temporizador para actualizar los datos
        private async void OnDataRefresh(object? sender, ElapsedEventArgs e)
        {
            if (_isRefreshing) return;      // evita solapamientos
            _isRefreshing = true;

            try
            {
                await InvokeAsync(async () =>
                {
                    var updatedData = await GetbitacoraAsync();
                    if (updatedData != null)
                    {
                        Collection = updatedData.ToList();
                        GroupedCollection = Collection.ToLookup(x => x.Orden);
                        ApplyFilters();
                        updateCount++;
                        StateHasChanged();
                    }
                });
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private async Task<IEnumerable<ViewRegistros>> GetbitacoraAsync()
        {
            // Obtener todos los registros sin filtrar por estado
            var data = await bitacoraRepository.GetbitacoraAsync();
            return data ?? new List<ViewRegistros>();
        }

        //todos los datos
        private void ApplyFilters()
        {
            // Mantener todas las órdenes, sin filtrar por estado
            var filteredData = Collection.ToList();

            // Aplicar filtro de búsqueda
            if (!string.IsNullOrEmpty(searchQuery))
            {
                filteredData = filteredData
                    .Where(r => (r.Orden?.ToString() ?? "").Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ||
                               (r.Material?.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ?? false) ||
                               (r.Componente?.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
            }

            // Aplicar filtro de fecha mejorado
            if (filterDate.HasValue)
            {
                var filterDateValue = filterDate.Value.Date;
                filteredData = filteredData
                    .Where(r =>
                    {
                        if (!r.FechaHora.HasValue) return false;

                        var registroDate = r.FechaHora.Value.Date;
                        var registroTime = r.FechaHora.Value.TimeOfDay;

                        // Si es turno 3 (22:15-06:00), considerar que puede ser del día anterior
                        if (registroTime >= new TimeSpan(22, 15, 0) || registroTime <= new TimeSpan(6, 0, 0))
                        {
                            return registroDate == filterDateValue ||
                                   registroDate == filterDateValue.AddDays(-1);
                        }

                        return registroDate == filterDateValue;
                    })
                    .ToList();
            }

            // Aplicar filtro de turno si está seleccionado
            if (!string.IsNullOrEmpty(selectedTurno))
            {
                filteredData = filteredData.Where(registro =>
                {
                    if (!registro.FechaHora.HasValue) return false;

                    var horaRegistro = registro.FechaHora.Value.TimeOfDay;

                    switch (selectedTurno)
                    {
                        case "1":
                            return horaRegistro >= new TimeSpan(6, 0, 0) &&
                                   horaRegistro <= new TimeSpan(14, 30, 0);
                        case "2":
                            return horaRegistro >= new TimeSpan(14, 30, 0) &&
                                   horaRegistro <= new TimeSpan(22, 15, 0);
                        case "3":
                            return horaRegistro >= new TimeSpan(22, 15, 0) ||
                                   horaRegistro <= new TimeSpan(6, 0, 0);
                        default:
                            return true;
                    }
                }).ToList();
            }

            // Agrupar por orden
            var grouped = filteredData
                .GroupBy(r => r.Orden)
                .OrderBy(g => g.Key)
                .ToList();

            FilteredCollection = grouped;
            currentPage = 1; // Reiniciar a la primera página cuando cambian los filtros
            UpdatePagedCollection();
        }

        private void UpdatePagedCollection()
        {
            var filteredList = FilteredCollection?.ToList() ?? new List<IGrouping<int?, ViewRegistros>>();

            if (!filteredList.Any())
            {
                totalPages = 1;
                currentPage = 1;
                PagedCollection = filteredList;
                return;
            }

            totalPages = (int)Math.Ceiling(filteredList.Count / (double)pageSize);

            if (currentPage < 1)
                currentPage = 1;
            else if (currentPage > totalPages)
                currentPage = totalPages;

            PagedCollection = filteredList
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        private void ChangePage(int page)
        {
            if (page == currentPage || page < 1 || page > totalPages)
                return;

            currentPage = page;
            UpdatePagedCollection();
        }

        public class Grouping<TKey, TElement> : IGrouping<TKey, TElement>
        {
            private readonly List<TElement> _items;

            public Grouping(TKey key, IEnumerable<TElement> items)
            {
                Key = key;
                _items = items.ToList();
            }

            public TKey Key { get; }

            public IEnumerator<TElement> GetEnumerator() => _items.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class GrupoKey
        {
            public int? Orden { get; set; } 
            public string NoTicket { get; set; }
        }
        // Asegurarse de detener el temporizador cuando se cierre la página o se desactive el componente

    }

}
