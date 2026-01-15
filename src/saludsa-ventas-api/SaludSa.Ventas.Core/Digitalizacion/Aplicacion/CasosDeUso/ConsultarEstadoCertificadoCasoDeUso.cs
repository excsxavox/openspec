using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el estado de un certificado cargado
/// </summary>
public class ConsultarEstadoCertificadoCasoDeUso : IConsultarEstadoCertificadoCasoDeUso
{
    private readonly IServicioAlmacenamientoArchivo _servicioAlmacenamientoArchivo;
    private readonly ILogger<ConsultarEstadoCertificadoCasoDeUso> _logger;

    public ConsultarEstadoCertificadoCasoDeUso(
        IServicioAlmacenamientoArchivo servicioAlmacenamientoArchivo,
        ILogger<ConsultarEstadoCertificadoCasoDeUso> logger)
    {
        _servicioAlmacenamientoArchivo = servicioAlmacenamientoArchivo;
        _logger = logger;
    }

    public async Task<Resultado<ConsultarEstadoCertificadoResponse>> EjecutarAsync(
        Guid idCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando estado del certificado {IdCertificado}", idCertificado);

            // Por ahora, verificamos si existe el archivo en el sistema de archivos
            // En el futuro, esto podría consultar una base de datos o servicio externo
            var rutaBase = _servicioAlmacenamientoArchivo.ObtenerRutaBase(0); // TODO: Obtener idSponsor del certificado
            var nombreArchivoEsperado = $"certificado_{idCertificado}.pdf";
            var rutaCompleta = Path.Combine(rutaBase, nombreArchivoEsperado);

            var existeArchivo = File.Exists(rutaCompleta);

            if (!existeArchivo)
            {
                // Buscar también otros formatos
                var formatos = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                foreach (var formato in formatos)
                {
                    var rutaAlternativa = Path.Combine(rutaBase, $"certificado_{idCertificado}{formato}");
                    if (File.Exists(rutaAlternativa))
                    {
                        rutaCompleta = rutaAlternativa;
                        nombreArchivoEsperado = Path.GetFileName(rutaAlternativa);
                        existeArchivo = true;
                        break;
                    }
                }
            }

            if (!existeArchivo)
            {
                return Resultado<ConsultarEstadoCertificadoResponse>.Exito(new ConsultarEstadoCertificadoResponse
                {
                    IdCertificado = idCertificado,
                    EstaCargado = false
                });
            }

            var fileInfo = new FileInfo(rutaCompleta);
            var response = new ConsultarEstadoCertificadoResponse
            {
                IdCertificado = idCertificado,
                EstaCargado = true,
                NombreArchivo = nombreArchivoEsperado,
                FechaCarga = fileInfo.CreationTimeUtc,
                TamañoBytes = fileInfo.Length,
                RutaArchivo = rutaCompleta
            };

            _logger.LogInformation(
                "Certificado {IdCertificado} encontrado. Archivo: {NombreArchivo}, Tamaño: {Tamano} bytes",
                idCertificado, nombreArchivoEsperado, fileInfo.Length);

            return Resultado<ConsultarEstadoCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar estado del certificado {IdCertificado}", idCertificado);
            return Resultado<ConsultarEstadoCertificadoResponse>.Fallo(
                $"Error al consultar el estado del certificado: {ex.Message}");
        }
    }
}

