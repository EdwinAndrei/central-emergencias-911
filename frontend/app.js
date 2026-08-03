"use strict";

const state = {
    pagina: 1,
    tamanoPagina: 10,
    totalPaginas: 1,
    reporteSeleccionado: null
};

const pageTitles = {
    dashboard: "Dashboard principal",
    registro: "Registrar emergencia",
    operaciones: "Gestión de operaciones"
};

document.addEventListener("DOMContentLoaded", () => {
    configurarNavegacion();
    configurarReloj();
    configurarEventos();

    comprobarSistema();
    cargarDashboard();
    cargarEmergencias();
});

function configurarNavegacion() {
    const buttons = document.querySelectorAll(".nav-button");

    buttons.forEach((button) => {
        button.addEventListener("click", () => {
            const viewName = button.dataset.view;

            buttons.forEach((item) => {
                item.classList.remove("active");
            });

            button.classList.add("active");

            document.querySelectorAll(".view").forEach((view) => {
                view.classList.remove("active");
            });

            document
                .getElementById(`view-${viewName}`)
                .classList.add("active");

            document.getElementById("page-title").textContent =
                pageTitles[viewName];

            if (viewName === "dashboard") {
                cargarDashboard();
            }

            if (viewName === "operaciones") {
                cargarEmergencias();
            }
        });
    });
}

function configurarReloj() {
    const actualizar = () => {
        const ahora = new Date();

        document.getElementById("current-date").textContent =
            ahora.toLocaleDateString("es-HN", {
                weekday: "long",
                day: "2-digit",
                month: "long"
            });

        document.getElementById("current-time").textContent =
            ahora.toLocaleTimeString("es-HN", {
                hour: "2-digit",
                minute: "2-digit",
                second: "2-digit"
            });
    };

    actualizar();
    setInterval(actualizar, 1000);
}

function configurarEventos() {
    document
        .getElementById("refresh-dashboard")
        .addEventListener("click", cargarDashboard);

    document
        .getElementById("batch-form")
        .addEventListener("submit", generarLote);

    document
        .getElementById("emergency-form")
        .addEventListener("submit", registrarEmergencia);

    document
        .getElementById("filters-form")
        .addEventListener("submit", (event) => {
            event.preventDefault();
            state.pagina = 1;
            cargarEmergencias();
        });

    document
        .getElementById("clear-filters")
        .addEventListener("click", () => {
            document.getElementById("filters-form").reset();
            state.pagina = 1;
            cargarEmergencias();
        });

    document
        .getElementById("previous-page")
        .addEventListener("click", () => {
            if (state.pagina > 1) {
                state.pagina--;
                cargarEmergencias();
            }
        });

    document
        .getElementById("next-page")
        .addEventListener("click", () => {
            if (state.pagina < state.totalPaginas) {
                state.pagina++;
                cargarEmergencias();
            }
        });

    document
        .getElementById("emergencies-table-body")
        .addEventListener("click", manejarAccionTabla);

    document
        .getElementById("close-dialog")
        .addEventListener("click", cerrarDialogo);

    document
        .getElementById("mark-attended")
        .addEventListener("click", () => {
            actualizarEstadoSeleccionado("Atendida");
        });

    document
        .getElementById("mark-closed")
        .addEventListener("click", () => {
            actualizarEstadoSeleccionado("Cerrada");
        });
}

async function comprobarSistema() {
    const indicator =
        document.getElementById("system-indicator");

    const status =
        document.getElementById("system-status");

    try {
        const response = await fetch("/health");

        if (!response.ok) {
            throw new Error("El sistema no responde.");
        }

        indicator.className = "status-dot online";
        status.textContent = "Plataforma operativa";
    } catch {
        indicator.className = "status-dot offline";
        status.textContent = "Servicio no disponible";
    }
}

async function cargarDashboard() {
    try {
        const [balances, recientes] = await Promise.all([
            apiRequest("/api/balance"),
            apiRequest(
                "/api/emergencias?pagina=1&tamanoPagina=6"
            )
        ]);

        renderizarResumen(balances);
        renderizarDistritos(balances);
        renderizarRecientes(recientes.emergencias);
    } catch (error) {
        mostrarToast(error.message, "error");
    }
}

function renderizarResumen(balances) {
    const llamadasActivas = balances.reduce(
        (total, distrito) =>
            total + distrito.llamadasActivas,
        0
    );

    const criticas = balances.reduce(
        (total, distrito) =>
            total + distrito.emergenciasCriticas,
        0
    );

    const saturados = balances.filter(
        (distrito) =>
            distrito.estadoCarga === "Saturado"
    ).length;

    const unidades = balances.reduce(
        (total, distrito) =>
            total + distrito.unidadesDisponiblesTotal,
        0
    );

    document.getElementById("total-active").textContent =
        formatearNumero(llamadasActivas);

    document.getElementById("total-critical").textContent =
        formatearNumero(criticas);

    document.getElementById("total-saturated").textContent =
        formatearNumero(saturados);

    document.getElementById("total-units").textContent =
        formatearNumero(unidades);
}

function renderizarDistritos(balances) {
    const container =
        document.getElementById("district-grid");

    if (!balances.length) {
        container.innerHTML = `
            <div class="empty-state">
                No existen distritos registrados.
            </div>
        `;

        return;
    }

    container.innerHTML = balances
        .map((distrito) => {
            const estado =
                distrito.estadoCarga.toLowerCase();

            const porcentaje = Math.min(
                distrito.indiceCarga * 100,
                100
            );

            return `
                <article class="district-card">

                    <div class="district-card-header">
                        <div>
                            <h4>${escapeHtml(distrito.nombre)}</h4>

                            <small>
                                ${formatearNumero(
                                    distrito.llamadasActivas
                                )} llamadas activas
                            </small>
                        </div>

                        <span class="status-badge status-${estado}">
                            ${escapeHtml(distrito.estadoCarga)}
                        </span>
                    </div>

                    <div class="load-row">
                        <span>Demanda total</span>

                        <strong>
                            ${formatearNumero(
                                distrito.demandaTotal
                            )}
                        </strong>
                    </div>

                    <div class="load-row">
                        <span>Unidades disponibles</span>

                        <strong>
                            ${formatearNumero(
                                distrito.unidadesDisponiblesTotal
                            )}
                        </strong>
                    </div>

                    <div class="load-row">
                        <span>Índice de carga</span>

                        <strong>
                            ${Number(
                                distrito.indiceCarga
                            ).toFixed(2)}
                        </strong>
                    </div>

                    <div class="load-bar">
                        <span style="width: ${porcentaje}%"></span>
                    </div>

                </article>
            `;
        })
        .join("");
}

function renderizarRecientes(emergencias) {
    const container =
        document.getElementById("recent-emergencies");

    if (!emergencias?.length) {
        container.innerHTML = `
            <div class="empty-state">
                No existen emergencias recientes.
            </div>
        `;

        return;
    }

    container.innerHTML = emergencias
        .map((emergencia) => {
            const prioridad =
                emergencia.prioridad.toLowerCase();

            return `
                <article class="recent-item">

                    <div class="recent-item-header">
                        <strong>
                            ${escapeHtml(
                                emergencia.numeroReporte
                            )}
                        </strong>

                        <span class="priority-badge priority-${prioridad}">
                            ${escapeHtml(
                                emergencia.prioridad
                            )}
                        </span>
                    </div>

                    <p>
                        ${escapeHtml(emergencia.tipo)}
                        ·
                        ${escapeHtml(emergencia.distritoId)}
                    </p>

                    <p>
                        ${formatearFecha(
                            emergencia.fechaHoraUtc
                        )}
                    </p>

                </article>
            `;
        })
        .join("");
}

async function generarLote(event) {
    event.preventDefault();

    const button =
        document.getElementById("batch-submit");

    const result =
        document.getElementById("batch-result");

    button.disabled = true;
    button.textContent = "Publicando...";

    const payload = {
        cantidad: Number(
            document.getElementById("batch-quantity").value
        ),

        escenario:
            document.getElementById("batch-scenario").value,

        distritoId:
            document.getElementById("batch-district").value ||
            null
    };

    try {
        const response = await apiRequest(
            "/api/emergencias/lote",
            {
                method: "POST",
                body: JSON.stringify(payload)
            }
        );

        result.classList.remove("hidden");

        result.innerHTML = `
            <strong>Simulación completada</strong>

            <p>
                ${formatearNumero(
                    response.cantidadPublicada
                )} eventos publicados en
                ${response.tiempoSegundos} segundos.
            </p>

            <p>
                Throughput:
                <strong>
                    ${formatearNumero(
                        response.eventosPorSegundo
                    )} eventos/segundo
                </strong>
            </p>
        `;

        mostrarToast(
            "El lote fue publicado correctamente.",
            "success"
        );

        setTimeout(cargarDashboard, 1600);
    } catch (error) {
        mostrarToast(error.message, "error");
    } finally {
        button.disabled = false;
        button.textContent = "Iniciar simulación";
    }
}

async function registrarEmergencia(event) {
    event.preventDefault();

    const form = event.currentTarget;

    const servicios = Array.from(
        form.querySelectorAll(
            'input[name="servicios"]:checked'
        )
    ).map((input) => input.value);

    if (!servicios.length) {
        mostrarToast(
            "Seleccione al menos un servicio.",
            "error"
        );

        return;
    }

    const reportante = {
        nombre:
            document.getElementById("reporter-name").value ||
            null,

        apellido:
            document.getElementById(
                "reporter-lastname"
            ).value || null,

        edad: numeroOpcional(
            document.getElementById("reporter-age").value
        ),

        telefono:
            document.getElementById(
                "reporter-phone"
            ).value || null
    };

    const tieneReportante = Object.values(
        reportante
    ).some((valor) => valor !== null && valor !== "");

    const payload = {
        distritoId:
            document.getElementById("district").value,

        tipo:
            document.getElementById(
                "emergency-type"
            ).value,

        prioridad:
            document.getElementById("priority").value,

        serviciosRequeridos: servicios,

        cantidadHeridos: Number(
            document.getElementById("injured").value
        ),

        descripcion:
            document.getElementById("description").value,

        ubicacion: {
            direccion:
                document.getElementById("address").value,

            ciudad:
                document.getElementById("city").value,

            latitud: numeroOpcional(
                document.getElementById("latitude").value
            ),

            longitud: numeroOpcional(
                document.getElementById("longitude").value
            )
        },

        reportante:
            tieneReportante
                ? reportante
                : null
    };

    const button =
        document.getElementById("emergency-submit");

    const result =
        document.getElementById("registration-result");

    button.disabled = true;
    button.textContent = "Enviando...";

    try {
        const response = await apiRequest(
            "/api/emergencias",
            {
                method: "POST",
                body: JSON.stringify(payload)
            }
        );

        result.classList.remove("hidden");

        result.innerHTML = `
            <strong>Emergencia aceptada</strong>

            <p>
                Reporte:
                ${escapeHtml(
                    response.evento.numeroReporte
                )}
            </p>

            <p>
                Kafka:
                partición
                ${response.publicacion.particion},
                offset
                ${response.publicacion.offset}
            </p>
        `;

        form.reset();

        document.getElementById("city").value =
            "Tegucigalpa";

        document.getElementById("injured").value =
            "0";

        mostrarToast(
            "Emergencia enviada correctamente.",
            "success"
        );

        setTimeout(() => {
            cargarDashboard();
            cargarEmergencias();
        }, 1200);
    } catch (error) {
        mostrarToast(error.message, "error");
    } finally {
        button.disabled = false;
        button.textContent = "Enviar emergencia";
    }
}

async function cargarEmergencias() {
    const form =
        document.getElementById("filters-form");

    const formData = new FormData(form);

    const params = new URLSearchParams();

    params.set("pagina", state.pagina);
    params.set("tamanoPagina", state.tamanoPagina);

    for (const [key, value] of formData.entries()) {
        if (value) {
            params.set(key, value);
        }
    }

    const body =
        document.getElementById(
            "emergencies-table-body"
        );

    body.innerHTML = `
        <tr>
            <td colspan="7">
                Cargando emergencias...
            </td>
        </tr>
    `;

    try {
        const response = await apiRequest(
            `/api/emergencias?${params.toString()}`
        );

        state.totalPaginas =
            response.totalPaginas || 1;

        renderizarTabla(response.emergencias);

        document.getElementById(
            "pagination-info"
        ).textContent =
            `Página ${response.paginaActual} de ` +
            `${Math.max(response.totalPaginas, 1)} · ` +
            `${formatearNumero(
                response.totalRegistros
            )} registros`;

        document.getElementById(
            "previous-page"
        ).disabled = !response.tienePaginaAnterior;

        document.getElementById(
            "next-page"
        ).disabled = !response.tienePaginaSiguiente;
    } catch (error) {
        body.innerHTML = `
            <tr>
                <td colspan="7">
                    ${escapeHtml(error.message)}
                </td>
            </tr>
        `;
    }
}

function renderizarTabla(emergencias) {
    const body =
        document.getElementById(
            "emergencies-table-body"
        );

    if (!emergencias?.length) {
        body.innerHTML = `
            <tr>
                <td colspan="7">
                    No se encontraron emergencias.
                </td>
            </tr>
        `;

        return;
    }

    body.innerHTML = emergencias
        .map((emergencia) => {
            const prioridad =
                emergencia.prioridad.toLowerCase();

            return `
                <tr>

                    <td>
                        ${escapeHtml(
                            emergencia.numeroReporte
                        )}
                    </td>

                    <td>
                        ${formatearFecha(
                            emergencia.fechaHoraUtc
                        )}
                    </td>

                    <td>
                        ${escapeHtml(
                            emergencia.distritoId
                        )}
                    </td>

                    <td>
                        ${escapeHtml(emergencia.tipo)}
                    </td>

                    <td>
                        <span class="priority-badge priority-${prioridad}">
                            ${escapeHtml(
                                emergencia.prioridad
                            )}
                        </span>
                    </td>

                    <td>
                        ${escapeHtml(emergencia.estado)}
                    </td>

                    <td>
                        <div class="table-actions">

                            <button
                                type="button"
                                class="table-button"
                                data-action="detail"
                                data-report="${escapeHtml(
                                    emergencia.numeroReporte
                                )}"
                            >
                                Ver
                            </button>

                            <button
                                type="button"
                                class="table-button"
                                data-action="close"
                                data-report="${escapeHtml(
                                    emergencia.numeroReporte
                                )}"
                            >
                                Cerrar
                            </button>

                        </div>
                    </td>

                </tr>
            `;
        })
        .join("");
}

async function manejarAccionTabla(event) {
    const button =
        event.target.closest("[data-action]");

    if (!button) {
        return;
    }

    const report = button.dataset.report;

    if (button.dataset.action === "detail") {
        await abrirDetalle(report);
    }

    if (button.dataset.action === "close") {
        await actualizarEstado(report, "Cerrada");
    }
}

async function abrirDetalle(numeroReporte) {
    try {
        const emergencia = await apiRequest(
            `/api/emergencias/${encodeURIComponent(
                numeroReporte
            )}`
        );

        state.reporteSeleccionado =
            emergencia.numeroReporte;

        document.getElementById(
            "detail-report"
        ).textContent = emergencia.numeroReporte;

        document.getElementById(
            "detail-content"
        ).innerHTML = `
            ${detalleItem(
                "Distrito",
                emergencia.distritoId
            )}

            ${detalleItem(
                "Tipo",
                emergencia.tipo
            )}

            ${detalleItem(
                "Prioridad",
                emergencia.prioridad
            )}

            ${detalleItem(
                "Estado",
                emergencia.estado
            )}

            ${detalleItem(
                "Heridos",
                emergencia.cantidadHeridos
            )}

            ${detalleItem(
                "Fecha",
                formatearFecha(
                    emergencia.fechaHoraUtc
                )
            )}

            ${detalleItem(
                "Dirección",
                emergencia.ubicacion?.direccion || "No indicada",
                true
            )}

            ${detalleItem(
                "Descripción",
                emergencia.descripcion,
                true
            )}

            ${detalleItem(
                "Servicios",
                emergencia.serviciosRequeridos?.join(", ") ||
                    "No indicados",
                true
            )}
        `;

        document
            .getElementById("detail-dialog")
            .showModal();
    } catch (error) {
        mostrarToast(error.message, "error");
    }
}

function detalleItem(label, value, full = false) {
    return `
        <div class="detail-item ${full ? "full" : ""}">
            <span>${escapeHtml(label)}</span>
            <strong>${escapeHtml(String(value))}</strong>
        </div>
    `;
}

function cerrarDialogo() {
    document.getElementById("detail-dialog").close();
}

async function actualizarEstadoSeleccionado(estado) {
    if (!state.reporteSeleccionado) {
        return;
    }

    await actualizarEstado(
        state.reporteSeleccionado,
        estado
    );

    cerrarDialogo();
}

async function actualizarEstado(
    numeroReporte,
    estado
) {
    try {
        await apiRequest(
            `/api/emergencias/${encodeURIComponent(
                numeroReporte
            )}/estado`,
            {
                method: "PATCH",
                body: JSON.stringify({
                    estado
                })
            }
        );

        mostrarToast(
            `Emergencia actualizada a ${estado}.`,
            "success"
        );

        await Promise.all([
            cargarEmergencias(),
            cargarDashboard()
        ]);
    } catch (error) {
        mostrarToast(error.message, "error");
    }
}

async function apiRequest(url, options = {}) {
    const config = {
        ...options,
        headers: {
            Accept: "application/json",
            ...(options.body
                ? { "Content-Type": "application/json" }
                : {}),
            ...options.headers
        }
    };

    const response = await fetch(url, config);

    const contentType =
        response.headers.get("content-type") || "";

    let data;

    if (contentType.includes("application/json")) {
        data = await response.json();
    } else {
        data = await response.text();
    }

    if (!response.ok) {
        const message =
            typeof data === "object"
                ? data.mensaje ||
                  data.title ||
                  "La solicitud no pudo completarse."
                : data ||
                  "La solicitud no pudo completarse.";

        throw new Error(message);
    }

    return data;
}

function numeroOpcional(value) {
    if (value === "" || value === null) {
        return null;
    }

    const number = Number(value);

    return Number.isNaN(number)
        ? null
        : number;
}

function formatearNumero(value) {
    return Number(value || 0).toLocaleString("es-HN");
}

function formatearFecha(value) {
    if (!value) {
        return "Sin fecha";
    }

    return new Date(value).toLocaleString("es-HN", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit"
    });
}

function mostrarToast(message, type) {
    const toast =
        document.getElementById("toast");

    toast.textContent = message;
    toast.className = `toast visible ${type}`;

    clearTimeout(mostrarToast.timeout);

    mostrarToast.timeout = setTimeout(() => {
        toast.classList.remove("visible");
    }, 3500);
}

function escapeHtml(value) {
    return String(value ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#039;");
}