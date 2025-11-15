using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{

    public class CategoriaDocumento
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
    }
    public class FileUploadModel
    {
        public int? CategoriaId { get; set; } // Nueva propiedad
        public string FileName { get; set; }
        public string ContentType { get; set; } 
        public long Size { get; set; }
        public string TempFilePath { get; set; }
        public bool EsExistente { get; set; }
        public string Descripcion { get; set; } // Nueva propiedad


        // Para manejar el archivo original en ediciones
        public string RutaArchivoOriginal { get; set; }
    }
}

