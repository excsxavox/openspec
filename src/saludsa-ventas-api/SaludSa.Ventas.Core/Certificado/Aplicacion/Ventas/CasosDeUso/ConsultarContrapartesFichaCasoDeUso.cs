using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene la contraparte en ficha: si el cliente es titular devuelve el contratante de la venta;
/// si pide rol contratante, arma contrapartes desde las ventas completadas donde participa como titular o contratante
/// (mismo criterio que <c>IdClienteTipoContratante = id OR IdClienteTipoTitular = id</c> en <c>Ventas</c>).
/// </summary>
public class ConsultarContrapartesFichaCasoDeUso : IConsultarContrapartesFichaCasoDeUso
{
    private const string CodigoCatalogoEstadoVenta = "ESTADO";
    private const string RolTitular = "titular";
    private const string RolContratante = "contratante";

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IObtenerFichaVentaClienteCasoDeUso _obtenerFichaVentaCliente;
    private readonly IServicioCatalogos _servicioCatalogos;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarContrapartesFichaCasoDeUso"/>.
    /// </summary>
    public ConsultarContrapartesFichaCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IObtenerFichaVentaClienteCasoDeUso obtenerFichaVentaCliente,
        IServicioCatalogos servicioCatalogos)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _obtenerFichaVentaCliente = obtenerFichaVentaCliente ?? throw new ArgumentNullException(nameof(obtenerFichaVentaCliente));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
    }

    /// <inheritdoc />
    public async Task<ConsultarContrapartesFichaResponse> EjecutarAsync(
        ConsultarContrapartesFichaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.IdCliente == Guid.Empty)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var rol = request.Rol?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(rol))
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var rolesSolicitados = ParseRolesSolicitados(rol);
        if (rolesSolicitados.Count == 0)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var ventas = await ObtenerVentasCompletadasAsync(request.IdCliente, cancellationToken);
        if (ventas.Count == 0)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        if (rolesSolicitados.Contains(RolTitular) && rolesSolicitados.Contains(RolContratante))
        {
            // En serie: Task.WhenAll no es seguro aquí porque ambas ramas usan el mismo DbContext (scoped).
            var comoTitular = await ObtenerContratanteParaTitularAsync(request.IdCliente, request.IdVenta, ventas, cancellationToken).ConfigureAwait(false);
            var comoContratante = await ObtenerTitularesParaContratanteAsync(request.IdCliente, ventas, cancellationToken).ConfigureAwait(false);
            return CombinarRespuestas(comoTitular, comoContratante);
        }

        if (rolesSolicitados.Contains(RolTitular))
        {
            return await ObtenerContratanteParaTitularAsync(request.IdCliente, request.IdVenta, ventas, cancellationToken).ConfigureAwait(false);
        }

        if (rolesSolicitados.Contains(RolContratante))
        {
            return await ObtenerTitularesParaContratanteAsync(request.IdCliente, ventas, cancellationToken).ConfigureAwait(false);
        }

        return new ConsultarContrapartesFichaResponse();
    }

    /// <summary>
    /// Interpreta el parámetro rol: valores separados por coma (p. ej. "titular,contratante").
    /// Ignora duplicados; tokens distintos de titular/contratante hacen que el conjunto quede vacío.
    /// </summary>
    private static HashSet<string> ParseRolesSolicitados(string rol)
    {
        var partes = rol.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in partes)
        {
            if (string.Equals(p, RolTitular, StringComparison.OrdinalIgnoreCase))
            {
                set.Add(RolTitular);
            }
            else if (string.Equals(p, RolContratante, StringComparison.OrdinalIgnoreCase))
            {
                set.Add(RolContratante);
            }
            else
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        return set;
    }

    private static ConsultarContrapartesFichaResponse CombinarRespuestas(
        ConsultarContrapartesFichaResponse comoTitular,
        ConsultarContrapartesFichaResponse comoContratante)
    {
        return new ConsultarContrapartesFichaResponse
        {
            Contratante = comoTitular.Contratante,
            Titulares = comoContratante.Titulares ?? new List<ContraparteTitularItem>()
        };
    }

    private async Task<List<Venta>> ObtenerVentasCompletadasAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var idsCompletado = await _servicioCatalogos.ObtenerValoresEstadoParaFiltroAsync(
            CodigoCatalogoEstadoVenta,
            new[] { VentaConsultaHelper.CodigoEstadoCompletado },
            cancellationToken);
        var usarIdsCatEstado = idsCompletado != null && idsCompletado.Count > 0;
        var filtros = usarIdsCatEstado
            ? new ConsultarVentasFiltros(IdCliente: idCliente, IdsCatEstado: idsCompletado, SoloVentasActivas: false)
            : new ConsultarVentasFiltros(IdCliente: idCliente, IdCatEstado: VentaConsultaHelper.CodigoEstadoCompletado, SoloVentasActivas: false);
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
        return ventas.OrderByDescending(v => v.FechaVenta ?? v.FechaCreacion).ToList();
    }

    /// <summary>
    /// Cuando el cliente es titular: devuelve la info del contratante de la venta elegida.
    /// Sin <paramref name="idVenta"/>, prioriza la venta completada más reciente donde el contratante sea
    /// distinto del titular consultado (evita quedarse en pólizas titular=contratante cuando
    /// en el mismo universo existe otra venta con otro <c>IdClienteTipoContratante</c>, p. ej. otro sponsor en la grilla).
    /// </summary>
    private async Task<ConsultarContrapartesFichaResponse> ObtenerContratanteParaTitularAsync(
        Guid idClienteTitular,
        Guid? idVenta,
        List<Venta> ventas,
        CancellationToken cancellationToken)
    {
        var ventasDondeEsTitular = ventas.Where(v => v.IdClienteTipoTitular == idClienteTitular).ToList();
        if (ventasDondeEsTitular.Count == 0)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        Venta? venta;
        if (idVenta.HasValue && idVenta.Value != Guid.Empty)
        {
            venta = ventasDondeEsTitular.FirstOrDefault(v => v.IdVentas == idVenta.Value);
            if (venta == null)
            {
                return new ConsultarContrapartesFichaResponse();
            }
        }
        else
        {
            venta = ElegirVentaContratanteCuandoEsTitular(ventasDondeEsTitular, idClienteTitular);
            if (venta == null)
            {
                return new ConsultarContrapartesFichaResponse();
            }
        }

        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var (_, contratante, _, _) = await _obtenerFichaVentaCliente.EjecutarAsync(
            venta.IdClienteTipoContratante,
            venta.IdVentas,
            cancellationToken);

        if (contratante == null)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        return new ConsultarContrapartesFichaResponse
        {
            Contratante = new ContraparteContratanteItem(venta.IdClienteTipoContratante, contratante)
        };
    }

    /// <summary>
    /// Elige la venta para mostrar el contratante cuando el consultado es titular y no se envió <c>idVenta</c>:
    /// la más reciente con contratante distinto del titular; si no hay, la más reciente del listado.
    /// </summary>
    private static Venta? ElegirVentaContratanteCuandoEsTitular(
        List<Venta> ventasDondeEsTitular,
        Guid idClienteTitular)
    {
        var porFecha = ventasDondeEsTitular
            .OrderByDescending(v => v.FechaVenta ?? v.FechaCreacion)
            .ToList();

        var conOtroContratante = porFecha
            .Where(v =>
                v.IdClienteTipoContratante != Guid.Empty
                && v.IdClienteTipoContratante != idClienteTitular)
            .ToList();

        if (conOtroContratante.Count > 0)
        {
            return conOtroContratante[0];
        }

        return porFecha.Count > 0 ? porFecha[0] : null;
    }

    /// <summary>
    /// Rol contratante: contrapartes para el front en <c>Titulares</c> (nombre heredado de API).
    /// Usa las ventas ya filtradas como titular o contratante completadas. Incluye:
    /// (1) titulares de ventas donde el consultado es contratante;
    /// (2) otros contratantes de ventas donde el consultado es titular (p. ej. otro contratante en la misma compañía).
    /// Por cada persona distinta se elige la venta representativa con fecha más reciente.
    /// No incluye al propio <paramref name="idClienteContratante"/>.
    /// </summary>
    private async Task<ConsultarContrapartesFichaResponse> ObtenerTitularesParaContratanteAsync(
        Guid idClienteContratante,
        List<Venta> ventas,
        CancellationToken cancellationToken)
    {
        // IdCliente -> venta representativa (fecha más reciente) y de qué rama sale la ficha
        var contrapartes = new Dictionary<Guid, (Guid IdVentas, DateTime FechaOrden, bool UsarFichaContratante)>();
        foreach (var v in ventas)
        {
            if (v.IdClienteTipoContratante == idClienteContratante && v.IdClienteTipoTitular != Guid.Empty)
            {
                RegistrarContraparteRepresentativa(
                    contrapartes,
                    v.IdClienteTipoTitular,
                    v,
                    usarFichaContratante: false);
            }

            if (v.IdClienteTipoTitular == idClienteContratante
                && v.IdClienteTipoContratante != Guid.Empty
                && v.IdClienteTipoContratante != idClienteContratante)
            {
                RegistrarContraparteRepresentativa(
                    contrapartes,
                    v.IdClienteTipoContratante,
                    v,
                    usarFichaContratante: true);
            }
        }

        if (contrapartes.Count == 0)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var resultados = new List<ContraparteTitularItem>();
        foreach (var (idContraparte, (idVenta, _, usarFichaContratante)) in contrapartes)
        {
            var (_, contratante, titular, _) = await _obtenerFichaVentaCliente
                .EjecutarAsync(idContraparte, idVenta, cancellationToken)
                .ConfigureAwait(false);

            IInformacionTitularDto? info = usarFichaContratante
                ? contratante as IInformacionTitularDto
                : titular;

            if (info != null)
            {
                resultados.Add(new ContraparteTitularItem(idContraparte, info));
            }
        }

        var sinConsultado = resultados
            .Where(t => t.IdCliente != idClienteContratante)
            .ToList();

        return new ConsultarContrapartesFichaResponse { Titulares = sinConsultado };
    }

    /// <summary>
    /// Mantiene por <paramref name="idContraparte"/> la venta con <c>FechaVenta</c>/<c>FechaCreacion</c> más reciente.
    /// </summary>
    private static void RegistrarContraparteRepresentativa(
        Dictionary<Guid, (Guid IdVentas, DateTime FechaOrden, bool UsarFichaContratante)> mapa,
        Guid idContraparte,
        Venta venta,
        bool usarFichaContratante)
    {
        if (idContraparte == Guid.Empty)
        {
            return;
        }

        var fecha = venta.FechaVenta ?? venta.FechaCreacion;
        if (!mapa.TryGetValue(idContraparte, out var actual) || fecha > actual.FechaOrden)
        {
            mapa[idContraparte] = (venta.IdVentas, fecha, usarFichaContratante);
        }
    }
}
