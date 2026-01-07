using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de cargar certificado firmado
/// </summary>
public interface ICargarCertificadoFirmadoCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para cargar un certificado firmado
    /// </summary>
    Task<Resultado<CargarCertificadoFirmadoResponse>> EjecutarAsync(
        CargarCertificadoFirmadoRequest request,
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}

