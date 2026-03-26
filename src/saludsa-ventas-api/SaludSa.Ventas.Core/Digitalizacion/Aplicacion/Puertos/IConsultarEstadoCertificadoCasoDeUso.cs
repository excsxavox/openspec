using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar el estado de un certificado
/// </summary>
public interface IConsultarEstadoCertificadoCasoDeUso
{
    /// <summary>
    /// Consulta el estado de un certificado cargado
    /// </summary>
    Task<Resultado<ConsultarEstadoCertificadoResponse>> EjecutarAsync(
        Guid idCertificado,
        CancellationToken cancellationToken = default);
}

