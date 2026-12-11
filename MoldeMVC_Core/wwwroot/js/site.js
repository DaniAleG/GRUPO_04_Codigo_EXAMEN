// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

//******************** Barra lateral: el botón redondo la encoge y la agranda ********************
(function () {
    const sidebar = document.getElementById('tvSidebar');
    const toggler = document.getElementById('tvToggler');
    if (!sidebar || !toggler) return;

    try {
        if (localStorage.getItem('tvSidebarEncogida') === '1') sidebar.classList.add('tv-encogida');
    } catch (e) { /* sin almacenamiento: se queda abierta */ }

    toggler.addEventListener('click', function () {
        sidebar.classList.toggle('tv-encogida');
        try {
            localStorage.setItem('tvSidebarEncogida', sidebar.classList.contains('tv-encogida') ? '1' : '0');
        } catch (e) { }
    });
})();
//*************************************************************************************************

//******************** Tablas como el enunciado: Mostrar N registros, Buscar y paginación ********************
// Basta con poner la clase "tabla-datos" a la tabla (dentro de un div.table-responsive).
// Las filas con la clase "fila-vacia" (ej: "No hay registros") no se cuentan.
(function () {
    document.querySelectorAll('table.tabla-datos').forEach(function (tabla) {
        const tbody = tabla.tBodies[0];
        if (!tbody) return;

        const filas = Array.from(tbody.rows).filter(f => !f.classList.contains('fila-vacia'));
        Array.from(tbody.rows).filter(f => f.classList.contains('fila-vacia')).forEach(f => f.remove());
        const columnas = tabla.tHead ? tabla.tHead.rows[0].cells.length : 1;
        const contenedor = tabla.closest('.table-responsive') || tabla;

        // ----- Barra superior: Mostrar N registros / Buscar -----
        const barra = document.createElement('div');
        barra.className = 'd-flex flex-wrap justify-content-between align-items-center mb-3 gap-2 small text-muted';
        barra.innerHTML =
            '<div class="d-flex align-items-center gap-2">Mostrar ' +
            '<select class="form-select form-select-sm" style="width:auto">' +
            '<option value="5">5</option><option value="10" selected>10</option><option value="25">25</option><option value="50">50</option>' +
            '</select> registros</div>' +
            '<div class="d-flex align-items-center gap-2"><label class="mb-0">Buscar:</label>' +
            '<input type="search" class="form-control form-control-sm" style="width:200px" /></div>';
        contenedor.parentNode.insertBefore(barra, contenedor);
        const tam = barra.querySelector('select');
        const buscar = barra.querySelector('input');

        // ----- Pie: Mostrando registros ... / paginación -----
        const pie = document.createElement('div');
        pie.className = 'd-flex flex-wrap justify-content-between align-items-center mt-3 gap-2';
        pie.innerHTML = '<div class="small text-muted"></div><ul class="pagination pagination-sm mb-0"></ul>';
        contenedor.parentNode.insertBefore(pie, contenedor.nextSibling);
        const info = pie.querySelector('div');
        const paginacion = pie.querySelector('ul');

        // ----- Fila "No se encontraron registros" -----
        const sinResultados = document.createElement('tr');
        sinResultados.innerHTML = '<td colspan="' + columnas + '" class="text-center text-muted py-4">No se encontraron registros</td>';
        sinResultados.classList.add('d-none');
        tbody.appendChild(sinResultados);

        let pagina = 1;

        function boton(texto, numPagina, deshabilitado, activo) {
            const li = document.createElement('li');
            li.className = 'page-item' + (deshabilitado ? ' disabled' : '') + (activo ? ' active' : '');
            const a = document.createElement('a');
            a.className = 'page-link';
            a.href = '#';
            a.textContent = texto;
            a.addEventListener('click', function (e) {
                e.preventDefault();
                if (!deshabilitado) { pagina = numPagina; dibujar(); }
            });
            li.appendChild(a);
            return li;
        }

        function dibujar() {
            const texto = buscar.value.trim().toLowerCase();
            const porPagina = parseInt(tam.value, 10);
            const visibles = filas.filter(f => f.textContent.toLowerCase().includes(texto));
            const totalPaginas = Math.max(1, Math.ceil(visibles.length / porPagina));
            if (pagina > totalPaginas) pagina = totalPaginas;

            const inicio = (pagina - 1) * porPagina;
            const fin = inicio + porPagina;
            filas.forEach(f => f.classList.add('d-none'));
            visibles.slice(inicio, fin).forEach(f => f.classList.remove('d-none'));
            sinResultados.classList.toggle('d-none', visibles.length > 0);

            info.textContent = visibles.length === 0
                ? 'Mostrando registros del 0 al 0 de un total de 0 registros'
                : 'Mostrando registros del ' + (inicio + 1) + ' al ' + Math.min(fin, visibles.length) +
                  ' de un total de ' + visibles.length + ' registros';

            paginacion.innerHTML = '';
            paginacion.appendChild(boton('Anterior', pagina - 1, pagina === 1, false));
            for (let i = 1; i <= totalPaginas; i++) {
                paginacion.appendChild(boton(String(i), i, false, i === pagina));
            }
            paginacion.appendChild(boton('Siguiente', pagina + 1, pagina === totalPaginas, false));
        }

        buscar.addEventListener('input', function () { pagina = 1; dibujar(); });
        tam.addEventListener('change', function () { pagina = 1; dibujar(); });
        dibujar();
    });
})();
//*************************************************************************************************************
