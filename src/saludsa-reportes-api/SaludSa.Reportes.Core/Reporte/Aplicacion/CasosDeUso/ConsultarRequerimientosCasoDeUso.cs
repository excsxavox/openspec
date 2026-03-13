using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar requerimientos con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarRequerimientosCasoDeUso
{
    private readonly IRequerimientosRepositorio _repositorio;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de requerimientos.
    /// </summary>
    public ConsultarRequerimientosCasoDeUso(
        IRequerimientosRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <summary>
    /// Ejecuta la consulta de requerimientos. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>> EjecutarAsync(
        ReporteRequerimientosConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            RespuestaConsultaRepositorio<ReporteRequerimientosItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarRequerimientosAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteRequerimientosExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,
                    Estados: request.Estados,
                    TiposSolicitud: request.TiposSolicitud,
                    Sponsors: request.Sponsors,
                    Usuario: request.Usuario,
                    TipoUsuario: request.TipoUsuario
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarRequerimientosParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            var mensajeContextual = $"Error al consultar requerimientos. FechaDesde: {request.FechaDesde}, FechaHasta: {request.FechaHasta}, " +
                $"Pagina: {pagina?.ToString() ?? "N/A"}, TamanoPagina: {tamanoPagina?.ToString() ?? "N/A"}";
            
            throw new InvalidOperationException(mensajeContextual, ex);
        }
    }

    /// <summary>
    /// [DIAGNÓSTICO] Ejecuta pruebas por tabla/columna para aislar el error "String to Int16".
    /// Eliminar cuando se resuelva el problema.
    /// </summary>
    public async Task<object> EjecutarDiagnosticoCastAsync(CancellationToken cancellationToken = default)
    {
        return await _repositorio.EjecutarDiagnosticoCastAsync(cancellationToken);
    }
}
