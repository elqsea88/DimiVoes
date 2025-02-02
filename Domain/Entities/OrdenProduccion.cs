using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class OrdenProduccion
    {
        public int Id { get; set; }

        public int Item { get; set; }

        public string Less { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public int KgProgramados { get; set; }

        public double NoMezcla { get; set; }

        public int Orden { get; set; }

        public int Lote { get; set; }

        public string Pedido { get; set; } = string.Empty;

        public string Comentario { get; set; } = string.Empty;

        public double Diametro { get; set; }

        public string Seca { get; set; } = string.Empty;

        public string Binder { get; set; } = string.Empty;
        public bool Status { get; set; } = true;
        public bool IsDouble { get; set; } = true;
        
        public DateTime Fecha_Registro { get; set; } = DateTime.Now;
    }
}
