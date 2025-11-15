// En tu archivo JavaScript o en una sección <script>
// En tu archivo JavaScript o en una sección <script>
function initializeDataTable(isGrouped) {
    const tableId = isGrouped ? '#tabla-agrupada' : '#tabla-detallada';

    // Destruir tabla existente si hay una
    if ($.fn.DataTable.isDataTable(tableId)) {
        $(tableId).DataTable().destroy();
    }
    ['#tabla-agrupada', '#tabla-detallada'].forEach(id => {
        if ($.fn.DataTable.isDataTable(id)) {
            $(id).DataTable().destroy();
        }
    });

    // Configuración común
    const commonConfig = {
        responsive: true,
        language: {
            url: '//cdn.datatables.net/plug-ins/1.13.6/i18n/es-ES.json'
        },
        dom: '<"top"f>rt<"bottom"lip><"clear">',
        pageLength: 10
    };

    // Configuración específica para vista agrupada
    if (isGrouped) {
        $(tableId).DataTable({
            ...commonConfig,
            columnDefs: [
                { targets: 0, width: "15%" },
                { targets: 1, width: "20%" },
                { targets: 2, width: "40%" },
                { targets: 3, width: "10%" },
                { targets: 4, width: "15%", orderable: false }
            ]
        });
    } else {
        // Configuración para vista detallada
        $(tableId).DataTable({
            ...commonConfig,
            columnDefs: [
                { targets: 0, width: "10%" },
                { targets: 1, width: "20%" },
                { targets: 2, width: "20%" },
                { targets: 3, width: "15%" },
                { targets: 4, width: "10%" },
                { targets: 5, width: "15%" },
                { targets: 6, width: "10%", orderable: false }
            ]
        });
    }
}

// Limpieza al desmontar el componente - CORREGIDO EL NOMBRE
function destroyDataTableIfExists() {
    ['#tabla-agrupada', '#tabla-detallada'].forEach(id => {
        if ($.fn.DataTable.isDataTable(id)) {
            $(id).DataTable().destroy();
        }
    });
}

// Función para refrescar la tabla después de eliminar
function refreshDataTable(isGrouped) {
    destroyDataTableIfExists();
    setTimeout(() => {
        initializeDataTable(isGrouped);
    }, 50);
}

// Modificar la función mostrarPDFEnModal
window.mostrarPDFEnModal = function (dataUrl) {
    // Cerrar cualquier modal existente primero
    var existingModal = bootstrap.Modal.getInstance(document.getElementById('pdfPreviewModal'));
    if (existingModal) {
        existingModal.hide();
        $(document.getElementById('pdfPreviewModal')).off('hidden.bs.modal');
        document.querySelector('.modal-backdrop')?.remove();
        document.body.classList.remove('modal-open');
    }

    // Limpiar estado anterior
    if (window.pdfDoc) {
        window.pdfDoc.destroy();
        window.pdfDoc = null;
    }

    // Configurar nuevo modal
    window.pageNum = 1;

    pdfjsLib.getDocument(dataUrl).promise.then(function (pdfDoc_) {
        window.pdfDoc = pdfDoc_;
        document.getElementById('pageInfo').textContent = 'Página 1 de ' + pdfDoc_.numPages;
        window.renderPage(window.pageNum);

        var modal = new bootstrap.Modal(document.getElementById('pdfPreviewModal'));

        // Configurar evento de cierre
        $(document.getElementById('pdfPreviewModal')).one('hidden.bs.modal', function () {
            if (window.pdfDoc) {
                window.pdfDoc.destroy();
                window.pdfDoc = null;
            }
            DotNet.invokeMethodAsync('YourAssemblyName', 'ModalCerrado');
        });

        modal.show();
    }).catch(function (error) {
        console.error('Error al cargar el PDF:', error);
        alert('Error al cargar el PDF: ' + error.message);
    });
};

// Limpieza al desmontar el componente
function destroyDataTableIfExists() {
    ['#tabla-agrupada', '#tabla-detallada'].forEach(id => {
        if ($.fn.DataTable.isDataTable(id)) {
            $(id).DataTable().destroy();
        }
    });
}
// Modificar la función mostrarPDFEnModal
window.mostrarPDFEnModal = function (dataUrl) {
    // Cerrar cualquier modal existente primero
    var existingModal = bootstrap.Modal.getInstance(document.getElementById('pdfPreviewModal'));
    if (existingModal) {
        existingModal.hide();
        $(document.getElementById('pdfPreviewModal')).off('hidden.bs.modal');
        document.querySelector('.modal-backdrop')?.remove();
        document.body.classList.remove('modal-open');
    }

    // Limpiar estado anterior
    if (window.pdfDoc) {
        window.pdfDoc.destroy();
        window.pdfDoc = null;
    }

    // Configurar nuevo modal
    window.pageNum = 1;

    pdfjsLib.getDocument(dataUrl).promise.then(function (pdfDoc_) {
        window.pdfDoc = pdfDoc_;
        document.getElementById('pageInfo').textContent = 'Página 1 de ' + pdfDoc_.numPages;
        window.renderPage(window.pageNum);

        var modal = new bootstrap.Modal(document.getElementById('pdfPreviewModal'));

        // Configurar evento de cierre
        $(document.getElementById('pdfPreviewModal')).one('hidden.bs.modal', function () {
            if (window.pdfDoc) {
                window.pdfDoc.destroy();
                window.pdfDoc = null;
            }
            DotNet.invokeMethodAsync('YourAssemblyName', 'ModalCerrado');
        });

        modal.show();
    }).catch(function (error) {
        console.error('Error al cargar el PDF:', error);
        alert('Error al cargar el PDF: ' + error.message);
    });
};