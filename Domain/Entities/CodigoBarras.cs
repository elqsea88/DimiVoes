using System;

public class CodigoBarras
{
    public int Id { get; set; }
    public string Codigo { get; set; }
    public string Descripcion { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}

public class DocumentoPDF
{
    public int Id { get; set; }
    public string NombreArchivo { get; set; }
    public string RutaAlmacenamiento { get; set; }
    public long TamanoBytes { get; set; }
    public DateTime FechaSubida { get; set; } = DateTime.Now;
    public string TipoRelacion { get; set; } // "Técnico", "Certificado", etc.
    public int CodigoBarrasId { get; set; }
}

public class DocumentoViewModel
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string FilePath { get; set; }
    public string TipoDocumento { get; set; }
    public int? CategoriaId { get; set; }
    public string CategoriaNombre { get; set; }
    public int Linea { get; set; }

}