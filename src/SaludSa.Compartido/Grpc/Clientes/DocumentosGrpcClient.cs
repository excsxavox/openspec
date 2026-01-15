using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpcionesPdfContrato = SaludSa.Compartido.Grpc.Contratos.OpcionesPdf;
using OpcionesPdfProto = SaludSa.Compartido.Grpc.Documentos.OpcionesPdf;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Documentos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Documentos
/// </summary>
public class DocumentosGrpcClient : IDocumentosGrpcClient
{
    private readonly DocumentosGrpc.DocumentosGrpcClient _cliente;
    private readonly ILogger<DocumentosGrpcClient> _logger;
    private readonly OpcionesPdfContrato _opcionesPorDefecto;

    public DocumentosGrpcClient(
        DocumentosGrpc.DocumentosGrpcClient cliente,
        ILogger<DocumentosGrpcClient> logger,
        IOptions<OpcionesPdfContrato>? opcionesPdf = null)
    {
        _cliente = cliente;
        _logger = logger;
        _opcionesPorDefecto = opcionesPdf?.Value ?? new OpcionesPdfContrato();
    }

    public async Task<byte[]> ConvertirHtmlAPdfAsync(
        List<string> htmlPlantillas,
        string? nombreArchivo = null,
        OpcionesPdfContrato? opcionesPersonalizadas = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Llamando a Documentos.Service gRPC: ConvertirHtmlAPdf. Total plantillas: {Total}, Tamaño promedio: {TamañoPromedio} caracteres",
            htmlPlantillas.Count,
            htmlPlantillas.Count > 0 ? (int)htmlPlantillas.Average(h => h.Length) : 0);

        try
        {
            // Usar opciones personalizadas si se proporcionan, sino las del appsettings.json
            var opciones = opcionesPersonalizadas ?? _opcionesPorDefecto;

            var solicitud = new ConvertirHtmlAPdfSolicitud
            {
                NombreArchivo = nombreArchivo ?? $"documento_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf"
            };

            // Agregar todas las plantillas HTML (cada una será una página)
            solicitud.HtmlContent.AddRange(htmlPlantillas);

            // Agregar opciones (solo si difieren de las por defecto o si se proporcionan explícitamente)
            if (opcionesPersonalizadas != null)
            {
                solicitud.Opciones = new OpcionesPdfProto
                {
                    Orientacion = opciones.Orientacion,
                    TamanoPapel = opciones.TamanoPapel,
                    MargenSuperior = opciones.MargenSuperior,
                    MargenInferior = opciones.MargenInferior,
                    MargenIzquierdo = opciones.MargenIzquierdo,
                    MargenDerecho = opciones.MargenDerecho,
                    IncluirHeader = opciones.IncluirHeader,
                    IncluirFooter = opciones.IncluirFooter
                };
            }

            var respuesta = await _cliente.ConvertirHtmlAPdfAsync(
                solicitud,
                cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                _logger.LogError("Error al convertir HTML a PDF: {Mensaje}", respuesta.Mensaje);
                throw new InvalidOperationException($"Error al convertir HTML a PDF: {respuesta.Mensaje}");
            }

            _logger.LogInformation(
                "PDF generado exitosamente. Tamaño: {Tamano} bytes, Páginas: {Paginas}, Nombre: {Nombre}",
                respuesta.TamanoBytes,
                respuesta.TotalPaginas,
                respuesta.NombreArchivo);

            return respuesta.PdfBytes.ToByteArray();
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al convertir HTML a PDF: {Status}", ex.StatusCode);
            throw;
        }
    }
}

