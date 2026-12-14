// CarGo · Pantallas de reservas (Mis Reservas, Buscar reservas y Detalles).
// 1. Ventana "Rechazar": rellena la reserva y empieza el motivo con "Hola <nombre>, ".
// 2. Desplegable de estado con las opciones en píldoras (sustituye al <select>).
// 3. Calendario morado con "Borrar" y "Hoy" (sustituye a los <input type="date">).
// 4. Mapa del detalle con la ruta, la hora de llegada y el tiempo estimado.
// Sin JavaScript todo sigue funcionando con los controles normales del navegador.
(function () {
    'use strict';

    // ---------------------------------------------------------------- 1. Rechazar
    var modal = document.getElementById('crModalRechazo');
    if (modal) {
        var texto = modal.querySelector('textarea');
        var saludo = '';

        modal.addEventListener('show.bs.modal', function (e) {
            var boton = e.relatedTarget;
            if (!boton) return;
            modal.querySelector('input[name="p_oid"]').value = boton.getAttribute('data-reserva') || '';
            modal.querySelector('input[name="volver"]').value = boton.getAttribute('data-volver') || '';
            var nombre = (boton.getAttribute('data-pasajero') || '').trim().split(/\s+/)[0];
            saludo = nombre ? 'Hola ' + nombre + ', ' : '';
            texto.value = saludo;
        });
        modal.addEventListener('shown.bs.modal', function () {
            texto.focus();
            texto.setSelectionRange(texto.value.length, texto.value.length);
        });
        // Si solo queda el saludo, se envía vacío (el motivo es opcional)
        modal.querySelector('form').addEventListener('submit', function () {
            if (texto.value.trim() === saludo.trim()) texto.value = '';
        });
        modal.querySelectorAll('.cr-sugerencia').forEach(function (b) {
            b.addEventListener('click', function () {
                texto.value = (saludo + b.getAttribute('data-texto')).slice(0, 300);
                texto.focus();
            });
        });
    }

    // Cierra los desplegables abiertos al pulsar fuera de ellos
    var cerrarTodos = [];
    document.addEventListener('click', function (e) {
        cerrarTodos.forEach(function (c) { c(e.target); });
    });

    // ---------------------------------------------------------------- 2. Desplegable
    document.querySelectorAll('select[data-cr-select]').forEach(function (select) {
        var grupo = select.parentElement;
        var label = grupo.querySelector('label');
        var idLista = select.id + 'Lista';

        var boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'cr-campo';
        boton.id = select.id + 'Boton';
        boton.setAttribute('aria-haspopup', 'listbox');
        boton.setAttribute('aria-expanded', 'false');
        boton.setAttribute('aria-controls', idLista);
        if (label) {
            label.id = label.id || select.id + 'Label';
            label.setAttribute('for', boton.id);
            boton.setAttribute('aria-labelledby', label.id + ' ' + boton.id);
        }
        if (select.getAttribute('aria-describedby')) boton.setAttribute('aria-describedby', select.getAttribute('aria-describedby'));
        boton.innerHTML = '<span class="cr-campo-texto"></span>' + flecha();

        var lista = document.createElement('ul');
        lista.className = 'cr-lista';
        lista.id = idLista;
        lista.setAttribute('role', 'listbox');
        lista.tabIndex = -1;
        lista.hidden = true;
        if (label) lista.setAttribute('aria-labelledby', label.id);

        Array.prototype.forEach.call(select.options, function (op, i) {
            var li = document.createElement('li');
            li.className = 'cr-opcion';
            li.id = idLista + '-' + i;
            li.setAttribute('role', 'option');
            li.textContent = op.textContent;
            li.addEventListener('click', function () { elegir(i); cerrar(true); });
            lista.appendChild(li);
        });

        select.hidden = true;
        select.removeAttribute('id');      // el label apunta ahora al botón
        grupo.insertBefore(boton, select);
        grupo.insertBefore(lista, select);

        var activa = select.selectedIndex;
        function pintar() {
            var op = select.options[select.selectedIndex];
            var span = boton.querySelector('.cr-campo-texto');
            span.textContent = op.textContent;
            span.className = 'cr-campo-texto' + (op.value === '' ? ' cr-campo-vacio' : '');
            Array.prototype.forEach.call(lista.children, function (li, i) {
                li.setAttribute('aria-selected', i === select.selectedIndex ? 'true' : 'false');
                li.classList.toggle('is-activa', i === activa);
            });
            lista.setAttribute('aria-activedescendant', idLista + '-' + activa);
        }
        function elegir(i) { select.selectedIndex = i; activa = i; pintar(); }
        function abrir() {
            lista.hidden = false;
            boton.setAttribute('aria-expanded', 'true');
            activa = select.selectedIndex;
            pintar();
            lista.focus();
        }
        function cerrar(devolverFoco) {
            if (lista.hidden) return;
            lista.hidden = true;
            boton.setAttribute('aria-expanded', 'false');
            if (devolverFoco) boton.focus();
        }

        boton.addEventListener('click', function () { if (lista.hidden) abrir(); else cerrar(true); });
        boton.addEventListener('keydown', function (e) {
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); abrir(); }
        });
        lista.addEventListener('keydown', function (e) {
            var n = select.options.length;
            if (e.key === 'ArrowDown') { e.preventDefault(); activa = Math.min(n - 1, activa + 1); pintar(); }
            else if (e.key === 'ArrowUp') { e.preventDefault(); activa = Math.max(0, activa - 1); pintar(); }
            else if (e.key === 'Home') { e.preventDefault(); activa = 0; pintar(); }
            else if (e.key === 'End') { e.preventDefault(); activa = n - 1; pintar(); }
            else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); elegir(activa); cerrar(true); }
            else if (e.key === 'Escape') { e.preventDefault(); cerrar(true); }
            else if (e.key === 'Tab') { cerrar(false); }
        });
        cerrarTodos.push(function (destino) { if (!grupo.contains(destino)) cerrar(false); });
        pintar();
    });

    // ---------------------------------------------------------------- 3. Calendario
    var MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre'];
    var DIAS = ['L', 'M', 'X', 'J', 'V', 'S', 'D'];
    var DIAS_LARGOS = ['domingo', 'lunes', 'martes', 'miércoles', 'jueves', 'viernes', 'sábado'];

    function dosCifras(n) { return (n < 10 ? '0' : '') + n; }
    function aIso(d) { return d.getFullYear() + '-' + dosCifras(d.getMonth() + 1) + '-' + dosCifras(d.getDate()); }
    function deIso(t) {
        var m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(t || '');
        return m ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
    }
    function mismoDia(a, b) { return a && b && aIso(a) === aIso(b); }

    document.querySelectorAll('input[type="date"][data-cr-fecha]').forEach(function (input) {
        var grupo = input.parentElement;
        var label = grupo.querySelector('label');
        var idCal = input.id + 'Cal';
        var elegida = deIso(input.value);
        var hoy = new Date(); hoy.setHours(0, 0, 0, 0);
        var vista = new Date((elegida || hoy).getFullYear(), (elegida || hoy).getMonth(), 1);
        var foco = elegida || hoy;

        // El valor se sigue enviando con el mismo nombre en un campo oculto (aaaa-mm-dd)
        var oculto = document.createElement('input');
        oculto.type = 'hidden';
        oculto.name = input.name;
        oculto.value = input.value;

        var boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'cr-campo';
        boton.id = input.id;
        boton.setAttribute('aria-haspopup', 'dialog');
        boton.setAttribute('aria-expanded', 'false');
        boton.setAttribute('aria-controls', idCal);
        boton.innerHTML = '<span class="cr-campo-texto"></span>' +
            '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true" focusable="false"><rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M9 3v4M15 3v4"/></svg>';

        var cal = document.createElement('div');
        cal.className = 'cr-cal';
        cal.id = idCal;
        cal.hidden = true;
        cal.setAttribute('role', 'dialog');
        cal.setAttribute('aria-label', 'Elegir fecha: ' + (label ? label.textContent.trim() : ''));

        input.replaceWith(oculto);
        grupo.insertBefore(boton, oculto);
        grupo.insertBefore(cal, oculto);

        function pintarCampo() {
            var span = boton.querySelector('.cr-campo-texto');
            if (elegida) {
                span.textContent = dosCifras(elegida.getDate()) + '/' + dosCifras(elegida.getMonth() + 1) + '/' + elegida.getFullYear();
                span.className = 'cr-campo-texto';
            } else {
                span.textContent = 'dd/mm/aaaa';
                span.className = 'cr-campo-texto cr-campo-vacio';
            }
            oculto.value = elegida ? aIso(elegida) : '';
        }

        function pintarCalendario() {
            var html = '<div class="cr-cal-head">' +
                '<span class="cr-cal-mes" aria-live="polite">' + MESES[vista.getMonth()].charAt(0).toUpperCase() + MESES[vista.getMonth()].slice(1) + ' de ' + vista.getFullYear() + '</span>' +
                '<span><button type="button" class="cr-cal-nav" data-mes="-1" aria-label="Mes anterior">' + flecha(true) + '</button>' +
                '<button type="button" class="cr-cal-nav" data-mes="1" aria-label="Mes siguiente">' + flecha() + '</button></span></div>' +
                '<div class="cr-cal-grid" role="grid">';
            DIAS.forEach(function (d) { html += '<span class="cr-cal-dow" aria-hidden="true">' + d + '</span>'; });

            var primero = (vista.getDay() + 6) % 7;     // lunes = 0
            var diasMes = new Date(vista.getFullYear(), vista.getMonth() + 1, 0).getDate();
            for (var i = 0; i < primero; i++) html += '<span></span>';
            for (var dia = 1; dia <= diasMes; dia++) {
                var f = new Date(vista.getFullYear(), vista.getMonth(), dia);
                var clases = 'cr-dia' + (mismoDia(f, hoy) ? ' is-hoy' : '');
                html += '<button type="button" class="' + clases + '" data-fecha="' + aIso(f) + '"' +
                    ' tabindex="' + (mismoDia(f, foco) ? '0' : '-1') + '"' +
                    ' aria-pressed="' + (mismoDia(f, elegida) ? 'true' : 'false') + '"' +
                    ' aria-label="' + DIAS_LARGOS[f.getDay()] + ' ' + dia + ' de ' + MESES[f.getMonth()] + ' de ' + f.getFullYear() + '">' + dia + '</button>';
            }
            html += '</div><div class="cr-cal-pie">' +
                '<button type="button" class="cr-btn cr-btn--plum" data-accion="borrar">Borrar</button>' +
                '<button type="button" class="cr-btn cr-btn--plum" data-accion="hoy">Hoy</button></div>';
            cal.innerHTML = html;
        }

        function enfocarDia() {
            var b = cal.querySelector('[data-fecha="' + aIso(foco) + '"]');
            if (b) b.focus();
        }
        function moverFoco(dias) {
            foco = new Date(foco.getFullYear(), foco.getMonth(), foco.getDate() + dias);
            if (foco.getMonth() !== vista.getMonth() || foco.getFullYear() !== vista.getFullYear()) {
                vista = new Date(foco.getFullYear(), foco.getMonth(), 1);
            }
            pintarCalendario();
            enfocarDia();
        }
        function abrir() {
            foco = elegida || hoy;
            vista = new Date(foco.getFullYear(), foco.getMonth(), 1);
            pintarCalendario();
            cal.hidden = false;
            boton.setAttribute('aria-expanded', 'true');
            enfocarDia();
        }
        function cerrar(devolverFoco) {
            if (cal.hidden) return;
            cal.hidden = true;
            boton.setAttribute('aria-expanded', 'false');
            if (devolverFoco) boton.focus();
        }
        function elegir(f) { elegida = f; pintarCampo(); cerrar(true); }

        boton.addEventListener('click', function () { if (cal.hidden) abrir(); else cerrar(true); });
        cal.addEventListener('click', function (e) {
            var b = e.target.closest('button');
            if (!b) return;
            if (b.hasAttribute('data-fecha')) elegir(deIso(b.getAttribute('data-fecha')));
            else if (b.getAttribute('data-accion') === 'borrar') elegir(null);
            else if (b.getAttribute('data-accion') === 'hoy') elegir(new Date(hoy));
            else if (b.hasAttribute('data-mes')) {
                vista = new Date(vista.getFullYear(), vista.getMonth() + (+b.getAttribute('data-mes')), 1);
                foco = new Date(vista);
                pintarCalendario();
                cal.querySelector('[data-mes="' + b.getAttribute('data-mes') + '"]').focus();
            }
        });
        cal.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') { e.preventDefault(); cerrar(true); return; }
            if (!e.target.hasAttribute('data-fecha')) return;
            var pasos = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }[e.key];
            if (pasos) { e.preventDefault(); moverFoco(pasos); }
        });
        cerrarTodos.push(function (destino) { if (!grupo.contains(destino)) cerrar(false); });
        pintarCampo();
    });

    function flecha(arriba) {
        return '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><path d="' +
            (arriba ? 'm6 15 6-6 6 6' : 'm6 9 6 6 6-6') + '"/></svg>';
    }

    // ---------------------------------------------------------------- 4. Mapa del detalle
    var divMapa = document.getElementById('crMapa');
    if (divMapa && typeof L !== 'undefined') {      // sin conexión a internet no se carga Leaflet
        var leer = function (attr) {
            var p = (divMapa.getAttribute(attr) || '').split(',').map(Number);
            return p.length === 2 && !isNaN(p[0]) && !isNaN(p[1]) && (p[0] !== 0 || p[1] !== 0) ? p : null;
        };
        var origen = leer('data-origen');
        var destino = leer('data-destino');
        var salida = new Date(divMapa.getAttribute('data-salida'));

        var mapa = L.map(divMapa, { zoomControl: false, attributionControl: true });
        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 18, attribution: '&copy; OpenStreetMap'
        }).addTo(mapa);

        var pin = L.divIcon({
            className: '', iconSize: [34, 34], iconAnchor: [17, 17],
            html: '<span class="cr-pin"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M12 21s-6-5.3-6-11a6 6 0 1 1 12 0c0 5.7-6 11-6 11z"/><circle cx="12" cy="10" r="2.2"/></svg></span>'
        });

        var mostrarTiempo = function (minutos, aproximado) {
            var texto = minutos >= 60 ? Math.floor(minutos / 60) + ' h ' + (minutos % 60) + ' min' : minutos + ' min';
            document.getElementById('crDuracion').textContent = (aproximado ? '≈ ' : '') + texto;
            if (!isNaN(salida)) {
                var llegada = new Date(salida.getTime() + minutos * 60000);
                document.getElementById('crLlegada').textContent = dosCifras(llegada.getHours()) + ':' + dosCifras(llegada.getMinutes());
            }
        };

        if (origen && destino) {
            L.marker(origen, { icon: pin, title: 'Salida' }).addTo(mapa);
            L.marker(destino, { icon: pin, title: 'Llegada' }).addTo(mapa);
            mapa.fitBounds(L.latLngBounds([origen, destino]), { padding: [40, 40] });

            // Ruta por carretera (OSRM); si no responde, línea recta discontinua y tiempo aproximado
            fetch('https://router.project-osrm.org/route/v1/driving/' + origen[1] + ',' + origen[0] + ';' + destino[1] + ',' + destino[0] + '?overview=full&geometries=geojson')
                .then(function (r) { return r.json(); })
                .then(function (j) {
                    if (!j.routes || !j.routes.length) throw new Error('sin ruta');
                    var puntos = j.routes[0].geometry.coordinates.map(function (c) { return [c[1], c[0]]; });
                    L.polyline(puntos, { color: '#3d2138', weight: 4, dashArray: '10 8' }).addTo(mapa);
                    mostrarTiempo(Math.round(j.routes[0].duration / 60), false);
                })
                .catch(function () {
                    L.polyline([origen, destino], { color: '#3d2138', weight: 4, dashArray: '10 8' }).addTo(mapa);
                    // Distancia en línea recta x 1,25 a 80 km/h de media
                    var km = mapa.distance(origen, destino) / 1000 * 1.25;
                    mostrarTiempo(Math.max(1, Math.round(km / 80 * 60)), true);
                });
        } else {
            mapa.setView([40.4, -3.7], 5);
        }
    }
})();
