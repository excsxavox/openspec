using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar el reporte de incentivos internacional vía <c>IConsultarIncentivosPuntosCasoDeUso</c> (base de datos).
/// Códigos soportados: <c>ResumenIncentivoPuntos</c>, <c>ResumenIncentivosInternacional</c>, <c>DetalleIncentivosInternacional</c>, <c>DetalleIncentivosInternacionalPorPersona</c>.
/// </summary>
public interface IConsultarReporteIncentivosCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta: requiere <c>FechaInicio</c> y <c>FechaFin</c>; parte el rango en meses calendario; enriquece y aplica paginación.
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
