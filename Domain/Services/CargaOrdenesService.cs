using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Services
{
    public  class CargaOrdenesService
    {
        public bool CargaOrdenes { get; private set; }

        // Método para activar o desactivar Cargar órdenes
        public void ActivarCargaOrdenes()
        {
            CargaOrdenes = true;
        }

        public void DesactivarCargaOrdenes()
        {
            CargaOrdenes = false;
        }
    }
}
