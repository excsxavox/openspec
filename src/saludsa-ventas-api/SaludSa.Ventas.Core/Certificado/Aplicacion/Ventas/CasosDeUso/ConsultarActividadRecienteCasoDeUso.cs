using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar la actividad reciente de un cliente (ventas asociadas).
/// </summary>
public class ConsultarActividadRecienteCasoDeUso : IConsultarActividadRecienteCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly IDependenciasServiciosCustomerSupportFichaCliente _serviciosCustomerSupport;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarActividadRecienteCasoDeUso"/>.
    /// </summary>
    public ConsultarActividadRecienteCasoDeUso(
        IVentaRepositorio repositorio,
        IDependenciasServiciosCustomerSupportFichaCliente serviciosCustomerSupport,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _serviciosCustomerSupport = serviciosCustomerSupport ?? throw new ArgumentNullException(nameof(serviciosCustomerSupport));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<ConsultarActividadRecienteResponse> EjecutarAsync(
        ConsultarActividadRecienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = new ConsultarVentasFiltros(IdCliente: request.IdCliente);
        var ventas = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);

        var actividades = ventas
            .OrderByDescending(v => v.FechaCreacion)
            .Take(Math.Max(1, Math.Min(request.Limite, 100)))
            .Select(MapVentaToActividadReciente)
            .ToList();

        return new ConsultarActividadRecienteResponse { Actividades = actividades };
    }

    private static ActividadReciente MapVentaToActividadReciente(Venta v)
    {
        return new ActividadReciente
        {
            IdVenta = v.IdVentas,
            FechaCreacion = v.FechaCreacion,
            IdCatEstado = v.IdCatEstado,
            IdCatPeriodicidadPago = v.IdCatPeriodicidadPago,
            IdPlan = v.IdPlan,
            IdCompania = v.IdCompania
        };
    }
}
