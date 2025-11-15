using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Entities
{
    public class BarcodeRegistration
    {
        public string Barcode { get; set; }
        public string Description { get; set; }
        public DateTime RegistrationDate { get; set; }
        public List<string> AssociatedFiles { get; set; } = new List<string>();
    }
}
