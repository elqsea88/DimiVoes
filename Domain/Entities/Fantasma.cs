using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class Fantasma
    {
        public int Id { get; set; }

        public int Lmatal { get; set; }

        public string Material { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public string Pos { get; set; } = string.Empty;

        public string Componente { get; set; } = string.Empty;

        public decimal Cantidad { get; set; }
    }
}
