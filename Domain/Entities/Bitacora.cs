using System;

namespace DimiVoestalpine.Domain.Entities
{
    public class ViewRegistros
    {
        public int? Orden { get; set; }
        public int? Lote { get; set; }
        public string? Material { get; set; }
        public string? NoTicket { get; set; }  // Cambiado a string para evitar problemas de conversión
        public string? Pos { get; set; }
        public string? Componente { get; set; }
        public decimal? Cantidad { get; set; }
        public int? Estatus { get; set; }  // Cambiado de bool? a int? si en SQL es un BIT
        public string? TipoMaterial { get; set; }
        public DateTime? FechaHora { get; set; }
        public decimal? PesoReal { get; set; }
        public int ? IsDouble{ get; set; }
    }
}
