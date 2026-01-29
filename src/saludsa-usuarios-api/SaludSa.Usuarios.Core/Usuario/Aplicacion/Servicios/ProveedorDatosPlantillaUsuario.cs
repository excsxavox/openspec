using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;

public class ProveedorDatosPlantillaUsuario : IProveedorDatosPlantillaUsuario
{
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioJerarquiaLugar _servicioJerarquiaLugar;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveIdCompania = "IdCompania";

    private static readonly JsonSerializerOptions JsonOptionsCaseInsensitive = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    public ProveedorDatosPlantillaUsuario(
        ICatalogosGrpcClient catalogosGrpcClient,
        IServicioPerfilUsuario servicioPerfilUsuario,
        IServicioJerarquiaLugar servicioJerarquiaLugar,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _servicioPerfilUsuario = servicioPerfilUsuario ?? throw new ArgumentNullException(nameof(servicioPerfilUsuario));
        _servicioJerarquiaLugar = servicioJerarquiaLugar ?? throw new ArgumentNullException(nameof(servicioJerarquiaLugar));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<DatosPlantillaUsuarioExcel> ObtenerDatosAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        var tiposIdentificacion = await ObtenerTiposIdentificacionAsync(cancellationToken);
        var perfiles = await ObtenerPerfilesAsync(idCompania, cancellationToken);
        var jerarquias = await ObtenerJerarquiasAsync(idCompania, cancellationToken);
        var (zonificacionFilas, tiposZonaPorNivel) = await ObtenerZonificacionAsync(idCompania, cancellationToken);

        return new DatosPlantillaUsuarioExcel
        {
            TiposIdentificacion = tiposIdentificacion,
            Perfiles = perfiles,
            Jerarquias = jerarquias,
            ZonificacionFilas = zonificacionFilas,
            TiposZonaPorNivel = tiposZonaPorNivel
        };
    }

    private async Task<List<(string Codigo, string Descripcion)>> ObtenerTiposIdentificacionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                "TIPOS_IDENTIFICACION",
                null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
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
            _loggerEventGrid.Error("Error al obtener tipos de identificación desde el catálogo gRPC", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "ObtenerTiposIdentificacion" }
            });
            return new List<(string, string)>();
        }
    }

    private CatalogoCompletoDto? DeserializarCatalogo(string datosJson)
    {
        try
        {
            return JsonSerializer.Deserialize<CatalogoCompletoDto>(datosJson, JsonOptionsCaseInsensitive);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error("Error al deserializar JSON del catálogo", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "DeserializarCatalogo" },
                { "DatosJson", datosJson.Substring(0, Math.Min(200, datosJson.Length)) }
            });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al deserializar catálogo", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "DeserializarCatalogo" }
            });
            return null;
        }
    }

    private static List<(string Codigo, string Descripcion)> ExtraerDetallesActivos(CatalogoCompletoDto catalogoCompleto)
    {
        if (catalogoCompleto.Detalles == null || catalogoCompleto.Detalles.Count == 0)
        {
            return new List<(string, string)>();
        }

        return catalogoCompleto.Detalles
            .Where(d => d.Activo)
            .Select(d => (d.Codigo, d.Valor))
            .ToList();
    }

    private async Task<List<(string Codigo, string Descripcion)>> ObtenerPerfilesAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var perfiles = await _servicioPerfilUsuario.ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);

            if (perfiles == null || perfiles.Count == 0)
            {
                return new List<(string, string)>();
            }

            return perfiles
                .Where(p => p.Activo)
                .Select(p => (p.IdPerfil.ToString(), p.NombrePerfil))
                .ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener perfiles por compañía", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "ObtenerPerfiles" },
                { ClaveIdCompania, idCompania.ToString() }
            });
            return new List<(string, string)>();
        }
    }

    private async Task<List<(Guid IdZona, string TipoZona, string NombreZona)>> ObtenerJerarquiasAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var zonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

            if (zonas.Count == 0)
            {
                return new List<(Guid, string, string)>();
            }

            return ConvertirZonasEnJerarquias(zonas);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener jerarquías desde JerarquiaZonas para compañía", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "ObtenerJerarquias" },
                { ClaveIdCompania, idCompania.ToString() }
            });
            return new List<(Guid, string, string)>();
        }
    }

    private static List<(Guid IdZona, string TipoZona, string NombreZona)> ConvertirZonasEnJerarquias(List<JerarquiaZona> zonas)
    {
        // Agrupar por nivel en lugar de por TipoZona para obtener todas las zonas de cada nivel
        // Si hay múltiples zonas en el mismo nivel, tomamos la primera
        return zonas
            .GroupBy(z => z.Nivel)
            .OrderBy(g => g.Key)
            .Select(g => 
            {
                var primeraZona = g.First();
                return (IdZona: primeraZona.IdZona, TipoZona: primeraZona.TipoZona, NombreZona: primeraZona.NombreZona);
            })
            .ToList();
    }

    private async Task<(List<List<string>> Filas, List<string> TiposZonaPorNivel)> ObtenerZonificacionAsync(
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            var todasLasZonas = await _jerarquiaZonaRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

            if (todasLasZonas.Count == 0)
            {
                return (new List<List<string>>(), new List<string>());
            }

            var tiposZonaPorNivel = ObtenerTiposZonaPorNivel(todasLasZonas);
            var componentesLugar = await _servicioJerarquiaLugar
                .ConstruirJerarquiaPorCompaniaAsync(idCompania, cancellationToken);

            if (componentesLugar.Count == 0)
            {
                return (new List<List<string>>(), tiposZonaPorNivel);
            }

            var diccionarioZonas = CrearDiccionarioZonas(todasLasZonas);
            var filas = ConstruirFilasZonificacion(componentesLugar, diccionarioZonas, tiposZonaPorNivel);

            return (filas, tiposZonaPorNivel);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zonificación para compañía", ex, new Dictionary<string, string>
            {
                { ClaveAccion, "ObtenerZonificacion" },
                { ClaveIdCompania, idCompania.ToString() }
            });
            return (new List<List<string>>(), new List<string>());
        }
    }

    private static List<string> ObtenerTiposZonaPorNivel(List<JerarquiaZona> zonas)
    {
        // Obtener los tipos de zona por nivel para las cabeceras
        // Usamos TipoZona si está disponible, sino usamos el nombre de la zona
        return zonas
            .GroupBy(z => z.Nivel)
            .OrderBy(g => g.Key)
            .Select(g => 
            {
                var primeraZona = g.First();
                // Si TipoZona está vacío o null, usar NombreZona como fallback
                return !string.IsNullOrWhiteSpace(primeraZona.TipoZona) 
                    ? primeraZona.TipoZona 
                    : primeraZona.NombreZona;
            })
            .ToList();
    }

    private static Dictionary<Guid, JerarquiaZona> CrearDiccionarioZonas(List<JerarquiaZona> zonas)
    {
        return zonas.ToDictionary(z => z.IdZona);
    }

    private List<List<string>> ConstruirFilasZonificacion(
        List<ILugarComponente> componentesLugar,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel)
    {
        var resultado = new List<List<string>>();

        foreach (var componenteRaiz in componentesLugar)
        {
            ConstruirFilasDesdeLugares(
                componenteRaiz,
                resultado,
                diccionarioZonas,
                tiposZonaPorNivel,
                new List<(string Codigo, string Nombre, Guid IdZona)>());
        }

        return resultado;
    }

    private void ConstruirFilasDesdeLugares(
        ILugarComponente componenteLugar,
        List<List<string>> resultado,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel,
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel)
    {
        if (!diccionarioZonas.TryGetValue(componenteLugar.IdZona, out _))
        {
            return;
        }

        var lugaresActuales = AgregarLugarActual(lugaresPorNivel, componenteLugar);
        var hijos = ObtenerHijosComponente(componenteLugar);

        if (hijos.Count == 0)
        {
            var fila = ConstruirFilaDesdeLugaresHoja(lugaresActuales, diccionarioZonas, tiposZonaPorNivel);
            resultado.Add(fila);
            return;
        }

        ProcesarHijosRecursivamente(hijos, resultado, diccionarioZonas, tiposZonaPorNivel, lugaresActuales);
    }

    private static List<(string Codigo, string Nombre, Guid IdZona)> AgregarLugarActual(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        ILugarComponente componenteLugar)
    {
        var lugaresActuales = new List<(string Codigo, string Nombre, Guid IdZona)>(lugaresPorNivel)
        {
            (componenteLugar.CodigoLugar, componenteLugar.NombreLugar, componenteLugar.IdZona)
        };
        return lugaresActuales;
    }

    private static List<ILugarComponente> ObtenerHijosComponente(ILugarComponente componenteLugar)
    {
        return componenteLugar is LugarComposite composite
            ? composite.ObtenerHijos().ToList()
            : new List<ILugarComponente>();
    }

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

    private static List<string> ConstruirFilaDesdeLugaresHoja(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel)
    {
        // Mapear lugares por IdZona usando el orden de niveles
        // Cada lugar en lugaresPorNivel corresponde a un nivel específico en la jerarquía
        var lugaresPorIdZona = MapearLugaresPorIdZona(lugaresPorNivel, diccionarioZonas);
        return ConstruirFilaDesdeMapeoPorNivel(lugaresPorIdZona, lugaresPorNivel, diccionarioZonas, tiposZonaPorNivel);
    }

    private static Dictionary<Guid, (string Codigo, string Nombre)> MapearLugaresPorIdZona(
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas)
    {
        var lugaresPorIdZona = new Dictionary<Guid, (string Codigo, string Nombre)>();

        foreach (var lugar in lugaresPorNivel)
        {
            if (!diccionarioZonas.TryGetValue(lugar.IdZona, out _))
            {
                continue;
            }

            // Usar IdZona como clave principal
            lugaresPorIdZona[lugar.IdZona] = (lugar.Codigo, lugar.Nombre);
        }

        return lugaresPorIdZona;
    }

    private static List<string> ConstruirFilaDesdeMapeoPorNivel(
        Dictionary<Guid, (string Codigo, string Nombre)> lugaresPorIdZona,
        List<(string Codigo, string Nombre, Guid IdZona)> lugaresPorNivel,
        Dictionary<Guid, JerarquiaZona> diccionarioZonas,
        List<string> tiposZonaPorNivel)
    {
        var fila = new List<string>();
        
        // Mapear lugares por nivel real usando IdZona como identificador único
        // Cada lugar en lugaresPorNivel corresponde a un nivel específico en la jerarquía
        var lugaresPorNivelReal = new Dictionary<int, (string Codigo, string Nombre)>();
        foreach (var lugar in lugaresPorNivel)
        {
            if (diccionarioZonas.TryGetValue(lugar.IdZona, out var zona))
            {
                // Usar el nivel como clave, pero solo si no existe ya (evitar sobrescribir)
                if (!lugaresPorNivelReal.ContainsKey(zona.Nivel))
                {
                    lugaresPorNivelReal[zona.Nivel] = (lugar.Codigo, lugar.Nombre);
                }
            }
        }
        
        // Obtener los niveles ordenados de todas las zonas disponibles para saber el orden correcto
        var nivelesOrdenados = diccionarioZonas.Values
            .Select(z => z.Nivel)
            .Distinct()
            .OrderBy(n => n)
            .Take(tiposZonaPorNivel.Count)
            .ToList();
        
        // Para cada nivel esperado, buscar el lugar correspondiente
        foreach (var nivel in nivelesOrdenados)
        {
            if (lugaresPorNivelReal.TryGetValue(nivel, out var lugar))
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
}
