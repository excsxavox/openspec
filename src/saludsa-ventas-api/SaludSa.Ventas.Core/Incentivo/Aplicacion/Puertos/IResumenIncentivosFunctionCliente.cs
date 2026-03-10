using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para llamar a la API/Function de resumen de incentivos.
/// </summary>
public interface IResumenIncentivosFunctionCliente
{
    /// <summary>
    /// Obtiene el resumen de datos (ventas, etc.) desde la API/Function.
    /// </summary>
    /// <param name="ruta">Ruta relativa (ej. api/resumen-incentivos)</param>
    /// <param name="body">Cuerpo del request (usuario, perfil, fecha, companiaId, parametros)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros como diccionarios clave-valor</returns>
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ObtenerResumenAsync(
        string ruta,
        ResumenIncentivosApiRequestBody body,
        CancellationToken cancellationToken = default);
}
