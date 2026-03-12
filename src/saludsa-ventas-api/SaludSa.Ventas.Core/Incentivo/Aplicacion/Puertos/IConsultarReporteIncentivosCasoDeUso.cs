using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar el reporte de incentivos (resumen orquestado).
/// Resuelve filtros, llama al orquestador, aplica paginación y devuelve la respuesta lista para el controlador.
/// </summary>
public interface IConsultarReporteIncentivosCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta del reporte de incentivos: prepara data para el orquestador, paginación y respuesta.
    /// </summary>
    /// <param name="companiaId">Identificador de la compañía.</param>
    /// <param name="codigoIncentivo">Código del incentivo (ej. ResumenIncentivosInternacional).</param>
    /// <param name="contexto">Contexto con fechas, idLugar, vendedores y paginación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con datos (paginados o completos) lista para RespuestaDesdeRepositorio.</returns>
    Task<RespuestaConsultaRepositorio<Dictionary<string, object?>>> EjecutarAsync(
        string companiaId,
        string codigoIncentivo,
        ContextoReporteIncentivosDto contexto,
        CancellationToken cancellationToken = default);
}
