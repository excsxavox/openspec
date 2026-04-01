using Grpc.Core;
using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ReportesExcelCabeceraVentas;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Adaptador gRPC hacia Reportes para obtener plantillas Excel con cabecera corporativa.
/// </summary>
public sealed class PlantillaCabeceraExcelReportesAdaptador : IPlantillaCabeceraExcelReportesPuerto
{
    private readonly IReportesExcelCabeceraVentasGrpcClient _cliente;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el adaptador.
    /// </summary>
    public PlantillaCabeceraExcelReportesAdaptador(
        IReportesExcelCabeceraVentasGrpcClient cliente,
        IHttpContextAccessor httpContextAccessor,
        ILoggerPort logger)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<PlantillaCabeceraExcelReportesResultado?> SolicitarPlantillaAsync(
        IReadOnlyList<PlantillaCabeceraExcelHojaDefinicion> hojas,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        IReadOnlyList<(string Etiqueta, string Valor)> filtrosVertical,
        bool layoutTipoDetalleInternacional,
        CancellationToken cancellationToken = default)
    {
        if (hojas.Count == 0)
        {
            return null;
        }

        var solicitud = new GenerarLibroCabecerasSolicitud
        {
            LayoutTipoDetalleInternacional = layoutTipoDetalleInternacional
        };

        foreach (var h in hojas)
        {
            solicitud.Hojas.Add(new DefinicionHojaCabecera
            {
                NombreHoja = h.NombreHoja,
                TituloReporte = h.TituloReporte,
                NumeroColumnasAnchoCuerpo = h.NumeroColumnasAnchoCuerpo
            });
        }

        if (fechaDesde.HasValue)
        {
            solicitud.FechaDesdeIso = fechaDesde.Value.ToString("O");
        }

        if (fechaHasta.HasValue)
        {
            solicitud.FechaHastaIso = fechaHasta.Value.ToString("O");
        }

        if (!string.IsNullOrWhiteSpace(sponsorId))
        {
            solicitud.SponsorId = sponsorId.Trim();
        }

        foreach (var (etiqueta, valor) in filtrosVertical)
        {
            solicitud.FiltrosVertical.Add(new FiltroCabeceraVertical
            {
                Etiqueta = etiqueta,
                Valor = valor
            });
        }

        try
        {
            var metadata = CrearMetadataAuthorizationOpcional();
            var respuesta = await _cliente
                .GenerarLibroConCabecerasAsync(solicitud, metadata, cancellationToken)
                .ConfigureAwait(false);

            if (respuesta.LibroExcel.IsEmpty || respuesta.PosicionesContenido.Count == 0)
            {
                return null;
            }

            var posiciones = new List<PlantillaCabeceraExcelPosicionHoja>(respuesta.PosicionesContenido.Count);
            foreach (var p in respuesta.PosicionesContenido)
            {
                posiciones.Add(new PlantillaCabeceraExcelPosicionHoja(
                    p.NombreHoja,
                    p.FilaInicioContenido1Based,
                    p.ColumnaInicioContenido1Based));
            }

            return new PlantillaCabeceraExcelReportesResultado(respuesta.LibroExcel.ToByteArray(), posiciones);
        }
        catch (Exception ex)
        {
            _logger.Warning(
                "No se pudo obtener plantilla de cabecera Excel desde Reportes; se usará cabecera local.",
                new Dictionary<string, string>
                {
                    { "Excepcion", ex.GetType().Name },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
        {
            return null;
        }

        return new Metadata { { "Authorization", auth } };
    }
}
