using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para la respuesta extendida del dashboard de métricas de ventas según perfil (gerente, vendedor, comisiona).
/// </summary>
public interface IConsultarMetricasVentasDashboardCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de métricas del dashboard para el vendedor autenticado y los códigos de componente recibidos.
    /// </summary>
    /// <param name="idVendedor">Usuario autenticado.</param>
    /// <param name="idCompania">Compañía del contexto.</param>
    /// <param name="codigosComponenteMenu">Códigos de componente del menú/perfil para resolver el bloque extendido.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Métricas con bloques opcionales de asesor o gerente.</returns>
    Task<MetricasVentasDashboardDto> EjecutarAsync(
        Guid idVendedor,
        Guid idCompania,
        IReadOnlyList<string> codigosComponenteMenu,
        CancellationToken cancellationToken = default);
}
