// CarGo · formulario de vehículo: botones ▲▼, vista previa de la foto y color del coche dibujado.
(function () {
    // Botones ▲▼ de plazas y maletas
    document.querySelectorAll('.cg-step').forEach(function (boton) {
        boton.addEventListener('click', function () {
            var input = document.getElementById(boton.dataset.target);
            if (!input) return;
            var min = Number(input.min || 0), max = Number(input.max || 99);
            var valor = Number(input.value || 0) + Number(boton.dataset.step);
            input.value = Math.min(max, Math.max(min, valor));
            input.dispatchEvent(new Event('change', { bubbles: true }));
        });
    });

    // Vista previa de la foto elegida
    var foto = document.getElementById('cgFoto');
    if (foto) {
        foto.addEventListener('change', function () {
            var img = document.getElementById('cgFotoPreview');
            var coche = document.getElementById('cgCochePreview');
            if (!foto.files || !foto.files[0] || !img) return;
            var lector = new FileReader();
            lector.onload = function (e) {
                img.src = e.target.result;
                img.classList.remove('d-none');
                if (coche) coche.classList.add('d-none');
            };
            lector.readAsDataURL(foto.files[0]);
        });
    }

    // El coche dibujado cambia de color mientras se escribe (mismos colores que _CocheCenital)
    var colores = [
        ['negr', '#2b2b2b'], ['gris', '#8d939a'], ['grafito', '#8d939a'], ['plat', '#c9ccd1'],
        ['azul', '#3a6fd8'], ['roj', '#c8322f'], ['granate', '#c8322f'], ['verde', '#3f8f4f'],
        ['amarill', '#e9c23c'], ['naranj', '#e5802f'], ['marr', '#7a5232'], ['beig', '#d9c7a3'],
        ['morad', '#6b3a7a'], ['lila', '#6b3a7a'], ['rosa', '#e48fb0']
    ];
    function colorHex(nombre) {
        var c = (nombre || '').trim().toLowerCase();
        if (/^#([0-9a-f]{3}|[0-9a-f]{6})$/.test(c)) return c;
        for (var i = 0; i < colores.length; i++) {
            if (c.indexOf(colores[i][0]) !== -1) return colores[i][1];
        }
        return '#f4f5f7';
    }
    var color = document.getElementById('Color');
    if (color) {
        color.addEventListener('input', function () {
            document.querySelectorAll('#cgCochePreview [data-car-body]').forEach(function (parte) {
                parte.setAttribute('fill', colorHex(color.value));
            });
        });
    }
})();
