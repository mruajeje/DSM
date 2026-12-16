// CarGo · pantalla "Viajes": lista de resultados + mapa enlazados.
// - De normal solo se ven los puntos de salida (los que caen en el mismo sitio se juntan con un número).
// - Al pasar por una tarjeta, o al pulsarla / pulsar el punto, se dibuja la ruta por carretera
//   (OSRM) hasta el destino. Si OSRM no responde, se dibuja una línea discontinua de respaldo.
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

    // ---------- Datos de cada viaje ----------
    var coords = {};         // id -> { o: [lat,lon], d: [lat,lon] }
    var puntos = [];         // puntos de salida (para encuadrar)
    var lugares = {};        // "lat,lon" -> { pos, viajes: [] }

    function clave(p) { return p[0].toFixed(3) + ',' + p[1].toFixed(3); }

    function anyadirSalida(p, v) {
        var k = clave(p);
        if (!lugares[k]) lugares[k] = { pos: p, viajes: [] };
        lugares[k].viajes.push(v);
    }

    function iconoSalida(n) {
        var html = '<span class="cg-dot cg-dot--o">O</span>' + (n > 1 ? '<span class="cg-dot-count">' + n + '</span>' : '');
        return L.divIcon({ html: html, className: 'cg-map-marker', iconSize: [30, 30], iconAnchor: [15, 15] });
    }
    var ICONO_DESTINO = L.divIcon({ html: '<span class="cg-dot cg-dot--d">D</span>', className: 'cg-map-marker', iconSize: [30, 30], iconAnchor: [15, 15] });

    function escapar(t) { var d = document.createElement('div'); d.textContent = t == null ? '' : String(t); return d.innerHTML; }

    function popupLugar(lugar) {
        return '<div class="cg-popup"><strong>Salen de aquí (' + lugar.viajes.length + ')</strong><ul>' +
            lugar.viajes.map(function (v) {
                return '<li><a href="/Viaje/Details/' + v.id + '">' + escapar(v.origen) + ' → ' + escapar(v.destino) + '</a>' +
                    '<span>' + escapar(v.fecha) + ' · ' + escapar(v.precio) + ' · ' + v.plazas + ' plazas</span>' +
                    '<button type="button" class="cg-popup-ruta" data-ruta="' + v.id + '">Ver recorrido</button></li>';
            }).join('') + '</ul></div>';
    }

    function encuadrar() {
        if (puntos.length) mapa.fitBounds(L.latLngBounds(puntos), { padding: [40, 40], maxZoom: 11 });
    }

    // ---------- Ruta por carretera (se pide una vez por viaje y se guarda) ----------
    var rutasCache = {};     // id -> Promise<[[lat,lon],...] | null>
    function pedirRuta(id) {
        if (rutasCache[id]) return rutasCache[id];
        var c = coords[id];
        var url = 'https://router.project-osrm.org/route/v1/driving/' +
            c.o[1] + ',' + c.o[0] + ';' + c.d[1] + ',' + c.d[0] + '?overview=full&geometries=geojson';
        rutasCache[id] = fetch(url)
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (j) {
                if (j && j.routes && j.routes.length) {
                    return j.routes[0].geometry.coordinates.map(function (p) { return [p[1], p[0]]; });
                }
                return null;
            })
            .catch(function () { return null; });
        return rutasCache[id];
    }

    var capaRuta = L.layerGroup().addTo(mapa);
    var mostrado = null;     // id del viaje cuya ruta se ve
    var fijado = null;       // id que el usuario ha pulsado (no se quita al sacar el ratón)

    function marcarTarjeta(id) {
        document.querySelectorAll('.cg-result').forEach(function (li) {
            li.classList.toggle('is-active', id != null && li.dataset.viaje === String(id));
        });
    }

    function mostrarRuta(id, encuadrarRuta) {
        id = id == null ? null : String(id);
        marcarTarjeta(id);
        if (id === mostrado && !encuadrarRuta) return;
        mostrado = id;
        capaRuta.clearLayers();
        if (id == null || !coords[id]) return;
        var c = coords[id];
        L.marker(c.d, { icon: ICONO_DESTINO, title: 'Destino', interactive: false }).addTo(capaRuta);
        // Mientras llega la ruta, una línea muy suave para que se vea a dónde va
        var provisional = L.polyline([c.o, c.d], { color: '#4A2C43', weight: 2, opacity: .25, dashArray: '4 6' }).addTo(capaRuta);
        pedirRuta(id).then(function (camino) {
            if (mostrado !== id) return;           // el usuario ya ha pasado a otro viaje
            capaRuta.removeLayer(provisional);
            var linea = camino
                ? [L.polyline(camino, { color: '#ffffff', weight: 8, opacity: .9 }), L.polyline(camino, { color: '#4A2C43', weight: 4.5, opacity: .95 })]
                : [L.polyline([c.o, c.d], { color: '#4A2C43', weight: 3, opacity: .8, dashArray: '8 8' })];
            linea.forEach(function (l) { l.addTo(capaRuta); });
            if (encuadrarRuta) mapa.fitBounds(L.latLngBounds(camino || [c.o, c.d]), { padding: [60, 60], maxZoom: 12 });
        });
    }

    function fijar(id, encuadrarRuta) {
        fijado = id == null ? null : String(id);
        mostrarRuta(fijado, encuadrarRuta);
        if (fijado) {
            var li = document.querySelector('.cg-result[data-viaje="' + fijado + '"]');
            if (li) li.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        }
    }

    // ---------- Cargar los viajes en el mapa ----------
    async function cargar() {
        for (var i = 0; i < viajes.length; i++) {
            var v = viajes[i];
            var o = (v.oLat || v.oLon) ? [v.oLat, v.oLon] : await geocodificar(v.origen);
            var d = (v.dLat || v.dLon) ? [v.dLat, v.dLon] : await geocodificar(v.destino);
            if (o) { anyadirSalida(o, v); puntos.push(o); }
            if (o && d) coords[String(v.id)] = { o: o, d: d };
        }
        Object.keys(lugares).forEach(function (k) {
            var lugar = lugares[k];
            var m = L.marker(lugar.pos, { icon: iconoSalida(lugar.viajes.length), title: 'Salida de ' + lugar.viajes.length + ' viaje(s)' })
                .addTo(mapa)
                .bindPopup(popupLugar(lugar));
            // Si de ese punto sale un único viaje, al pulsarlo ya se ve su recorrido
            if (lugar.viajes.length === 1) m.on('click', function () { fijar(lugar.viajes[0].id, false); });
        });
        encuadrar();
        if (fijado != null) mostrarRuta(fijado, false);
    }
    cargar();

    // Botón "Ver recorrido" dentro del globo de un punto con varios viajes
    mapa.getContainer().addEventListener('click', function (e) {
        var b = e.target.closest && e.target.closest('[data-ruta]');
        if (b) { mapa.closePopup(); fijar(b.dataset.ruta, true); }
    });

    // ---------- Enlazar tarjetas y mapa ----------
    document.querySelectorAll('.cg-result').forEach(function (li) {
        var id = li.dataset.viaje;
        li.addEventListener('mouseenter', function () { mostrarRuta(id, false); });
        li.addEventListener('focusin', function () { mostrarRuta(id, false); });
        li.addEventListener('click', function (e) {
            if (e.target.closest('a, button, form')) return;   // los enlaces siguen funcionando
            fijar(id, true);
        });
    });
    var lista = document.querySelector('.cg-result-list');
    if (lista) lista.addEventListener('mouseleave', function () { mostrarRuta(fijado, false); });

    document.querySelectorAll('[data-ver-mapa]').forEach(function (b) {
        b.addEventListener('click', function () {
            var id = b.dataset.verMapa;
            if (window.matchMedia('(max-width: 991.98px)').matches) cambiarVista('mapa');
            setTimeout(function () { fijar(id, true); }, 80);
        });
    });
})();
