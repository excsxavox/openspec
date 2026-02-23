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
    /// Resuelve la descripción del tipo de estructura buscando en el catálogo TIPO_ESTRUCTURAS por GUID o código
    /// </summary>
    private async Task<string?> ResolverDescripcionTipoEstructuraAsync(string idCatTipoBien, CancellationToken cancellationToken)
    {
        var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
            "TIPO_ESTRUCTURAS", cancellationToken);

        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return null;
        }

        if (Guid.TryParse(idCatTipoBien, out var guidTipoBien))
        {
            var variablePorGuid = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidTipoBien);

            if (variablePorGuid != null)
            {
                return variablePorGuid.Descripcion;
            }
        }

        var codigoNormalizado = idCatTipoBien.Trim().ToUpperInvariant();
        var variable = catalogo.Variables
            .FirstOrDefault(v => v.EstaActiva &&
                v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase));

        return variable?.Descripcion;
    }
}
