using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class MatTubularesEntity
    {
        public int Id { get; set; } // Llave primaria autoincrementable
        public string NpSap { get; set; } = string.Empty;
        public string TextoMaterialSap { get; set; } = string.Empty;
        public string NpMezcla { get; set; } = string.Empty;
        public string TextoMaterial { get; set; } = string.Empty;
    }
}
