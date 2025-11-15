//using DimiVoestalpine.Repositories;

//using System;
//using System.Collections.Generic;
//using System.ComponentModel.DataAnnotations;
//using System.Linq;
//using System.Threading.Tasks;

//namespace DimiVoestalpine.Pages
//{
//    public class ConsumoModel : ComponentBase
//    {
//        private readonly ConsumoRepository _consumoRepository;

//        public ConsumoModel(ConsumoRepository consumoRepository)
//        {
//            _consumoRepository = consumoRepository;
//        }

//        [BindProperty]
//        public ConsumoInputModel Input { get; set; }

//        public List<ConsumoViewModel> ConsumosRecientes { get; set; }
//        public string ModuloActual { get; set; }

//        public async Task OnGetAsync(string modulo)
//        {
//            ModuloActual = modulo ?? "General";
//            Input = new ConsumoInputModel
//            {
//                Modulo = modulo,
//                Fecha = DateTime.Now
//            };

//            // Obtener los últimos 10 consumos del módulo actual
//            ConsumosRecientes = (await _consumoRepository.ObtenerConsumosPorModulo(modulo))
//                .Select(c => new ConsumoViewModel
//                {
//                    Id = c.Id,
//                    Turno = c.Turno,
//                    Trefiladora = c.Trefiladora,
//                    Operador = c.Operador,
//                    Material = c.Material,
//                    Cantidad = c.Cantidad,
//                    Unidad = c.Unidad,
//                    Fecha = c.Fecha.ToString("g"),
//                    Observaciones = c.Observaciones
//                })
//                .Take(10)
//                .ToList();
//        }

//        public async Task<IActionResult> OnPostAsync()
//        {
//            if (!ModelState.IsValid)
//            {
//                return Page();
//            }

//            try
//            {
//                var consumo = new ConsumoModel
//                {
//                    Turno = Input.Turno,
//                    Trefiladora = Input.Trefiladora,
//                    NumeroEmpleado = Input.NumeroEmpleado,
//                    Operador = Input.Operador,
//                    TipoReporte = Input.TipoReporte,
//                    Orden = Input.Orden,
//                    Carga = Input.Carga,
//                    Material = Input.Material,
//                    Cantidad = Input.Cantidad,
//                    Unidad = "KG", // Siempre kilogramos
//                    Fecha = Input.Fecha,
//                    Observaciones = Input.Observaciones,
//                    Modulo = Input.Modulo
//                };

//                await _consumoRepository.RegistrarConsumo(consumo);

//                TempData["SuccessMessage"] = "Consumo registrado correctamente";
//                return RedirectToPage("/Consumos", new { modulo = Input.Modulo });
//            }
//            catch (Exception ex)
//            {
//                ModelState.AddModelError(string.Empty, $"Error al registrar el consumo: {ex.Message}");
//                return Page();
//            }
//        }

//        public async Task<IActionResult> OnPostDeleteAsync(int id)
//        {
//            try
//            {
//                var consumo = await _consumoRepository.ObtenerConsumoPorId(id);
//                if (consumo == null)
//                {
//                    return NotFound();
//                }

//                await _consumoRepository.EliminarConsumo(id);
//                TempData["SuccessMessage"] = "Consumo eliminado correctamente";
//                return RedirectToPage("/Consumos", new { modulo = consumo.Modulo });
//            }
//            catch (Exception ex)
//            {
//                TempData["ErrorMessage"] = $"Error al eliminar el consumo: {ex.Message}";
//                return RedirectToPage("/Consumos", new { modulo = Input?.Modulo });
//            }
//        }
//    }

//    public class ConsumoInputModel
//    {
//        [Required(ErrorMessage = "El turno es requerido")]
//        public string Turno { get; set; }

//        [Required(ErrorMessage = "La trefiladora es requerida")]
//        public string Trefiladora { get; set; }

//        [Required(ErrorMessage = "El número de empleado es requerido")]
//        [StringLength(10, ErrorMessage = "Máximo 10 caracteres")]
//        public string NumeroEmpleado { get; set; }

//        [Required(ErrorMessage = "El operador es requerido")]
//        public string Operador { get; set; }

//        [Required(ErrorMessage = "El tipo de reporte es requerido")]
//        public string TipoReporte { get; set; }

//        public string Orden { get; set; }
//        public string Carga { get; set; }

//        [Required(ErrorMessage = "El material es requerido")]
//        public string Material { get; set; }

//        [Required(ErrorMessage = "La cantidad es requerida")]
//        [Range(0.01, 10000, ErrorMessage = "La cantidad debe ser mayor que 0")]
//        public decimal Cantidad { get; set; }

//        [Required(ErrorMessage = "La fecha es requerida")]
//        public DateTime Fecha { get; set; }

//        public string Observaciones { get; set; }

//        [Required]
//        public string Modulo { get; set; }
//    }

//    public class ConsumoViewModel
//    {
//        public int Id { get; set; }
//        public string Turno { get; set; }
//        public string Trefiladora { get; set; }
//        public string Operador { get; set; }
//        public string Material { get; set; }
//        public decimal Cantidad { get; set; }
//        public string Unidad { get; set; }
//        public string Fecha { get; set; }
//        public string Observaciones { get; set; }
//    }
//}