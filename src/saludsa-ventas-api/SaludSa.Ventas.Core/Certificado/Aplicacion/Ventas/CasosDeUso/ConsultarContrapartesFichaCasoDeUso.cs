using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene la contraparte en ficha: si el cliente es titular devuelve el contratante de la venta;
/// si es contratante devuelve la lista de titulares de las ventas asignadas.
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
    /// Cuando el cliente es titular: devuelve la info del contratante de esa venta (o la primera).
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
            venta = ventasDondeEsTitular[0];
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
    /// Cuando el cliente es contratante: devuelve la lista de titulares de las ventas asignadas (sin duplicados por IdCliente).
    /// No incluye a la persona consultada: si actúa como titular en alguna venta donde también es contratante,
    /// ese ítem se omite para que "Ver titulares" solo muestre otros titulares.
    /// </summary>
    private async Task<ConsultarContrapartesFichaResponse> ObtenerTitularesParaContratanteAsync(
        Guid idClienteContratante,
        List<Venta> ventas,
        CancellationToken cancellationToken)
    {
        var ventasDondeEsContratante = ventas
            .Where(v => v.IdClienteTipoContratante == idClienteContratante && v.IdClienteTipoTitular != Guid.Empty)
            .ToList();
        if (ventasDondeEsContratante.Count == 0)
        {
            return new ConsultarContrapartesFichaResponse();
        }

        var titularesPorId = ventasDondeEsContratante
            .GroupBy(v => v.IdClienteTipoTitular)
            .ToDictionary(g => g.Key, g => g.First());

        var resultados = new List<ContraparteTitularItem>();
        foreach (var kv in titularesPorId)
        {
            var idTitular = kv.Key;
            var venta = kv.Value;
            var (_, _, titular, _) = await _obtenerFichaVentaCliente.EjecutarAsync(idTitular, venta.IdVentas, cancellationToken);
            if (titular != null)
            {
                resultados.Add(new ContraparteTitularItem(idTitular, titular));
            }
        }

        var titularesSinConsultado = resultados
            .Where(t => t.IdCliente != idClienteContratante)
            .ToList();

        return new ConsultarContrapartesFichaResponse { Titulares = titularesSinConsultado };
    }
}
