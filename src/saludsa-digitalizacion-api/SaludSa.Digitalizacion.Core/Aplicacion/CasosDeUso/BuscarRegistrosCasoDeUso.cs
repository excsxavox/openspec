using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Puertos.Entrada;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para buscar registros de digitalización
/// </summary>
public class BuscarRegistrosCasoDeUso
{
    private readonly IRegistroDigitalizacionRepositorio _repositorio;
    private readonly IServicioAutorizacionDigitalizacion _servicioAutorizacion;
    private readonly ILogAuditoriaRepositorio _logRepositorio;
    private readonly ILogger<BuscarRegistrosCasoDeUso> _logger;

    public BuscarRegistrosCasoDeUso(
        IRegistroDigitalizacionRepositorio repositorio,
        IServicioAutorizacionDigitalizacion servicioAutorizacion,
        ILogAuditoriaRepositorio logRepositorio,
        ILogger<BuscarRegistrosCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _servicioAutorizacion = servicioAutorizacion;
        _logRepositorio = logRepositorio;
        _logger = logger;
    }

    public async Task<Resultado<BuscarRegistrosRespuesta>> EjecutarAsync(
        BuscarRegistrosSolicitud solicitud,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar fechas obligatorias (excepto cuando hay identificación específica del cliente)
            if (string.IsNullOrWhiteSpace(solicitud.IdentificacionCliente))
            {
                if (!solicitud.FechaDesde.HasValue || !solicitud.FechaHasta.HasValue)
                {
                    var error = "Las fechas desde y hasta son obligatorias cuando no se especifica una identificación de cliente";
                    _logger.LogWarning("Búsqueda rechazada: {Error}", error);
                    
                    await RegistrarLogAuditoriaAsync(
                        idUsuario,
                        "BUSCAR",
                        "Búsqueda de registros",
                        "ERROR",
                        error,
                        System.Text.Json.JsonSerializer.Serialize(solicitud),
                        cancellationToken);

                    return Resultado<BuscarRegistrosRespuesta>.Fallo(error);
                }
            }

            // Aplicar reglas de perfil
            var (idSponsorFiltro, idAgenciaFiltro, puedeFiltrarSponsor) = 
                await _servicioAutorizacion.AplicarReglasPerfilAsync(
                    idUsuario,
                    solicitud.IdSponsor,
                    cancellationToken);

            // TODO: Obtener ID de región del usuario si aplica (similar a agencia)
            Guid? idRegionFiltro = null;

            // Si el usuario no puede filtrar por Sponsor, ignorar el Sponsor solicitado
            if (!puedeFiltrarSponsor && solicitud.IdSponsor.HasValue)
            {
                _logger.LogInformation(
                    "Usuario {IdUsuario} no puede filtrar por Sponsor. Ignorando Sponsor solicitado: {SponsorSolicitado}",
                    idUsuario, solicitud.IdSponsor);
            }

            // Realizar búsqueda
            var (registros, total) = await _repositorio.BuscarAsync(
                solicitud,
                idSponsorFiltro,
                idAgenciaFiltro,
                idRegionFiltro,
                cancellationToken);

            var dtos = registros.Select(r => new RegistroDigitalizacionDto(
                r.IdRegistro,
                r.Producto,
                r.FechaVenta,
                r.IdentificacionAsesor,
                r.NombreAsesor,
                r.IdentificacionCliente,
                r.NombreCliente,
                r.NumCertificado,
                r.Estado,
                r.CodigoDigitalizacion, // Escaneado
                r.NumeroArchivos
            )).ToList();

            var totalPaginas = (int)Math.Ceiling(total / (double)solicitud.TamañoPagina);
            var respuesta = new BuscarRegistrosRespuesta(
                dtos,
                total,
                solicitud.Pagina,
                solicitud.TamañoPagina,
                totalPaginas
            );

            // Registrar log de auditoría
            await RegistrarLogAuditoriaAsync(
                idUsuario,
                "BUSCAR",
                "Búsqueda de registros",
                "EXITO",
                $"Se encontraron {total} registros",
                System.Text.Json.JsonSerializer.Serialize(solicitud),
                cancellationToken);

            return Resultado<BuscarRegistrosRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar registros para usuario {IdUsuario}", idUsuario);
            
            await RegistrarLogAuditoriaAsync(
                idUsuario,
                "BUSCAR",
                "Búsqueda de registros",
                "ERROR",
                ex.Message,
                System.Text.Json.JsonSerializer.Serialize(solicitud),
                cancellationToken);

            return Resultado<BuscarRegistrosRespuesta>.Fallo("Error al buscar registros");
        }
    }

    private async Task RegistrarLogAuditoriaAsync(
        Guid idUsuario,
        string accion,
        string seccion,
        string resultado,
        string? mensaje,
        string? datosAfectados,
        CancellationToken cancellationToken)
    {
        try
        {
            var log = new Dominio.Entidades.LogAuditoriaDigitalizacion(
                idUsuario,
                accion,
                seccion,
                resultado,
                mensaje,
                datosAfectados);

            await _logRepositorio.CrearAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar log de auditoría");
        }
    }
}
