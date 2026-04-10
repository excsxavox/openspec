namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Consulta de presupuestos de incentivos (<c>Incentivos.Presupuesto</c>) para cálculos de informes.
/// </summary>
public interface IPresupuestoIncentivosConsultaRepositorio
{
    /// <summary>
    /// Obtiene <c>NumeroVendedores</c> para compañía, lugar y mes calendario; <c>null</c> si no hay fila vigente.
    /// </summary>
    Task<int?> ObtenerNumeroVendedoresAsync(
        Guid idCompania,
        Guid idLugar,
        DateOnly primerDiaMesCalendario,
        CancellationToken cancellationToken = default);
}
