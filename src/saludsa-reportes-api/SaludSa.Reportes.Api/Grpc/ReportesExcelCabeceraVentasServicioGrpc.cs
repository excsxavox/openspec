using System.Globalization;
using Grpc.Core;
using Google.Protobuf;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.ReportesExcelCabeceraVentas;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.Grpc;

/// <summary>
/// gRPC: genera libros Excel con cabecera corporativa (logos, período, filtros) para que Ventas complete el cuerpo.
/// </summary>
public sealed class ReportesExcelCabeceraVentasServicioGrpc
    : ReportesExcelCabeceraVentasGrpc.ReportesExcelCabeceraVentasGrpcBase
{
    private const string MensajeInternoGeneracion = "Error al generar la cabecera del Excel.";

    private readonly GenerarLibroCabecerasExcelParaVentasServicio _generador;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio gRPC.
    /// </summary>
    public ReportesExcelCabeceraVentasServicioGrpc(
        GenerarLibroCabecerasExcelParaVentasServicio generador,
        ILoggerPort logger)
    {
        _generador = generador ?? throw new ArgumentNullException(nameof(generador));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public override async Task<GenerarLibroCabecerasRespuesta> GenerarLibroConCabeceras(
        GenerarLibroCabecerasSolicitud request,
        ServerCallContext context)
    {
        if (request.Hojas.Count == 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Debe indicarse al menos una hoja."));
        }

        var hojas = new List<GenerarLibroCabecerasHojaEntrada>(request.Hojas.Count);
        foreach (var h in request.Hojas)
        {
            hojas.Add(new GenerarLibroCabecerasHojaEntrada(
                h.NombreHoja ?? string.Empty,
                h.TituloReporte ?? string.Empty,
                h.NumeroColumnasAnchoCuerpo));
        }

        var filtros = new List<(string Etiqueta, string Valor)>();
        foreach (var f in request.FiltrosVertical)
        {
            if (string.IsNullOrWhiteSpace(f.Etiqueta))
            {
                continue;
            }

            filtros.Add((f.Etiqueta.Trim(), f.Valor ?? string.Empty));
        }

        DateTime? fechaDesde = null;
        DateTime? fechaHasta = null;
        if (request.HasFechaDesdeIso &&
            DateTime.TryParse(request.FechaDesdeIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fd))
        {
            fechaDesde = fd;
        }

        if (request.HasFechaHastaIso &&
            DateTime.TryParse(request.FechaHastaIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fh))
        {
            fechaHasta = fh;
        }

        var sponsorId = request.HasSponsorId ? request.SponsorId : null;

        var entrada = new GenerarLibroCabecerasEntrada(
            hojas,
            fechaDesde,
            fechaHasta,
            sponsorId,
            filtros,
            request.LayoutTipoDetalleInternacional);

        try
        {
            var resultado = await _generador
                .GenerarAsync(entrada, context.CancellationToken)
                .ConfigureAwait(false);

            var respuesta = new GenerarLibroCabecerasRespuesta
            {
                LibroExcel = ByteString.CopyFrom(resultado.LibroExcel)
            };

            foreach (var p in resultado.Posiciones)
            {
                respuesta.PosicionesContenido.Add(new PosicionContenidoHoja
                {
                    NombreHoja = p.NombreHoja,
                    FilaInicioContenido1Based = p.FilaInicioContenido,
                    ColumnaInicioContenido1Based = p.ColumnaInicioContenido
                });
            }

            return respuesta;
        }
        catch (ArgumentException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al generar libro Excel con cabecera para Ventas (gRPC)", ex);
            throw new RpcException(new Status(StatusCode.Internal, MensajeInternoGeneracion));
        }
    }
}
