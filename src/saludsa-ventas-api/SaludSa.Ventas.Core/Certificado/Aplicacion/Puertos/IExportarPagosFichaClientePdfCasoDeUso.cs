using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para exportar a PDF la misma información que devuelve GET ficha-cliente/pagos (pagos e instalmentos por IdContratoAffinity)
/// </summary>
public interface IExportarPagosFichaClientePdfCasoDeUso
{
    /// <summary>
    /// Obtiene los datos de pagos e instalmentos del contrato y genera un PDF con la misma información
    /// </summary>
    /// <param name="idContratoAffinity">ID del contrato en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido del PDF y nombre de archivo; o null si no hay datos de pagos o falla la consulta</returns>
    Task<ExportarPagosFichaClientePdfResultado?> EjecutarAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default);
}
