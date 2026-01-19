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
            // Verificamos si existe el archivo en el sistema de archivos
            var rutaBase = _servicioAlmacenamientoArchivo.ObtenerRutaBase(0);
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


            return Resultado<ConsultarEstadoCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var idCertificadoStr = idCertificado.ToString();
                _logger.LogError(ex, "Error al consultar estado del certificado {IdCertificado}", idCertificadoStr);
            }
            return Resultado<ConsultarEstadoCertificadoResponse>.Fallo(
                $"Error al consultar el estado del certificado: {ex.Message}");
        }
    }
}

