using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class HistorialEscaneo
    {
        public DateTime FechaEscaneo { get; set; }
        public string Dispositivo { get; set; }
        public string CodigoBarras { get; set; }
        public string Ubicacion { get; set; }
        public string Usuario { get; set; }
    }
}
