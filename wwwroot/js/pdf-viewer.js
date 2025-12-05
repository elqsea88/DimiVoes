// wwwroot/js/pdf-viewer.js
let pdfDoc = null;
let pageNum = 1;
let isRendering = false;
let pageNumPending = null;

function inicializarPDFJS() {
    console.log("Inicializando PDF.js...");

    // Configurar el worker
    if (typeof pdfjsLib !== 'undefined' && pdfjsLib.GlobalWorkerOptions) {
        pdfjsLib.GlobalWorkerOptions.workerSrc = '/js/pdfjs/pdf.worker.min.js';
        console.log("PDF.js configurado correctamente");
        inicializarModalFunctions();
    } else {
        console.error("PDF.js no está disponible");
        cargarPDFJSLocalmente();
    }
}

function cargarPDFJSLocalmente() {
    console.log("Cargando PDF.js localmente...");

    const script = document.createElement('script');
    script.src = '/js/pdfjs/pdf.min.js';
    script.onload = function () {
        console.log("PDF.js cargado localmente");
        if (typeof pdfjsLib !== 'undefined') {
            pdfjsLib.GlobalWorkerOptions.workerSrc = '/js/pdfjs/pdf.worker.min.js';
            inicializarModalFunctions();
        }
    };
    script.onerror = function () {
        console.error("Error cargando PDF.js local, intentando CDN...");
        cargarPDFJSDesdeCDN();
    };
    document.head.appendChild(script);
}

function cargarPDFJSDesdeCDN() {
    console.log("Cargando PDF.js desde CDN...");

    const script = document.createElement('script');
    script.src = 'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.4.120/pdf.min.js';
    script.onload = function () {
        console.log("PDF.js cargado desde CDN");
        if (typeof pdfjsLib !== 'undefined') {
            pdfjsLib.GlobalWorkerOptions.workerSrc =
                'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.4.120/pdf.worker.min.js';
            inicializarModalFunctions();
        }
    };
    script.onerror = function () {
        console.error("Error cargando PDF.js desde CDN");
    };
    document.head.appendChild(script);
}

function inicializarModalFunctions() {
    console.log("Inicializando funciones del modal...");

    // Función para mostrar PDF en el modal
    window.mostrarPDFEnModal = function (base64Data) {
        console.log("Mostrando PDF en modal", base64Data.substring(0, 50) + "...");

        const pdfViewer = document.getElementById('pdfViewerContainer');
        const imageViewer = document.getElementById('imageViewerContainer');
        const pdfNavigation = document.getElementById('pdfNavigation');

        if (pdfViewer) pdfViewer.style.display = 'block';
        if (imageViewer) imageViewer.style.display = 'none';
        if (pdfNavigation) pdfNavigation.style.display = 'flex';

        // Limpiar canvas existente
        const canvas = document.getElementById('pdfCanvas');
        if (canvas) {
            const ctx = canvas.getContext('2d');
            ctx.clearRect(0, 0, canvas.width, canvas.height);
        }

        // Cargar PDF
        if (typeof pdfjsLib !== 'undefined') {
            console.log("Cargando documento PDF...");

            // Limpiar documento anterior
            if (pdfDoc) {
                pdfDoc.destroy();
                pdfDoc = null;
            }

            const loadingTask = pdfjsLib.getDocument(base64Data);
            loadingTask.promise.then(pdf => {
                console.log("PDF cargado:", pdf.numPages, "páginas");
                pdfDoc = pdf;
                pageNum = 1;
                renderPage(pageNum);

                // Configurar event listeners para navegación
                setupNavigationListeners();
            }).catch(error => {
                console.error("Error cargando PDF:", error);
            });
        } else {
            console.error("pdfjsLib no está definido");
        }
    };

    // Función para mostrar imagen en el modal
    window.mostrarImagenEnModal = function (base64Data) {
        console.log("Mostrando imagen en modal");
        const pdfViewer = document.getElementById('pdfViewerContainer');
        const imageViewer = document.getElementById('imageViewerContainer');
        const pdfNavigation = document.getElementById('pdfNavigation');

        if (pdfViewer) pdfViewer.style.display = 'none';
        if (imageViewer) imageViewer.style.display = 'block';
        if (pdfNavigation) pdfNavigation.style.display = 'none';

        const imgPreview = document.getElementById('imagePreview');
        if (imgPreview) {
            imgPreview.src = base64Data;
            imgPreview.onload = function () {
                console.log("Imagen cargada correctamente");
            };
        }
    };

    // Función para establecer el título del documento
    window.setDocumentTitle = function (title) {
        console.log("Estableciendo título:", title);
        const titleElement = document.getElementById('pdfPreviewModalLabel');
        if (titleElement) {
            titleElement.textContent = title;
        }
    };

    // Función para establecer la categoría del documento
    window.setDocumentCategory = function (category) {
        console.log("Estableciendo categoría:", category);
        const categoryElement = document.getElementById('documentCategory');
        const categoryBadge = document.getElementById('documentCategoryBadge');

        if (categoryElement) {
            categoryElement.textContent = category || 'Sin categoría';
        }

        if (categoryBadge) {
            // Cambiar color según la categoría
            if (category && category.toUpperCase().includes('EMPAQUE')) {
                categoryBadge.className = 'badge bg-warning';
            } else {
                categoryBadge.className = 'badge bg-info';
            }
        }
    };
}

// Función para configurar los event listeners de navegación
function setupNavigationListeners() {
    const prevBtn = document.getElementById('prevPage');
    const nextBtn = document.getElementById('nextPage');

    // Remover event listeners existentes para evitar duplicados
    if (prevBtn) {
        prevBtn.onclick = null;
        prevBtn.addEventListener('click', onPrevPage);
    }

    if (nextBtn) {
        nextBtn.onclick = null;
        nextBtn.addEventListener('click', function () {
            console.log("Next button clicked");
            onNextPage();
        });
    }
}

// Función para ir a la página anterior
function onPrevPage() {
    console.log("Prev page clicked, current page:", pageNum);

    // Si ya se está renderizando una página, ignorar el clic para evitar saltos
    if (isRendering) {
        console.log("Ignorando clic en Anterior porque todavía se está renderizando");
        return;
    }

    if (pageNum <= 1) return;
    pageNum--;
    queueRenderPage(pageNum);
}

// Función para ir a la página siguiente
function onNextPage() {
    console.log("Next page clicked, current page:", pageNum);

    // Si ya se está renderizando una página, ignorar el clic para evitar saltos
    if (isRendering) {
        console.log("Ignorando clic en Siguiente porque todavía se está renderizando");
        return;
    }

    if (pageNum >= pdfDoc.numPages) return;
    pageNum++;
    queueRenderPage(pageNum);
}

// Función para encolar la renderización de página
function queueRenderPage(num) {
    if (isRendering) {
        pageNumPending = num;
    } else {
        renderPage(num);
    }
}

// Función para renderizar página
function renderPage(num) {
    console.log("Renderizando página:", num);
    isRendering = true;

    if (!pdfDoc) {
        console.error("PDF no definido en renderPage");
        isRendering = false;
        return;
    }

    pdfDoc.getPage(num).then(page => {
        const scale = 1.5;
        const viewport = page.getViewport({ scale });

        const canvas = document.getElementById('pdfCanvas');
        if (canvas) {
            const ctx = canvas.getContext('2d');
            canvas.height = viewport.height;
            canvas.width = viewport.width;

            const renderContext = {
                canvasContext: ctx,
                viewport: viewport
            };

            const renderTask = page.render(renderContext);

            renderTask.promise.then(() => {
                console.log("Página renderizada:", num);
                isRendering = false;

                // Actualizar información de página
                const pageInfo = document.getElementById('pageInfo');
                if (pageInfo) {
                    pageInfo.textContent = `Página ${num} de ${pdfDoc.numPages}`;
                }

                // Actualizar estado de botones
                const prevBtn = document.getElementById('prevPage');
                const nextBtn = document.getElementById('nextPage');
                if (prevBtn) prevBtn.disabled = num <= 1;
                if (nextBtn) nextBtn.disabled = num >= pdfDoc.numPages;

                // Renderizar página pendiente si existe
                if (pageNumPending !== null) {
                    renderPage(pageNumPending);
                    pageNumPending = null;
                }
            }).catch(error => {
                console.error("Error renderizando página:", error);
                isRendering = false;
            });
        }
    }).catch(error => {
        console.error("Error obteniendo página:", error);
        isRendering = false;
    });
}

// Función interna para limpiar el estado del visor PDF (canvas, imagen, variables)
function limpiarEstadoPdfViewer() {
    // Limpiar recursos PDF
    if (pdfDoc) {
        try { pdfDoc.destroy(); } catch (e) { console.warn('Error al destruir pdfDoc', e); }
        pdfDoc = null;
    }

    pageNum = 1;
    isRendering = false;
    pageNumPending = null;

    const canvas = document.getElementById('pdfCanvas');
    if (canvas) {
        const ctx = canvas.getContext('2d');
        ctx.clearRect(0, 0, canvas.width, canvas.height);
    }

    const imgPreview = document.getElementById('imagePreview');
    if (imgPreview) {
        imgPreview.src = '';
    }
}

// Asegurar limpieza cuando el modal se cierra por cualquier medio (X, botón Cerrar, etc.)
document.addEventListener('DOMContentLoaded', () => {
    const modalElement = document.getElementById('pdfPreviewModal');
    if (!modalElement) return;

    modalElement.addEventListener('hidden.bs.modal', () => {
        console.log('pdfPreviewModal hidden, limpiando estado y backdrop');
        limpiarEstadoPdfViewer();

        // Forzar limpieza de posibles backdrops huérfanos
        const backdrops = document.querySelectorAll('.modal-backdrop');
        backdrops.forEach(b => b.parentNode && b.parentNode.removeChild(b));
        document.body.classList.remove('modal-open');
        document.body.style.removeProperty('padding-right');
    });
});

// Función pública para cerrar completamente el modal desde C#
window.cerrarModalCompletamente = function () {
    console.log("Cerrando modal completamente (desde C#)");

    const modalElement = document.getElementById('pdfPreviewModal');
    if (modalElement && typeof bootstrap !== 'undefined') {
        const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
        modal.hide();
    } else {
        // Si por alguna razón no está Bootstrap, al menos limpiamos el estado
        limpiarEstadoPdfViewer();
    }
};
