using System.Collections.Generic;

namespace DimiVoestalpine.Domain.Entities
{
    public class ViewTickets
    {
        public int Id { get; set; }
        public int Item { get; set; }

        public int OP { get; set; }

        public int OpSap { get; set; }

        public string Descripcion { get; set; } = string.Empty;

        public decimal Diametro { get; set; }

        public int Mezclas { get; set; }
        public int MezclaTotal { get; set; }

        public string Seca { get; set; } = string.Empty;

        public decimal TotalSeca { get; set; }

        public string Binder { get; set; } = string.Empty;
        public decimal TotalBinder { get; set; }
        public bool IsDouble { get; set; }
        public bool IsSelected { get; set; }
        public string BarCodeImage { get; set; } = string.Empty;
        public List<ViewTicketsDetails> Details { get; set; } = new List<ViewTicketsDetails>();
        public string BarCodeBinderImage { get; internal set; }
    }
    public class ViewTicketsDetails
    {
        public int Id { get; set; }
        public int Item { get; set; }
        public int OP { get; set; }

        public int OpSap { get; set; }

        public string Descripcion { get; set; } = string.Empty;

        public decimal Diametro { get; set; }

        public int Mezclas { get; set; }

        public string Seca { get; set; } = string.Empty;

        public decimal TotalSeca { get; set; }

        public string Binder { get; set; } = string.Empty;
        public decimal TotalBinder { get; set; }
        public bool IsDouble { get; set; }
        public bool IsSelected { get; set; }
        public string BarCodeImage { get; set; } = string.Empty;
    }
}
