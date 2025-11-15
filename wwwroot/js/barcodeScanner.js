// Instancia del lector de códigos de barras
let barcodeScanner = null;
let videoElement = null;

// Enfoque automático del input
window.focusInput = () => {
    const input = document.querySelector('.scanned-code');
    if (input) {
        input.focus();
        input.select();
    }
};

// Generar código de barras
window.generateBarcode = (elementId, code) => {
    try {
        // Limpiar el SVG existente
        const svgElement = document.getElementById(elementId);
        if (svgElement) {
            svgElement.innerHTML = '';
        }

        // Generar nuevo código de barras
        JsBarcode(`#${elementId}`, code, {
            format: "CODE128",
            lineColor: "#000",
            width: 2,
            height: 60,
            displayValue: true,
            fontSize: 16,
            margin: 10
        });
    } catch (e) {
        console.error("Error generating barcode:", e);
    }
};

// Inicializar el escáner
window.initBarcodeScanner = async (dotNetHelper) => {
    try {
        // Obtener el elemento de video
        videoElement = document.getElementById('scanner-video');

        // Configurar el escáner
        const stream = await navigator.mediaDevices.getUserMedia({ 
            video: { 
                facingMode: 'environment',
                width: { ideal: 1280 },
                height: { ideal: 720 }
            } 
        });

        videoElement.srcObject = stream;
        videoElement.play();

        // Inicializar el detector de códigos de barras
        barcodeScanner = new BarcodeDetector({ formats: ['ean_13', 'code_128', 'qr_code'] });

        // Escanear continuamente
        scanBarcode(dotNetHelper);
    } catch (error) {
        console.error('Error al inicializar el escáner:', error);
        alert('No se pudo iniciar el escáner: ' + error.message);
    }
};

// Detener el escáner
window.stopBarcodeScanner = () => {
    if (videoElement && videoElement.srcObject) {
        videoElement.srcObject.getTracks().forEach(track => track.stop());
        videoElement.srcObject = null;
    }
    barcodeScanner = null;
};

// Función de escaneo continuo
async function scanBarcode(dotNetHelper) {
    if (!barcodeScanner || !videoElement) return;

    try {
        const barcodes = await barcodeScanner.detect(videoElement);

        if (barcodes.length > 0) {
            const barcode = barcodes[0].rawValue;
            await dotNetHelper.invokeMethodAsync('OnBarcodeScanned', barcode);

            // Pausar brevemente para evitar múltiples lecturas
            await new Promise(resolve => setTimeout(resolve, 1000));
        }

        // Continuar escaneando
        requestAnimationFrame(() => scanBarcode(dotNetHelper));
    } catch (error) {
        console.error('Error al escanear:', error);
        // Reintentar después de un breve retraso
        setTimeout(() => scanBarcode(dotNetHelper), 500);
    }
}