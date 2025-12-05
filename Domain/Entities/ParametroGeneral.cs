using System;

namespace DimiVoestalpine.Domain.Entities
{
    /// <summary>
    /// Representa un parámetro general de configuración almacenado en base de datos.
    /// </summary>
    public class ParametroGeneral
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
    }
}
