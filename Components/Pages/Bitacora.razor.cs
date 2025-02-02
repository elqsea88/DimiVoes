using BlazorBootstrap;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DimiVoestalpine.Components.Pages
{
    public partial class Bitacora
    {
        internal List<ViewRegistros> Collection { get; set; } = new();
        private List<ViewRegistros> FilteredCollection { get; set; } = new();
        private string searchTerm = string.Empty;

        // Campo para la fecha seleccionada
        private DateTime? fechaFiltro = null;

        protected override async Task OnInitializedAsync()
        {
            // Cargar los datos
            Collection = (await GetbitacoraAsync()).ToList();
            FilteredCollection = new List<ViewRegistros>(Collection);
        }

        // Método para obtener los registros de la bitácora
        private async Task<IEnumerable<ViewRegistros>> GetbitacoraAsync()
        {
            return await bitacoraRepository.GetbitacoraAsync();
        }

        // Método de búsqueda
        private void Buscar()
        {
            // Si el campo de búsqueda está vacío y no se ha seleccionado una fecha, mostramos toda la colección
            if (string.IsNullOrWhiteSpace(searchTerm) && !fechaFiltro.HasValue)
            {
                FilteredCollection = new List<ViewRegistros>(Collection);
            }
            else
            {
                FilteredCollection = Collection.Where(item =>
                    // Filtro por texto
                    (string.IsNullOrWhiteSpace(searchTerm) || (
                        (item.Orden?.ToString() ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (item.Lote?.ToString() ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (item.Material ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (item.NoTicket ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (item.Componente ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (item.Estatus?.ToString() ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    ))
                    &&
                    // Filtro por fecha (ignorando la hora)
                    (!fechaFiltro.HasValue || item.FechaHora.HasValue && item.FechaHora.Value.Date == fechaFiltro.Value.Date)
                ).ToList();
            }

            StateHasChanged(); // Notifica a Blazor que debe actualizar la vista
        }

    }
}
