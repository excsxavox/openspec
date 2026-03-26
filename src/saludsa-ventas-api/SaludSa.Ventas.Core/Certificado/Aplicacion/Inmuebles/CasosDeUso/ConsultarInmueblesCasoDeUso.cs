using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para consultar inmuebles con filtros y paginación opcional
/// </summary>
public class ConsultarInmueblesCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarInmueblesCasoDeUso(
        IInmuebleRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de inmuebles. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<InmuebleDto>> EjecutarAsync(
        ConsultarInmueblesRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Convertir request a filtros del repositorio
        var filtros = new ConsultarInmueblesFiltros(
            IdVentas: request.IdVentas,
            IdCatTipoBien: request.IdCatTipoBien,
            IdCatProvincia: request.IdCatProvincia,
            IdCatCiudad: request.IdCatCiudad,
            Sector: request.Sector,
            CumpleValidaciones: request.CumpleValidaciones);

        var configuracionConsulta = new ConsultarConPaginacionHelper.ConfiguracionConsulta<ConsultarInmueblesFiltros>
        {
            Filtros = filtros,
            Pagina = pagina,
            TamanoPagina = tamanoPagina
        };

        var funcionesConsulta = ConsultarConPaginacionHelper.FuncionesConsultaFactory.Crear<Inmueble, InmuebleDto, ConsultarInmueblesFiltros>(
            consultarPaginado: (f, p, t, ct) => _repositorio.ConsultarAsync(f, p, t, ct),
            consultarTodos: (f, ct) => _repositorio.ConsultarTodosAsync(f, ct),
            mapearADto: MapearADto);

        var loggingContext = new ConsultarConPaginacionHelper.LoggingContext
        {
            Logger = _loggerEventGrid,
            NombreEntidad = "inmuebles"
        };

        return await ConsultarConPaginacionHelper.EjecutarConsultaAsync<Inmueble, InmuebleDto, ConsultarInmueblesFiltros>(
            configuracionConsulta: configuracionConsulta,
            funcionesConsulta: funcionesConsulta,
            loggingContext: loggingContext,
            cancellationToken: cancellationToken);
    }

    private static InmuebleDto MapearADto(Inmueble inmueble)
    {
        return new InmuebleDto(
            IdInmuebles: inmueble.IdInmuebles,
            IdVentas: inmueble.IdVentas,
            IdCatTipoBien: inmueble.IdCatTipoBien,
            IdCatProvincia: inmueble.IdCatProvincia,
            IdCatCiudad: inmueble.IdCatCiudad,
            CallePrincipal: inmueble.CallePrincipal,
            CalleSecundaria: inmueble.CalleSecundaria,
            Sector: inmueble.Sector,
            NombreConjunto: inmueble.NombreConjunto,
            NumeroManzana: inmueble.NumeroManzana,
            NumeroCasa: inmueble.NumeroCasa,
            Numeracion: inmueble.Numeracion,
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            DetalleEstructura: inmueble.DetalleEstructura,
            Activo: inmueble.Activo,
            FechaCreacion: inmueble.FechaCreacion,
            FechaModificacion: inmueble.FechaModificacion,
            FechaEliminacion: inmueble.FechaEliminacion,
            UsuarioCreacion: inmueble.UsuarioCreacion,
            UsuarioModificacion: inmueble.UsuarioModificacion,
            UsuarioEliminacion: inmueble.UsuarioEliminacion);
    }
}
