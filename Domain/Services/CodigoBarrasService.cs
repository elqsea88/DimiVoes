using DimiVoestalpine.Repositories;
using DimiVoestalpine.Domain.Entities;
using Microsoft.AspNetCore.Components.Forms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace DimiVoestalpine.Domain.Services
{
    public class CodigoBarrasService
    {
        private readonly CodigoBarrasRepository _repository;

        public CodigoBarrasService(CodigoBarrasRepository repository)
        {
            _repository = repository;
        }

        public async Task<int> ProcesarCodigoBarras(string codigo, string descripcion = null)
        {
            return await _repository.RegistrarCodigoBarras(codigo, descripcion);
        }

        public async Task<IEnumerable<DocumentoViewModel>> ObtenerDocumentosAsociados(string codigo)
        {
            return await _repository.ObtenerDocumentosPorCodigo(codigo);
        }

        public async Task<int> SubirDocumentoAsociado(string codigoBarras, IBrowserFile archivo, string tipoRelacion)
        {
            // 1. Registrar el código de barras si no existe
            var codigoId = await _repository.RegistrarCodigoBarras(codigoBarras);

            // 2. Crear nombre de archivo único
            var fileName = $"{codigoBarras}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(archivo.Name)}";

            // 3. Ruta temporal para el archivo
            var tempPath = Path.Combine(Path.GetTempPath(), fileName);

            // 4. Guardar el archivo temporalmente
            await using (var stream = new FileStream(tempPath, FileMode.Create))
            {
                await archivo.OpenReadStream().CopyToAsync(stream);
            }

            // 5. Crear el modelo de archivo
            var fileModel = new FileUploadModel
            {
                FileName = fileName,
                ContentType = archivo.ContentType,
                Size = archivo.Size,
                TempFilePath = tempPath
            };

            // 6. Registrar documento en la base de datos
            return await _repository.RegistrarDocumento(codigoId, fileModel);
        }
        public async Task<bool> VerificarExistenciaCodigo(string codigo)
        {
            return await _repository.CodigoExiste(codigo);
        }
    }
}