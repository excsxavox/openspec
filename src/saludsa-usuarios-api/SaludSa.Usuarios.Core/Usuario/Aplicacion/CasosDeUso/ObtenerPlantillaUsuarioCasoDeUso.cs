using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la plantilla Excel de carga masiva de usuarios
/// </summary>
public class ObtenerPlantillaUsuarioCasoDeUso
{
    private readonly IServicioExcelPlantilla _servicioExcelPlantilla;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioJerarquiaZona _servicioJerarquiaZona;
    private readonly IServicioJerarquiaLugar _servicioJerarquiaLugar;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly IConstructorPlantillaUsuarioExcel _constructorPlantillaUsuarioExcel;
    private readonly ILogger<ObtenerPlantillaUsuarioCasoDeUso> _logger;

    public ObtenerPlantillaUsuarioCasoDeUso(
        IServicioExcelPlantilla servicioExcelPlantilla,
        ICatalogosGrpcClient catalogosGrpcClient,
        IServicioPerfilUsuario servicioPerfilUsuario,
        IServicioJerarquiaZona servicioJerarquiaZona,
        IServicioJerarquiaLugar servicioJerarquiaLugar,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        IConstructorPlantillaUsuarioExcel constructorPlantillaUsuarioExcel,
        ILogger<ObtenerPlantillaUsuarioCasoDeUso> logger)
    {
        _servicioExcelPlantilla = servicioExcelPlantilla ?? throw new ArgumentNullException(nameof(servicioExcelPlantilla));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _servicioJerarquiaZona = servicioJerarquiaZona ?? throw new ArgumentNullException(nameof(servicioJerarquiaZona));
        _servicioJerarquiaLugar = servicioJerarquiaLugar ?? throw new ArgumentNullException(nameof(servicioJerarquiaLugar));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _constructorPlantillaUsuarioExcel = constructorPlantillaUsuarioExcel ?? throw new ArgumentNullException(nameof(constructorPlantillaUsuarioExcel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Genera la plantilla Excel de usuarios usando datos dinámicos
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar datos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public async Task<byte[]> EjecutarAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener datos dinámicos
            var tiposIdentificacion = await ObtenerTiposIdentificacionAsync(cancellationToken);
            var perfiles = await ObtenerPerfilesAsync(idCompania, cancellationToken);
            var jerarquias = await ObtenerJerarquiasAsync(idCompania, cancellationToken);
            var (zonificacionFilas, tiposZonaPorNivel) = await ObtenerZonificacionAsync(idCompania, cancellationToken);

            // Construir configuración JSON usando el servicio de infraestructura
            var datosPlantilla = new DatosPlantillaUsuarioExcel
            {
                TiposIdentificacion = tiposIdentificacion,
                Perfiles = perfiles,
                Jerarquias = jerarquias,
                ZonificacionFilas = zonificacionFilas,
                TiposZonaPorNivel = tiposZonaPorNivel
            };

            var jsonConfig = _constructorPlantillaUsuarioExcel.ConstruirConfiguracion(datosPlantilla);

            // Generar Excel desde la configuración JSON
            var excelBytes = _servicioExcelPlantilla.GenerarExcelDesdeJson(jsonConfig);
            return excelBytes;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al generar plantilla Excel dinámica para compañía: {IdCompania}", idCompania);
            }
            throw;
        }
    }


    /// <summary>
    /// Obtiene los tipos de identificación desde el catálogo vía gRPC
    /// </summary>
    private async Task<List<(string Codigo, string Descripcion)>> ObtenerTiposIdentificacionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, cancellationToken);

            if (!respuesta.Exito)
            {
                LogError("Error al obtener tipos de identificación: {Mensaje}", respuesta.Mensaje);
                return new List<(string, string)>();
            }

            if (string.IsNullOrEmpty(respuesta.DatosJson))
            {
                LogError("Respuesta gRPC exitosa pero DatosJson está vacío");
                return new List<(string, string)>();
            }

            var catalogoCompleto = DeserializarCatalogo(respuesta.DatosJson);
            if (catalogoCompleto == null)
            {
                return new List<(string, string)>();
            }

            return ExtraerDetallesActivos(catalogoCompleto);
        }
        catch (Exception ex)
        {
            LogError(ex, "Error al obtener tipos de identificación desde el catálogo gRPC");
            return new List<(string, string)>();
        }
    }

    /// <summary>
    /// Deserializa el JSON del catálogo
    /// </summary>
    private CatalogoCompletoDto? DeserializarCatalogo(string datosJson)
    {
        var catalogoCompleto = JsonSerializer.Deserialize<CatalogoCompletoDto>(datosJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (catalogoCompleto == null)
        {
            LogError("No se pudo deserializar el catálogo completo. JSON: {Json}", datosJson);
            return null;
        }

        return catalogoCompleto;
    }

    /// <summary>
    /// Extrae los detalles activos del catálogo
    /// </summary>
    private List<(string Codigo, string Descripcion)> ExtraerDetallesActivos(CatalogoCompletoDto catalogoCompleto)
    {
        if (catalogoCompleto.Detalles == null || !catalogoCompleto.Detalles.Any())
        {
            LogError("Catálogo deserializado pero sin detalles. TotalDetalles: {Total}", catalogoCompleto.TotalDetalles);
            return new List<(string, string)>();
        }

        return catalogoCompleto.Detalles
            .Where(d => d.EstaActivo)
            .Select(d => (d.CodigoDetalle, d.Valor))
            .ToList();
    }

    /// <summary>
    /// Obtiene los perfiles por compañía vía gRPC
    /// </summary>
    private async Task<List<(string Codigo, string Descripcion)>> ObtenerPerfilesAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var perfiles = await _servicioPerfilUsuario.ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);

            if (perfiles == null || !perfiles.Any())
            {
                LogError("No se encontraron perfiles activos para la compañía: {IdCompania}", idCompania);
                return new List<(string, string)>();
            }

            return perfiles
                .Where(p => p.Activo)
                .Select(p => (p.CodigoPerfil, p.NombrePerfil))
                .ToList();
        }
        catch (Exception ex)
        {
            LogError(ex, "Error al obtener perfiles por compañía: {IdCompania}", idCompania);
            return new List<(string, string)>();
        }
    }

    /// <summary>
    /// Obtiene las jerarquías desde la tabla JerarquiaZonas
    /// </summary>
    private async Task<List<(string Codigo, string Descripcion)>> ObtenerJerarquiasAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var zonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

            if (!zonas.Any())
            {
                LogError("No se encontraron zonas activas para la compañía: {IdCompania}", idCompania);
                return new List<(string, string)>();
            }

            return ConvertirZonasEnJerarquias(zonas);
        }
        catch (Exception ex)
        {
            LogError(ex, "Error al obtener jerarquías desde JerarquiaZonas para compañía: {IdCompania}", idCompania);
            return new List<(string, string)>();
        }
    }

    /// <summary>
    /// Convierte las zonas en jerarquías con código y descripción
    /// </summary>
    private List<(string Codigo, string Descripcion)> ConvertirZonasEnJerarquias(List<JerarquiaZona> zonas)
    {
        return zonas
            .GroupBy(z => z.TipoZona)
            .OrderBy(g => g.First().Nivel)
            .Select(g => ConvertirTipoZonaEnJerarquia(g.Key))
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Convierte un tipo de zona en una tupla de jerarquía (código, descripción)
    /// </summary>
    private (string Codigo, string Descripcion) ConvertirTipoZonaEnJerarquia(string tipoZona)
    {
        var codigo = tipoZona.Length > 0 ? tipoZona.Substring(0, 1).ToUpper() : tipoZona.ToUpper();
        return (Codigo: codigo, Descripcion: tipoZona);
    }

    /// <summary>
    /// Obtiene la zonificación desde la tabla de Lugares asociados a las zonas
    /// Respetando la arquitectura hexagonal: usa los servicios de dominio
    /// Retorna las filas y los tipos de zona por nivel para las cabeceras
    /// </summary>
    private async Task<(List<List<string>> Filas, List<string> TiposZonaPorNivel)> ObtenerZonificacionAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var todasLasZonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

            if (!todasLasZonas.Any())
            {
                LogError("No se encontraron zonas activas para la compañía: {IdCompania}", idCompania);
                return (new List<List<string>>(), new List<string>());
            }

            var tiposZonaPorNivel = ObtenerTiposZonaPorNivel(todasLasZonas);
            var componentesLugar = await _servicioJerarquiaLugar.ConstruirJerarquiaPorCompaniaAsync(idCompania, cancellationToken);

            if (!componentesLugar.Any())
            {
                LogError("No se encontraron lugares activos para la compañía: {IdCompania}", idCompania);
                return (new List<List<string>>(), tiposZonaPorNivel);
            }

            var diccionarioZonas = CrearDiccionarioZonas(todasLasZonas);
            var filas = ConstruirFilasZonificacion(componentesLugar, diccionarioZonas, tiposZonaPorNivel);

            return (filas, tiposZonaPorNivel);
        }
        catch (Exception ex)
        {
            LogError(ex, "Error al obtener zonificación para compañía: {IdCompania}", idCompania);
            return (new List<List<string>>(), new List<string>());
        }
    }

    /// <summary>
    /// Obtiene los tipos de zona únicos ordenados por nivel
    /// </summary>
    private List<string> ObtenerTiposZonaPorNivel(List<JerarquiaZona> zonas)
    {
        return zonas
            .GroupBy(z => z.Nivel)
            .OrderBy(g => g.Key)
            .Select(g => g.First().TipoZona)
            .ToList();
    }

    /// <summary>
    /// Crea un diccionario de IdZona -> Zona para búsquedas rápidas
    /// </summary>
    private Dictionary<Guid, JerarquiaZona> CrearDiccionarioZonas(List<JerarquiaZona> zonas)
    {
        return zonas.ToDictionary(z => z.IdZona);
    }

    /// <summary>
    /// Construye las filas de zonificación desde los componentes de lugar
    /// </summary>
    private List<List<string>> ConstruirFilasZonificacion(
        List<ILugarComponente> componentesLugar,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel)
    {
        var resultado = new List<List<string>>();

        foreach (var componenteRaiz in componentesLugar)
        {
            ConstruirFilasDesdeLugares(componenteRaiz, resultado, diccionarioZonas, tiposZonaPorNivel, new List<(string Codigo, string Nombre, Guid IdZona)>());
        }

        return resultado;
    }

    /// <summary>
    /// Construye las filas de zonificación desde los lugares usando el patrón Composite
    /// Cada fila representa un lugar hoja con su jerarquía completa de zonas
    /// </summary>
    private void ConstruirFilasDesdeLugares(
        ILugarComponente componenteLugar,
        List<List<string>> resultado,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel,
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel)
    {
        if (!diccionarioZonas.TryGetValue(componenteLugar.IdZona, out var zona))
        {
            return;
        }

        var lugaresActuales = AgregarLugarActual(lugaresPorNivel, componenteLugar);
        var hijos = ObtenerHijosComponente(componenteLugar);

        if (!hijos.Any())
        {
            var fila = ConstruirFilaDesdeLugaresHoja(lugaresActuales, zona, diccionarioZonas, tiposZonaPorNivel);
            resultado.Add(fila);
            return;
        }

        ProcesarHijosRecursivamente(hijos, resultado, diccionarioZonas, tiposZonaPorNivel, lugaresActuales);
    }

    /// <summary>
    /// Agrega el lugar actual a la lista de lugares por nivel
    /// </summary>
    private List<(string Codigo, string Nombre, Guid IdZona)> AgregarLugarActual(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        ILugarComponente componenteLugar)
    {
        var lugaresActuales = new List<(string Codigo, string Nombre, Guid IdZona)>(lugaresPorNivel)
        {
            (componenteLugar.CodigoLugar, componenteLugar.NombreLugar, componenteLugar.IdZona)
        };
        return lugaresActuales;
    }

    /// <summary>
    /// Obtiene los hijos del componente si es Composite
    /// </summary>
    private List<ILugarComponente> ObtenerHijosComponente(ILugarComponente componenteLugar)
    {
        return componenteLugar is LugarComposite composite 
            ? composite.ObtenerHijos().ToList() 
            : new List<ILugarComponente>();
    }

    /// <summary>
    /// Procesa los hijos recursivamente
    /// </summary>
    private void ProcesarHijosRecursivamente(
        List<ILugarComponente> hijos,
        List<List<string>> resultado,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel,
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresActuales)
    {
        foreach (var hijo in hijos)
        {
            ConstruirFilasDesdeLugares(hijo, resultado, diccionarioZonas, tiposZonaPorNivel, lugaresActuales);
        }
    }

    /// <summary>
    /// Construye una fila completa desde los lugares hoja, incluyendo toda la jerarquía de zonas
    /// </summary>
    private List<string> ConstruirFilaDesdeLugaresHoja(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        JerarquiaZona zonaHoja,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel)
    {
        var lugaresPorTipoZona = MapearLugaresPorTipoZona(lugaresPorNivel, diccionarioZonas);
        return ConstruirFilaDesdeMapeo(lugaresPorTipoZona, tiposZonaPorNivel);
    }

    /// <summary>
    /// Mapea los lugares por tipo de zona usando el diccionario de zonas
    /// </summary>
    private Dictionary<string, (string Codigo, string Nombre)> MapearLugaresPorTipoZona(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas)
    {
        var lugaresPorTipoZona = new Dictionary<string, (string Codigo, string Nombre)>();

        foreach (var lugar in lugaresPorNivel)
        {
            if (!diccionarioZonas.TryGetValue(lugar.IdZona, out var zona))
            {
                continue;
            }

            if (!lugaresPorTipoZona.ContainsKey(zona.TipoZona))
            {
                lugaresPorTipoZona[zona.TipoZona] = (lugar.Codigo, lugar.Nombre);
            }
        }

        return lugaresPorTipoZona;
    }

    /// <summary>
    /// Construye la fila final desde el mapeo de lugares por tipo de zona
    /// </summary>
    private List<string> ConstruirFilaDesdeMapeo(
        Dictionary<string, (string Codigo, string Nombre)> lugaresPorTipoZona,
        List<string> tiposZonaPorNivel)
    {
        var fila = new List<string>();

        foreach (var tipoZona in tiposZonaPorNivel)
        {
            if (lugaresPorTipoZona.TryGetValue(tipoZona, out var lugar))
            {
                fila.Add(lugar.Codigo);
                fila.Add(lugar.Nombre);
            }
            else
            {
                fila.Add("");
                fila.Add("");
            }
        }

        return fila;
    }

    /// <summary>
    /// Método auxiliar para logging de errores
    /// </summary>
    private void LogError(string message, params object[] args)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(message, args);
        }
    }

    /// <summary>
    /// Método auxiliar para logging de errores con excepción
    /// </summary>
    private void LogError(Exception ex, string message, params object[] args)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(ex, message, args);
        }
    }


}

