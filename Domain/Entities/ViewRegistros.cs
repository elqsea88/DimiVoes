using System;

namespace DimiVoestalpine.Domain.Entities
{
    public class ViewHome
    {
        public int? Orden { get; set; }
        public int? Lote { get; set; }
        public string? Material { get; set; }
        public string? NoTicket { get; set; }
        public string? Pos { get; set; }
        public string? Componente { get; set; }
        public decimal? Cantidad { get; set; }
        public int? Estatus { get; set; }
        public string? TipoMaterial { get; set; }
        public DateTime? FechaHora { get; set; }
        public decimal? PesoReal { get; set; }
        public int? IsDouble { get; set; }
        public bool IsSelected { get; set; } // Añadir esta propiedad
    }
}
