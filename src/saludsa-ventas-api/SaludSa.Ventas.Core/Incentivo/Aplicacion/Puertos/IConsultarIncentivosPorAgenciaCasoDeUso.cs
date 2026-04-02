using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar incentivos por agencia.
/// </summary>
public interface IConsultarIncentivosPorAgenciaCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de incentivos por agencia mediante la cadena de flujo por cliente (IdAffinity) y la cadena de tabla que corresponda.
    /// </summary>
    /// <param name="solicitud">Filtros sponsor (idTenant), periodo, región, zona, agencia, rango de fechas; compañía y paginación opcionales.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con filas de la tabla (mensuales y totales) para <c>RespuestaDesdeRepositorio</c>.</returns>
    Task<RespuestaConsultaRepositorio<FilaTablaIncentivosPorAgenciaDto>> EjecutarAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken = default);
}
