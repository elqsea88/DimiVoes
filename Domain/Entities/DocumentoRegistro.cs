using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class DocumentoRegistro
    {

        public int Id { get; set; }
        public string Codigo { get; set; }
        public string NombreArchivo { get; set; }
        public string TipoArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string Descripcion { get; set; } // Descripción individual
        public string Linea { get; set; }  // Nuevo campo
        public DateTime FechaCreacion { get; set; }
        public string BarcodeBase64 { get; set; }
        public bool EsNuevo { get; set; } // Nueva propiedad para UI
        public string RutaCodigoBarrasImagen { get; set; } // Aquí guardamos la ruta de la imagen generada del código de barras
        public int? CategoriaId { get; internal set; }
        public string CategoriaNombre { get; set; } // Nueva propiedad añadida
        public int IdCB { get; set; }


    }

}
