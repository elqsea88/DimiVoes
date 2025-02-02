using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class CatalogoIngEntity
    {
        public int Id { get; set; }         
        public string ItemMaterial { get; set; } = string.Empty; 
        public string Seca { get; set; } = string.Empty;         
        public string Binder { get; set; } = string.Empty;     
    }
}
