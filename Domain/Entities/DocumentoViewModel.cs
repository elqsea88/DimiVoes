using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    // En DimiVoestalpine.Domain.Entities
    public class DocumentoViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string FilePath { get; set; }
        public string TipoDocumento { get; set; }
        public int? CategoriaId { get; set; }  // Asegúrate que esta propiedad existe
        public string CategoriaNombre { get; set; }  // Y esta también
        public string LineaProduccion { get; set; }  // ← Nueva propiedad para la línea de producción
    }
}