using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ZXing;
using ZXing.Windows.Compatibility;

namespace DimiVoestalpine.Helpers
{
    public static class BarcodeHelper
    {
        public static string GenerarCodigoBarrasBase64(string texto)
        {
            var barcodeWriter = new ZXing.BarcodeWriter<Bitmap>
            {
                Format = ZXing.BarcodeFormat.CODE_128,
                Options = new ZXing.Common.EncodingOptions
                {
                    Width = 300,
                    Height = 100,
                    Margin = 10
                },
                Renderer = new BitmapRenderer() // 👈 necesario para que genere imágenes tipo Bitmap
            };

            using Bitmap bitmap = barcodeWriter.Write(texto);
            using MemoryStream ms = new();
            bitmap.Save(ms, ImageFormat.Png);
            return Convert.ToBase64String(ms.ToArray());
        }
    }
}
