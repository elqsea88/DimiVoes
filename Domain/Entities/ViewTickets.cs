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
        public string Fecha_Registro { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
        public string BarCodeImage { get; set; } = string.Empty;
        public List<ViewTicketsDetails> Details { get; set; } = new List<ViewTicketsDetails>();
        public bool CanUnlock { get; set; }
        public int Estatus { get; set; }
        public int status { get => Estatus; set => Estatus = value; } // Propiedad de alias
        public int TicketEstatus { get; set; } // 1=Bloqueado, 0=Libre
        public int NoTicket { get; set; }  // Cambiado a NoTicket // El número específico (ej. 2)
                                           //public int OpSap { get; set; }       // Orden SAP relacionada
                                           //public int Estatus { get; set; }      // 1=Bloqueado, 0=Libre
                                           //public bool HasChanges { get; set; }

        public bool OriginalIsDouble { get; set; } // Para guardar el estado original
        public int OriginalMezclas { get; set; }  // Para guardar el valor original
        public bool HasChanges { get; set; }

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
        public string Fecha_Registro { get; set; } = string.Empty;
        public string Seca { get; set; } = string.Empty;
        public decimal TotalSeca { get; set; }
        public string Binder { get; set; } = string.Empty;
        public decimal TotalBinder { get; set; }
        public bool IsDouble { get; set; }
        public bool IsSelected { get; set; }
        public string BarCodeImage { get; set; } = string.Empty;
        public bool CanUnlock { get; set; }
        public int Estatus { get; set; } // 0 = Bloqueado, 1 = Desbloqueado

        public int Status { get; set; }    // Corresponde a vt.status en SQL

        public int TicketEstatus { get; set; } // 1=Bloqueado, 0=Libre
        public int NoTicket { get; set; } // Cambiado a NoTicket
                                          //public int OpSap { get; set; }       // Orden SAP relacionada
                                          //public int Estatus { get; set; }      // 1=Bloqueado, 0=Libre


    }
}