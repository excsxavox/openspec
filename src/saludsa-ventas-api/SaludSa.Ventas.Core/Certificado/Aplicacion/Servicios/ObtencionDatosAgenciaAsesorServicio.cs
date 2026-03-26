using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio que obtiene datos de agencia, asesor y tipo de estructura del inmueble desde gRPC y catálogos
/// </summary>
public class ObtencionDatosAgenciaAsesorServicio : IObtencionDatosAgenciaAsesorServicio
{
    private const string CodigoCatalogoTipoEstructuras = "TIPO_ESTRUCTURAS";
    private const string CodigoCatalogoTipoEstructurasAlternativo = "tipo_estructuras";

    /// <summary>Catálogos donde puede persistirse el mismo GUID que en alta (compat. tipo bien / sinónimos de API).</summary>
    private static readonly string[] CodigosCatalogosAlternativosTipoEstructura =
    {
        "TIPO_BIEN",
        "TIPOS_BIEN",
        "TIPO_ESTRUCTURA",
        "TIPOS_ESTRUCTURA",
    };

    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de obtención de datos de agencia, asesor e inmueble
    /// </summary>
    /// <param name="servicioUsuarios">Servicio gRPC para obtener datos de lugares y usuarios</param>
    /// <param name="inmuebleRepositorio">Repositorio para obtener datos del inmueble asegurado</param>
    /// <param name="servicioCatalogos">Servicio para consultar catálogos como TIPO_ESTRUCTURAS</param>
    /// <param name="loggerEventGrid">Logger para registrar errores</param>
    public ObtencionDatosAgenciaAsesorServicio(
        IServicioUsuarios servicioUsuarios,
        IInmuebleRepositorio inmuebleRepositorio,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(string? CiudadAgencia, string? NombreAsesor, string? TipoEstructura)> ObtenerDatosAgenciaAsesorInmuebleAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        // Secuencial: tipoEstructura usa InmuebleRepositorio (DbContext), evitar concurrencia con mismo contexto
        var ciudadAgencia = await ObtenerCiudadAgenciaAsync(venta, cancellationToken);
        var nombreAsesor = await ObtenerNombreAsesorAsync(venta, cancellationToken);
        var tipoEstructura = await ObtenerTipoEstructuraInmuebleAsync(venta, cancellationToken);

        return (ciudadAgencia, nombreAsesor, tipoEstructura);
    }

    /// <summary>
    /// Obtiene el nombre del lugar (ciudad de la agencia) desde la tabla Lugar vía gRPC Usuarios
    /// </summary>
    private async Task<string?> ObtenerCiudadAgenciaAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (venta.IdLugar == Guid.Empty)
        {
            return null;
        }

        try
        {
            return await _servicioUsuarios.ObtenerNombreLugarAsync(
                venta.IdLugar, venta.IdCompania, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener ciudad de la agencia desde Lugar", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre completo del asesor que creó la venta desde UsuarioCreacion vía gRPC Usuarios
    /// </summary>
    private async Task<string?> ObtenerNombreAsesorAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(venta.UsuarioCreacion) || !Guid.TryParse(venta.UsuarioCreacion, out var idUsuario))
        {
            return null;
        }

        try
        {
            var usuarios = await _servicioUsuarios.ObtenerInformacionUsuariosAsync(
                new[] { idUsuario }, venta.IdCompania, cancellationToken);

            return usuarios.TryGetValue(idUsuario, out var info) ? info.NombreCompleto : null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre del asesor desde Usuarios", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el tipo de estructura del inmueble desde IdCatTipoBien vía catálogo TIPO_ESTRUCTURAS
    /// </summary>
    private async Task<string?> ObtenerTipoEstructuraInmuebleAsync(Venta venta, CancellationToken cancellationToken)
    {
        try
        {
            var inmueble = await _inmuebleRepositorio.ObtenerPorIdVentasAsync(
                venta.IdVentas, cancellationToken);

            if (inmueble == null || string.IsNullOrWhiteSpace(inmueble.IdCatTipoBien))
            {
                return null;
            }

            return await ResolverDescripcionTipoEstructuraAsync(inmueble.IdCatTipoBien, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener tipo de estructura del inmueble", ex);
            return null;
        }
    }

    /// <summary>
    /// Resuelve la etiqueta del select «Tipo de estructura» (TIPO_ESTRUCTURAS u homólogos) a partir de <paramref name="idCatTipoBien"/>.
    /// Usa el listado del catálogo; si no hay coincidencia (p. ej. detalle inactivo en el maestro), consulta el detalle por GUID;
    /// finalmente intenta otros maestros (TIPO_BIEN, etc.) como en el front de ventas.
    /// </summary>
    private async Task<string?> ResolverDescripcionTipoEstructuraAsync(string idCatTipoBien, CancellationToken cancellationToken)
    {
        var texto = idCatTipoBien.Trim();
        if (PareceTextoMaterialesDetalleEstructura(texto))
        {
            return null;
        }

        var catalogoPrincipal = await ObtenerCatalogoTipoEstructurasConFallbackAsync(cancellationToken);
        var desdePrincipal = IntentarCoincidirTipoEstructuraEnCatalogo(texto, catalogoPrincipal);
        if (desdePrincipal != null)
        {
            return desdePrincipal;
        }

        if (Guid.TryParse(texto, out var idDetalle))
        {
            var porId = await _servicioCatalogos.ObtenerDetalleCatalogoPorIdAsync(idDetalle, cancellationToken);
            if (porId.HasValue && !string.IsNullOrWhiteSpace(porId.Value.Valor))
            {
                var etiqueta = NormalizarDescripcionTipoEstructuraCatalogo(porId.Value.Valor);
                if (!string.IsNullOrWhiteSpace(etiqueta))
                {
                    return etiqueta;
                }
            }
        }

        foreach (var codigo in CodigosCatalogosAlternativosTipoEstructura)
        {
            var catalogoAlt = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(codigo, cancellationToken);
            var desdeAlt = IntentarCoincidirTipoEstructuraEnCatalogo(texto, catalogoAlt);
            if (desdeAlt != null)
            {
                return desdeAlt;
            }
        }

        return null;
    }

    /// <summary>
    /// Busca en variables del catálogo por IdCatalogoDetalles (GUID) o por código de variable.
    /// </summary>
    private static string? IntentarCoincidirTipoEstructuraEnCatalogo(string texto, CatalogoCompleto? catalogo)
    {
        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return null;
        }

        if (Guid.TryParse(texto, out var guid))
        {
            var porGuid = catalogo.Variables.FirstOrDefault(v =>
                v.EstaActiva &&
                v.IdCatalogoDetalles.HasValue &&
                v.IdCatalogoDetalles.Value == guid);
            if (porGuid != null)
            {
                return NormalizarDescripcionTipoEstructuraCatalogo(porGuid.Descripcion);
            }
        }

        foreach (var v in catalogo.Variables.Where(x => x.EstaActiva))
        {
            if (string.IsNullOrWhiteSpace(v.CodigoVariable))
            {
                continue;
            }

            var codVar = v.CodigoVariable.Trim();
            if (string.Equals(codVar, texto, StringComparison.OrdinalIgnoreCase))
            {
                return NormalizarDescripcionTipoEstructuraCatalogo(v.Descripcion);
            }

            if (string.Equals(NormalizarCodigoTipoEstructuraCatalogo(codVar), NormalizarCodigoTipoEstructuraCatalogo(texto), StringComparison.Ordinal))
            {
                return NormalizarDescripcionTipoEstructuraCatalogo(v.Descripcion);
            }
        }

        return null;
    }

    private async Task<CatalogoCompleto?> ObtenerCatalogoTipoEstructurasConFallbackAsync(CancellationToken cancellationToken)
    {
        var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
            CodigoCatalogoTipoEstructuras,
            cancellationToken);
        if (catalogo?.Variables != null && catalogo.Variables.Count > 0)
        {
            return catalogo;
        }

        return await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
            CodigoCatalogoTipoEstructurasAlternativo,
            cancellationToken);
    }

    /// <summary>
    /// Texto generado por <c>DetalleEstructura</c> (partes/materiales), no es etiqueta del catálogo TIPO_ESTRUCTURAS.
    /// </summary>
    private static bool PareceTextoMaterialesDetalleEstructura(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        return texto.Contains("Estructura:", StringComparison.OrdinalIgnoreCase) &&
               (texto.Contains("Paredes:", StringComparison.OrdinalIgnoreCase) ||
                texto.Contains("Techo:", StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizarCodigoTipoEstructuraCatalogo(string codigo)
    {
        return codigo.Trim().ToUpperInvariant()
            .Replace("@", string.Empty, StringComparison.Ordinal)
            .Replace("prm", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("_", string.Empty, StringComparison.Ordinal);
    }

    private static string? NormalizarDescripcionTipoEstructuraCatalogo(string? descripcion)
    {
        var d = descripcion?.Trim();
        if (string.IsNullOrWhiteSpace(d))
        {
            return null;
        }

        return PareceTextoMaterialesDetalleEstructura(d) ? null : d;
    }
}
