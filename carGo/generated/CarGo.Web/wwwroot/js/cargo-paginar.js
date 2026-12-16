// CarGo · "Ver más" para listas largas.
// Un contenedor con data-paginar="6" enseña solo sus 6 primeros hijos y pone debajo un botón
// "Ver más" que va enseñando los siguientes de 6 en 6. Con data-paginar-movil="3" en el móvil
// se empieza con menos. Cada vez que cambia lo que se ve, el contenedor lanza el evento
// "cg:paginado" (lo usa el mapa de viajes para dibujar solo los puntos de los viajes visibles).
(function () {
    function iniciar(lista) {
        var esMovil = window.matchMedia('(max-width: 767.98px)').matches;
        var paso = parseInt((esMovil && lista.dataset.paginarMovil) || lista.dataset.paginar, 10) || 6;
        var items = Array.prototype.filter.call(lista.children, function (el) { return el.nodeType === 1; });
        if (items.length <= paso) { lista.dispatchEvent(new CustomEvent('cg:paginado', { bubbles: true })); return; }

        var visibles = paso;
        var boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'cg-ver-mas';
        lista.insertAdjacentElement('afterend', boton);

        function pintar() {
            items.forEach(function (el, i) { el.hidden = i >= visibles; });
            var quedan = items.length - visibles;
            if (quedan <= 0) {
                boton.textContent = 'Ver menos';
                boton.setAttribute('aria-label', 'Ver menos publicaciones');
            } else {
                boton.textContent = 'Ver ' + Math.min(paso, quedan) + ' más (' + quedan + ' sin mostrar)';
                boton.removeAttribute('aria-label');
            }
            lista.dispatchEvent(new CustomEvent('cg:paginado', { bubbles: true }));
        }
        boton.addEventListener('click', function () {
            if (visibles >= items.length) {
                visibles = paso;
                lista.scrollIntoView({ behavior: 'smooth', block: 'start' });
            } else {
                var primeroNuevo = items[visibles];
                visibles += paso;
                pintar();
                if (primeroNuevo) { var f = primeroNuevo.querySelector('a, button'); if (f) f.focus({ preventScroll: true }); }
                return;
            }
            pintar();
        });
        pintar();
    }
    function todo() { document.querySelectorAll('[data-paginar]').forEach(iniciar); }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', todo); else todo();
})();

// Tablas de Mis reservas / Mis pagos: en el móvil cada fila se ve como una tarjeta.
// Para eso cada celda necesita saber el nombre de su columna (data-label), que se copia
// de la cabecera de la tabla.
(function () {
    function etiquetar() {
        document.querySelectorAll('table.cr-tabla').forEach(function (tabla) {
            var cabeceras = Array.prototype.map.call(tabla.querySelectorAll('thead th'), function (th) { return th.textContent.trim(); });
            tabla.querySelectorAll('tbody tr').forEach(function (tr) {
                Array.prototype.forEach.call(tr.children, function (td, i) {
                    if (cabeceras[i] && !td.hasAttribute('data-label')) td.setAttribute('data-label', cabeceras[i]);
                });
            });
        });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', etiquetar); else etiquetar();
})();
