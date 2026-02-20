using Grpc.Core;
using SaludSa.Compartido.Grpc.Descargas;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que llama al microservicio de Reportes vía gRPC para generar el nombre de archivo
/// y registrar la descarga en la tabla DescargasReportes.
/// </summary>
public class GenerarNombreArchivoDescargasAdaptador : IGenerarNombreArchivoDescargasServicio
{
    private const string ClaveLogTipoReporte = "TipoReporte";
    private const string ClaveLogUsuario = "Usuario";

    private readonly DescargasGrpc.DescargasGrpcClient _client;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el adaptador con el cliente gRPC de Descargas.
    /// </summary>
    public GenerarNombreArchivoDescargasAdaptador(
        DescargasGrpc.DescargasGrpcClient client,
        ILoggerPort logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<string?> GenerarNombreArchivoYRegistrarAsync(
        string tipoReporte,
        string nombreSponsor,
        string usuario,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GenerarNombreDescargaSolicitud
            {
                TipoReporte = tipoReporte,
                NombreSponsor = nombreSponsor ?? "General",
                Usuario = usuario ?? "anon"
            };

            if (fechaDesdeFiltro.HasValue)
            {
                request.FechaDesdeFiltro = fechaDesdeFiltro.Value.ToString("o");
            }

            if (fechaHastaFiltro.HasValue)
            {
                request.FechaHastaFiltro = fechaHastaFiltro.Value.ToString("o");
            }

            var response = await _client.GenerarNombreArchivoYRegistrarAsync(request, cancellationToken: cancellationToken);
            return response.NombreArchivo;
        }
        catch (RpcException ex)
        {
            _logger.Error(
                "Error al llamar al servicio gRPC de descargas de Reportes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogTipoReporte, tipoReporte },
                    { ClaveLogUsuario, usuario }
                });
            return null;
        }
    }
}
