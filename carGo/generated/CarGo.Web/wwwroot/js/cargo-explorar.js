// CarGo · pantalla "Viajes": lista de resultados + mapa enlazados.
// - Los puntos que caen en el mismo sitio se juntan en un solo marcador con un número.
// - Al pasar por una tarjeta (o pulsar "Ver en el mapa") se resalta su ruta y se atenúan las demás.
// - En móvil, el selector Lista / Mapa cambia lo que se ve.
(function () {
    var viajes = window.cargoViajes || [];
    var explorar = document.querySelector('.cg-explore');
    if (!explorar) return;

    // ---------- Intercambiar origen y destino ----------
    var swap = document.getElementById('cgSwap');
    if (swap) swap.addEventListener('click', function () {
        var o = document.getElementById('Origen'), d = document.getElementById('Destino');
        var t = o.value; o.value = d.value; d.value = t;
    });

    // ---------- Selector Lista / Mapa (móvil) ----------
    var botonesVista = document.querySelectorAll('.cg-view-toggle button');
    function cambiarVista(vista) {
        explorar.dataset.vistaActual = vista;
        botonesVista.forEach(function (b) {
            var activo = b.dataset.vista === vista;
            b.classList.toggle('is-active', activo);
            b.setAttribute('aria-pressed', activo ? 'true' : 'false');
        });
        if (vista === 'mapa' && mapa) setTimeout(function () { mapa.invalidateSize(); encuadrar(); }, 50);
    }
    botonesVista.forEach(function (b) { b.addEventListener('click', function () { cambiarVista(b.dataset.vista); }); });

    if (typeof L === 'undefined') return;

    // ---------- Mapa ----------
    var mapa = L.map('cgMapaExplorar', { zoomControl: true }).setView([39.5, -2.5], 6);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19, attribution: '&copy; OpenStreetMap'
    }).addTo(mapa);
    setTimeout(function () { mapa.invalidateSize(); }, 150);

    // Coordenadas de ciudades sin latitud/longitud (se guardan para no repetir la búsqueda)
    var cache = {};
    try { cache = JSON.parse(localStorage.getItem('cargoGeo') || '{}'); } catch (e) { cache = {}; }
    function guardarCache() { try { localStorage.setItem('cargoGeo', JSON.stringify(cache)); } catch (e) { } }

    function esperar(ms) { return new Promise(function (r) { setTimeout(r, ms); }); }
    async function geocodificar(ciudad) {
        if (!ciudad) return null;
        var clave = ciudad.trim().toLowerCase();
        if (cache[clave]) return cache[clave];
        try {
            var r = await fetch('https://nominatim.openstreetmap.org/search?format=json&limit=1&accept-language=es&q=' + encodeURIComponent(ciudad + ', España'));
            var d = await r.json();
            await esperar(1000); // Nominatim pide como máximo una petición por segundo
            if (d && d.length) { cache[clave] = [parseFloat(d[0].lat), parseFloat(d[0].lon)]; guardarCache(); return cache[clave]; }
        } catch (e) { }
        return null;
    }

    // ---------- Capas de cada viaje ----------
    var rutas = {};          // id -> polilínea
    var puntos = [];         // todos los puntos (para encuadrar)
    var lugares = {};        // "lat,lon" -> { pos, tipo, viajes: [] }

    function clave(p) { return p[0].toFixed(3) + ',' + p[1].toFixed(3); }

    function anyadirLugar(p, tipo, v) {
        var k = clave(p) + '|' + tipo;
        if (!lugares[k]) lugares[k] = { pos: p, tipo: tipo, viajes: [] };
        lugares[k].viajes.push(v);
    }

    function iconoLugar(lugar) {
        var n = lugar.viajes.length;
        var letra = lugar.tipo === 'o' ? 'O' : 'D';
        var html = '<span class="cg-dot ' + (lugar.tipo === 'o' ? 'cg-dot--o' : 'cg-dot--d') + '">' + letra + '</span>'
            + (n > 1 ? '<span class="cg-dot-count">' + n + '</span>' : '');
        return L.divIcon({ html: html, className: 'cg-map-marker', iconSize: [30, 30], iconAnchor: [15, 15] });
    }

    function escapar(t) { var d = document.createElement('div'); d.textContent = t == null ? '' : String(t); return d.innerHTML; }

    function popupLugar(lugar) {
        var titulo = lugar.tipo === 'o' ? 'Salen de aquí' : 'Llegan aquí';
        return '<div class="cg-popup"><strong>' + titulo + ' (' + lugar.viajes.length + ')</strong><ul>' +
            lugar.viajes.map(function (v) {
                return '<li><a href="/Viaje/Details/' + v.id + '">' + escapar(v.origen) + ' → ' + escapar(v.destino) + '</a>' +
                    '<span>' + escapar(v.fecha) + ' · ' + escapar(v.precio) + ' · ' + v.plazas + ' plazas</span></li>';
            }).join('') + '</ul></div>';
    }

    var ESTILO_NORMAL = { color: '#3d2138', weight: 3, opacity: .55, dashArray: '6 6' };
    var ESTILO_TENUE = { color: '#3d2138', weight: 2, opacity: .12, dashArray: '6 6' };
    var ESTILO_ACTIVO = { color: '#3a7bd5', weight: 6, opacity: .95, dashArray: null };

    var activo = null;
    function resaltar(id) {
        activo = id;
        Object.keys(rutas).forEach(function (k) {
            var r = rutas[k];
            if (id == null) r.setStyle(ESTILO_NORMAL);
            else if (String(k) === String(id)) { r.setStyle(ESTILO_ACTIVO); r.bringToFront(); }
            else r.setStyle(ESTILO_TENUE);
        });
        document.querySelectorAll('.cg-result').forEach(function (li) {
            li.classList.toggle('is-active', id != null && li.dataset.viaje === String(id));
        });
    }

    function encuadrar() {
        if (puntos.length) mapa.fitBounds(L.latLngBounds(puntos), { padding: [40, 40], maxZoom: 11 });
    }

    function enfocar(id) {
        var r = rutas[id];
        if (!r) return;
        resaltar(id);
        mapa.fitBounds(r.getBounds(), { padding: [60, 60], maxZoom: 12 });
    }

    // ---------- Cargar los viajes en el mapa ----------
    async function cargar() {
        for (var i = 0; i < viajes.length; i++) {
            var v = viajes[i];
            var o = (v.oLat || v.oLon) ? [v.oLat, v.oLon] : await geocodificar(v.origen);
            var d = (v.dLat || v.dLon) ? [v.dLat, v.dLon] : await geocodificar(v.destino);
            if (o) { anyadirLugar(o, 'o', v); puntos.push(o); }
            if (d) { anyadirLugar(d, 'd', v); puntos.push(d); }
            if (o && d) {
                rutas[v.id] = L.polyline([o, d], ESTILO_NORMAL).addTo(mapa);
                (function (id) {
                    rutas[id].on('click', function () {
                        resaltar(id);
                        var li = document.querySelector('.cg-result[data-viaje="' + id + '"]');
                        if (li) { li.scrollIntoView({ behavior: 'smooth', block: 'nearest' }); }
                    });
                })(v.id);
            }
        }
        Object.keys(lugares).forEach(function (k) {
            var lugar = lugares[k];
            L.marker(lugar.pos, { icon: iconoLugar(lugar), title: (lugar.tipo === 'o' ? 'Origen' : 'Destino') + ' de ' + lugar.viajes.length + ' viaje(s)' })
                .addTo(mapa)
                .bindPopup(popupLugar(lugar));
        });
        encuadrar();
        if (activo != null) resaltar(activo);
    }
    cargar();

    // ---------- Enlazar tarjetas y mapa ----------
    document.querySelectorAll('.cg-result').forEach(function (li) {
        var id = li.dataset.viaje;
        li.addEventListener('mouseenter', function () { resaltar(id); });
        li.addEventListener('focusin', function () { resaltar(id); });
    });
    var lista = document.querySelector('.cg-result-list');
    if (lista) lista.addEventListener('mouseleave', function () { resaltar(null); });

    document.querySelectorAll('[data-ver-mapa]').forEach(function (b) {
        b.addEventListener('click', function () {
            var id = b.dataset.verMapa;
            if (window.matchMedia('(max-width: 991.98px)').matches) cambiarVista('mapa');
            setTimeout(function () { enfocar(id); }, 80);
        });
    });
})();
