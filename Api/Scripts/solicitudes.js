document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("formSolicitud");
    const mensaje = document.getElementById("mensaje");
    const tablaSolicitudes = document.getElementById("tablaSolicitudes");
    const fechaSolicitud = document.getElementById("fechaSolicitud");

    const api = (typeof apiUrl !== 'undefined' && apiUrl) ? apiUrl : window.location.origin + '/api/solicitudes';
    const esAdmin = (typeof userRol !== 'undefined') && (userRol === 'Administrador' || userRol === 'Soporte');

    // Función para setear la fecha del día actual por defecto
    function establecerFechaHoy() {
        if (fechaSolicitud) {
            fechaSolicitud.value = new Date().toISOString().split("T")[0];
        }
    }
    establecerFechaHoy();

    cargarSolicitudes();

    // ── Enviar nueva solicitud ──────────────────────────────
    form.addEventListener("submit", async function (event) {
        event.preventDefault();

        const correoValor = document.getElementById("correo").value.trim();

        // ── NUEVA VALIDACIÓN: Restricción de correo institucional Santo Tomás ──
        const regexSantoTomas = /^[a-zA-Z0-9._%+-]+@alumnos\.santotomas\.cl$/i;

        if (!regexSantoTomas.test(correoValor)) {
            mostrarMensaje("Acceso denegado. El correo ingresado debe ser institucional (@alumnos.santotomas.cl).", "error");
            document.getElementById("correo").focus();
            return; // Bloquea el envío a la API
        }
        // ───────────────────────────────────────────────────────────────────────

        const solicitud = {
            NombreCompleto: document.getElementById("nombreCompleto").value.trim(),
            Correo: correoValor,
            AreaSolicitante: document.getElementById("areaSolicitante").value,
            TipoProblema: document.getElementById("tipoProblema").value,
            Descripcion: document.getElementById("descripcion").value.trim(),
            Prioridad: document.getElementById("prioridad").value,
            FechaSolicitud: fechaSolicitud.value
        };

        if (solicitud.Descripcion.length < 10) {
            mostrarMensaje("La descripción debe tener al menos 10 caracteres.", "error");
            return;
        }

        try {
            const respuesta = await fetch(api, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(solicitud)
            });

            if (!respuesta.ok) {
                const errorTexto = await respuesta.text();
                console.error("Error API:", errorTexto);
                mostrarMensaje("No se pudo registrar la solicitud. Revisa la consola.", "error");
                return;
            }

            mostrarMensaje("Solicitud registrada correctamente.", "exito");
            form.reset();
            establecerFechaHoy(); // Repone la fecha de hoy inmediatamente tras limpiar
            cargarSolicitudes();

        } catch (error) {
            console.error("Error de conexión:", error);
            mostrarMensaje("Error de conexión con la API: " + error.message, "error");
        }
    });

    // ── Cargar historial ────────────────────────────────────
    async function cargarSolicitudes() {
        try {
            const respuesta = await fetch(api);

            if (!respuesta.ok) {
                console.error("Error al cargar:", respuesta.status);
                return;
            }

            const datos = await respuesta.json();
            tablaSolicitudes.innerHTML = "";

            if (!datos || datos.length === 0) {
                tablaSolicitudes.innerHTML = '<tr><td colspan="8" style="text-align: center; padding: 1.5rem;">No hay solicitudes registradas.</td></tr>';
                return;
            }

            datos.forEach(function (s) {
                const badgePrioridad = { "Alta": "badge-alta", "Media": "badge-media", "Baja": "badge-baja" }[s.Prioridad] || "";
                const badgeEstado = { "Pendiente": "badge-pendiente", "En proceso": "badge-proceso", "Resuelto": "badge-resuelto" }[s.Estado] || "";

                const descCorta = s.Descripcion.length > 60
                    ? s.Descripcion.substring(0, 60) + '...'
                    : s.Descripcion;

                // Estructura segura usando data-attributes para evitar inyecciones globales
                const botonesAccion = esAdmin ? `
                    <button class="btn-tabla btn-proceso" data-id="${s.Id}" data-accion="proceso">En proceso</button>
                    <button class="btn-tabla btn-resolver" data-id="${s.Id}" data-accion="resolver">Resuelto</button>
                    <button class="btn-tabla btn-eliminar" data-id="${s.Id}" data-accion="eliminar">Eliminar</button>
                ` : '<span style="color:#aaa; font-size:.85rem;">Sin acciones</span>';

                const fila = document.createElement("tr");
                fila.innerHTML = `
                    <td>${s.Id}</td>
                    <td>${s.NombreCompleto}</td>
                    <td>${s.AreaSolicitante}</td>
                    <td>${s.TipoProblema}</td>
                    <td title="${s.Descripcion}" class="col-desc">${descCorta}</td>
                    <td><span class="${badgePrioridad}">${s.Prioridad}</span></td>
                    <td><span class="${badgeEstado}">${s.Estado}</span></td>
                    <td>${botonesAccion}</td>`;
                tablaSolicitudes.appendChild(fila);
            });

        } catch (error) {
            console.error("Error al cargar historial:", error);
        }
    }

    // ── Delegación de Eventos Única en la Tabla ──────────────
    tablaSolicitudes.addEventListener("click", function (event) {

        // 1. CONTROL DE LA DESCRIPCIÓN (Por Click)
        const celdaDesc = event.target.closest(".col-desc");
        if (celdaDesc) {
            // Cierra cualquier otra celda que esté abierta previamente
            document.querySelectorAll(".tabla td.col-desc.activa").forEach(celda => {
                if (celda !== celdaDesc) celda.classList.remove("activa");
            });

            // Aplica o remueve el estado de expansión de la celda cliqueada
            celdaDesc.classList.toggle("activa");
            return; // Termina la ejecución para este click específico
        }

        // 2. CONTROL DE BOTONES ADMINISTRATIVOS
        const boton = event.target.closest(".btn-tabla");
        if (!boton) return;

        const id = boton.getAttribute("data-id");
        const accion = boton.getAttribute("data-accion");

        if (accion === "proceso") {
            cambiarEstado(id, "En proceso");
        } else if (accion === "resolver") {
            cambiarEstado(id, "Resuelto");
        } else if (accion === "eliminar") {
            eliminarSolicitud(id);
        }
    });

    // ── Cambiar estado ──────────────────────────────────────
    async function cambiarEstado(id, nuevoEstado) {
        try {
            const respuesta = await fetch(`${api}/${id}/estado`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ Estado: nuevoEstado })
            });

            if (!respuesta.ok) {
                mostrarMensaje("No se pudo actualizar el estado.", "error");
                return;
            }

            mostrarMensaje("Estado actualizado a " + nuevoEstado, "exito");
            cargarSolicitudes();

        } catch (error) {
            mostrarMensaje("Error al conectar con la API.", "error");
        }
    }

    // ── Eliminar solicitud ──────────────────────────────────
    async function eliminarSolicitud(id) {
        if (!confirm("¿Está seguro de eliminar esta solicitud?")) return;

        try {
            const respuesta = await fetch(`${api}/${id}`, { method: "DELETE" });

            if (!respuesta.ok) {
                mostrarMensaje("No se pudo eliminar la solicitud.", "error");
                return;
            }

            mostrarMensaje("Solicitud eliminada correctamente.", "exito");
            cargarSolicitudes();

        } catch (error) {
            mostrarMensaje("Error al conectar con la API.", "error");
        }
    }

    // ── Control de Mensajes Visuales ────────────────────────
    let mensajeTimeout;
    function mostrarMensaje(texto, tipo) {
        clearTimeout(mensajeTimeout);
        mensaje.textContent = texto;
        mensaje.className = "mensaje " + tipo;

        mensajeTimeout = setTimeout(() => {
            mensaje.textContent = "";
            mensaje.className = "mensaje";
        }, 4000);
    }
});