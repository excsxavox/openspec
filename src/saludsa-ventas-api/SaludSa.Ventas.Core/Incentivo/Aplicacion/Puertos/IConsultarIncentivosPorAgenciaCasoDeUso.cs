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
    /// <returns>Tabla (con paginación opcional en <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.Filas"/> / <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.Paginado"/>)
    /// y ventas primera cuota CUB por mes del periodo.</returns>
    Task<ConsultarIncentivosPorAgenciaConsultaSalidaDto> EjecutarAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken = default);
}
