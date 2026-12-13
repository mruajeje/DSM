// CarGo · "Crea / Modifica tu viaje": mapa con la ruta entre salida y destino.
// - Al escribir la ciudad/dirección se busca el lugar (Nominatim, OpenStreetMap).
// - Al pulsar en el mapa se coloca la salida o el destino y se rellena la ciudad.
// - La ruta se pide a OSRM; si no responde, se dibuja una línea recta discontinua.
(function () {
    var form = document.querySelector('.cg-trip-form');
    if (!form || typeof L === 'undefined') return;

    var sep = form.dataset.decimal || ',';
    var info = document.getElementById('cgRutaInfo');
    var campo = function (sel) { return form.querySelector(sel); };

    // ---------- Coordenadas en los campos ocultos (con el separador decimal de la cultura) ----------
    function leer(tipo) {
        var lat = parseFloat((campo('[data-coord="' + tipo + '-lat"]').value || '0').replace(sep, '.'));
        var lon = parseFloat((campo('[data-coord="' + tipo + '-lon"]').value || '0').replace(sep, '.'));
        return (lat || lon) ? [lat, lon] : null;
    }
    function escribir(tipo, p) {
        campo('[data-coord="' + tipo + '-lat"]').value = String(+p[0].toFixed(6)).replace('.', sep);
        campo('[data-coord="' + tipo + '-lon"]').value = String(+p[1].toFixed(6)).replace('.', sep);
    }

    // ---------- Mapa ----------
    var mapa = L.map('cgMapaViaje', { zoomControl: true }).setView([38.35, -0.48], 7);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19, attribution: '&copy; OpenStreetMap'
    }).addTo(mapa);
    setTimeout(function () { mapa.invalidateSize(); }, 150);

    function icono(letra, clase) {
        return L.divIcon({ html: '<span class="cg-dot ' + clase + '">' + letra + '</span>', className: '', iconSize: [30, 30], iconAnchor: [15, 15] });
    }
    var marcadores = { origen: null, destino: null };
    var ruta = null;
    var modo = 'origen';

    function colocar(tipo, p) {
        escribir(tipo, p);
        if (marcadores[tipo]) {
            marcadores[tipo].setLatLng(p);
        } else {
            marcadores[tipo] = L.marker(p, {
                icon: icono(tipo === 'origen' ? 'O' : 'D', tipo === 'origen' ? 'cg-dot--o' : 'cg-dot--d'),
                draggable: true,
                title: tipo === 'origen' ? 'Salida' : 'Destino'
            }).addTo(mapa);
            // Arrastrar el marcador también actualiza el lugar
            marcadores[tipo].on('dragend', function (e) {
                var ll = e.target.getLatLng();
                colocar(tipo, [ll.lat, ll.lng]);
                rellenarDesdeMapa(tipo, [ll.lat, ll.lng]);
            });
        }
        dibujarRuta();
    }

    function encuadrar() {
        var puntos = ['origen', 'destino'].map(leer).filter(Boolean);
        if (puntos.length === 2) mapa.fitBounds(L.latLngBounds(puntos), { padding: [40, 40] });
        else if (puntos.length === 1) mapa.setView(puntos[0], 12);
    }

    function lineaRecta(o, d) {
        ruta = L.polyline([o, d], { color: '#3d2138', weight: 4, opacity: .7, dashArray: '8 8' }).addTo(mapa);
    }

    var peticionRuta = 0;
    function dibujarRuta() {
        var o = leer('origen'), d = leer('destino');
        if (ruta) { mapa.removeLayer(ruta); ruta = null; }
        if (!o || !d) { encuadrar(); return; }
        encuadrar();
        var miPeticion = ++peticionRuta;
        var url = 'https://router.project-osrm.org/route/v1/driving/' + o[1] + ',' + o[0] + ';' + d[1] + ',' + d[0] + '?overview=full&geometries=geojson';
        fetch(url).then(function (r) { return r.json(); }).then(function (j) {
            if (miPeticion !== peticionRuta) return;
            if (!j.routes || !j.routes.length) throw new Error('sin ruta');
            var r0 = j.routes[0];
            var puntos = r0.geometry.coordinates.map(function (c) { return [c[1], c[0]]; });
            ruta = L.polyline(puntos, { color: '#3a7bd5', weight: 5, opacity: .9 }).addTo(mapa);
            var km = Math.round(r0.distance / 1000);
            var min = Math.round(r0.duration / 60);
            var tiempo = min >= 60 ? Math.floor(min / 60) + ' h ' + (min % 60) + ' min' : min + ' min';
            info.textContent = 'Ruta aproximada: ' + km + ' km · ' + tiempo + ' en coche.';
        }).catch(function () {
            if (miPeticion !== peticionRuta) return;
            lineaRecta(o, d);
            var km = Math.round(mapa.distance(o, d) / 1000);
            info.textContent = 'Distancia en línea recta: ' + km + ' km.';
        });
    }

    // ---------- Buscar un lugar escrito ----------
    function buscar(tipo) {
        var ciudad = campo('#' + (tipo === 'origen' ? 'Origen' : 'Destino') + 'Ciudad').value.trim();
        var direccion = campo('#' + (tipo === 'origen' ? 'Origen' : 'Destino') + 'Direccion').value.trim();
        if (!ciudad) return;
        var texto = (direccion ? direccion + ', ' : '') + ciudad + ', España';
        info.textContent = 'Buscando ' + (tipo === 'origen' ? 'la salida' : 'el destino') + '...';
        fetch('https://nominatim.openstreetmap.org/search?format=json&limit=1&accept-language=es&q=' + encodeURIComponent(texto))
            .then(function (r) { return r.json(); })
            .then(function (datos) {
                // Si la dirección no se encuentra, se prueba solo con la ciudad
                if ((!datos || !datos.length) && direccion) {
                    return fetch('https://nominatim.openstreetmap.org/search?format=json&limit=1&accept-language=es&q=' + encodeURIComponent(ciudad + ', España')).then(function (r) { return r.json(); });
                }
                return datos;
            })
            .then(function (datos) {
                if (!datos || !datos.length) { info.textContent = 'No encuentro "' + ciudad + '". Prueba a pulsar el lugar en el mapa.'; return; }
                colocar(tipo, [parseFloat(datos[0].lat), parseFloat(datos[0].lon)]);
                if (!leer(tipo === 'origen' ? 'destino' : 'origen')) info.textContent = 'Ahora indica ' + (tipo === 'origen' ? 'el destino.' : 'la salida.');
            })
            .catch(function () { info.textContent = 'No se ha podido buscar el lugar. Pulsa en el mapa para marcarlo.'; });
    }

    // ---------- Pulsar en el mapa: coloca el punto y rellena ciudad y dirección ----------
    function rellenarDesdeMapa(tipo, p) {
        fetch('https://nominatim.openstreetmap.org/reverse?format=json&zoom=18&accept-language=es&lat=' + p[0] + '&lon=' + p[1])
            .then(function (r) { return r.json(); })
            .then(function (d) {
                if (!d || !d.address) return;
                var a = d.address;
                var ciudad = a.city || a.town || a.village || a.municipality || a.county || '';
                var calle = [a.road, a.house_number].filter(Boolean).join(' ') || a.suburb || d.name || '';
                var pre = tipo === 'origen' ? 'Origen' : 'Destino';
                if (ciudad) campo('#' + pre + 'Ciudad').value = ciudad;
                if (calle) campo('#' + pre + 'Direccion').value = calle;
            }).catch(function () { });
    }

    mapa.on('click', function (e) {
        var p = [e.latlng.lat, e.latlng.lng];
        colocar(modo, p);
        rellenarDesdeMapa(modo, p);
        // Después de marcar la salida, el siguiente clic marca el destino
        if (modo === 'origen' && !leer('destino')) cambiarModo('destino');
    });

    function cambiarModo(nuevo) {
        modo = nuevo;
        form.querySelectorAll('.cg-mode').forEach(function (b) {
            var activo = b.dataset.modo === nuevo;
            b.classList.toggle('is-active', activo);
            b.setAttribute('aria-pressed', activo ? 'true' : 'false');
        });
    }
    form.querySelectorAll('.cg-mode').forEach(function (b) {
        b.addEventListener('click', function () { cambiarModo(b.dataset.modo); });
    });

    // Buscar al pulsar la lupa, al salir del campo o al pulsar Enter
    form.querySelectorAll('[data-buscar-btn]').forEach(function (b) {
        b.addEventListener('click', function () { buscar(b.dataset.buscarBtn); });
    });
    form.querySelectorAll('[data-buscar]').forEach(function (input) {
        input.addEventListener('change', function () { buscar(input.dataset.buscar); });
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') { e.preventDefault(); buscar(input.dataset.buscar); }
        });
    });

    // ---------- Al abrir (Modificar): pintar lo que ya hay ----------
    ['origen', 'destino'].forEach(function (tipo) {
        var p = leer(tipo);
        if (p) colocar(tipo, p);
        else if (campo('#' + (tipo === 'origen' ? 'Origen' : 'Destino') + 'Ciudad').value.trim()) buscar(tipo);
    });
    if (leer('origen') && !leer('destino')) cambiarModo('destino');
})();
