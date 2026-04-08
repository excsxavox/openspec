using System.Linq;
using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Usuarios
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class UsuariosGrpcClient : IUsuariosGrpcClient
{
    private const string ValorNull = "(null)";
    private const string ClaveLogIdAffinity = "IdAffinity";

    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public UsuariosGrpcClient(
        UsuariosGrpc.UsuariosGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(
        Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerLugarPorIdSolicitud
        {
            IdLugar = idLugar.ToString()
        };

        var respuesta = await _cliente.ObtenerLugarPorIdAsync(solicitud, cancellationToken: cancellationToken);

        return new LugarRespuestaDto(
            IdLugar: Guid.Parse(respuesta.IdLugar),
            IdCompania: Guid.Parse(respuesta.IdCompania),
            IdZona: Guid.Parse(respuesta.IdZona),
            IdLugarPadre: string.IsNullOrEmpty(respuesta.IdLugarPadre) ? null : Guid.Parse(respuesta.IdLugarPadre),
            CodigoLugar: respuesta.CodigoLugar,
            NombreLugar: respuesta.NombreLugar,
            Activo: respuesta.Activo,
            IdAffinity: respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity
        );
    }

    /// <inheritdoc />
    public async Task<LugarRespuestaDto?> ObtenerLugarPorIdAffinityCompletoAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
        {
            return null;
        }

        try
        {
            var solicitud = new ObtenerLugarPorIdAffinitySolicitud { IdAffinity = idAffinity };
            var respuesta = await _cliente.ObtenerLugarPorIdAffinityAsync(solicitud, cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(respuesta.IdLugar)
                || !Guid.TryParse(respuesta.IdLugar, out var idLugar)
                || idLugar == Guid.Empty
                || string.IsNullOrWhiteSpace(respuesta.IdCompania)
                || !Guid.TryParse(respuesta.IdCompania, out var idCompania)
                || string.IsNullOrWhiteSpace(respuesta.IdZona)
                || !Guid.TryParse(respuesta.IdZona, out var idZona))
            {
                return null;
            }

            Guid? idPadre = null;
            if (!string.IsNullOrWhiteSpace(respuesta.IdLugarPadre)
                && Guid.TryParse(respuesta.IdLugarPadre, out var idLp)
                && idLp != Guid.Empty)
            {
                idPadre = idLp;
            }

            return new LugarRespuestaDto(
                IdLugar: idLugar,
                IdCompania: idCompania,
                IdZona: idZona,
                IdLugarPadre: idPadre,
                CodigoLugar: respuesta.CodigoLugar,
                NombreLugar: respuesta.NombreLugar,
                Activo: respuesta.Activo,
                IdAffinity: respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Lugar no encontrado por IdAffinity (gRPC NotFound); se retorna null.",
                ex,
                new Dictionary<string, string> { { ClaveLogIdAffinity, idAffinity.ToString() } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(
        Guid idZona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerZonaPorIdSolicitud
            {
                IdZona = idZona.ToString()
            };

            var respuesta = await _cliente.ObtenerZonaPorIdAsync(solicitud, cancellationToken: cancellationToken);

            return new ZonaRespuestaDto(
                IdZona: Guid.Parse(respuesta.IdZona),
                IdCompania: Guid.Parse(respuesta.IdCompania),
                IdZonaPadre: string.IsNullOrEmpty(respuesta.IdZonaPadre) ? null : Guid.Parse(respuesta.IdZonaPadre),
                TipoZona: respuesta.TipoZona,
                NombreZona: respuesta.NombreZona,
                RutaZona: respuesta.RutaZona,
                Nivel: respuesta.Nivel,
                Activo: respuesta.Activo
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener zona por ID",
                ex,
                new Dictionary<string, string>
                {
                    { "IdZona", idZona.ToString() },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException(
                $"Error gRPC al obtener zona por ID ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreUsuarioPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
            return null;

        try
        {
            var solicitud = new ObtenerUsuarioPorIdAffinitySolicitud { IdAffinity = idAffinity };
            var respuesta = await _cliente.ObtenerUsuarioPorIdAffinityAsync(solicitud, cancellationToken: cancellationToken);
            var nombre = (respuesta.Nombre ?? string.Empty).Trim();
            var apellido = (respuesta.Apellido ?? string.Empty).Trim();
            var completo = string.Join(" ", new[] { nombre, apellido }.Where(s => s.Length > 0));
            return string.IsNullOrEmpty(completo) ? null : completo;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Usuario no encontrado por IdAffinity (gRPC NotFound); se retorna null.",
                ex,
                new Dictionary<string, string> { { ClaveLogIdAffinity, idAffinity.ToString() } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreUsuarioPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        if (idUsuario == Guid.Empty)
            return null;

        try
        {
            var solicitud = new ObtenerPorIdSolicitud { IdUsuario = idUsuario.ToString() };
            var respuesta = await _cliente.ObtenerPorIdAsync(solicitud, cancellationToken: cancellationToken);
            var nombre = (respuesta.Nombre ?? string.Empty).Trim();
            var apellido = (respuesta.Apellido ?? string.Empty).Trim();
            var completo = string.Join(" ", new[] { nombre, apellido }.Where(s => s.Length > 0));
            return string.IsNullOrEmpty(completo) ? null : completo;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Usuario no encontrado por ID (gRPC NotFound); se retorna null.",
                ex,
                new Dictionary<string, string> { { "IdUsuario", idUsuario.ToString() } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreLugarPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
            return null;

        try
        {
            var solicitud = new ObtenerLugarPorIdAffinitySolicitud { IdAffinity = idAffinity };
            var respuesta = await _cliente.ObtenerLugarPorIdAffinityAsync(solicitud, cancellationToken: cancellationToken);
            return string.IsNullOrWhiteSpace(respuesta.NombreLugar) ? null : respuesta.NombreLugar;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Lugar no encontrado por IdAffinity (gRPC NotFound); se retorna null.",
                ex,
                new Dictionary<string, string> { { ClaveLogIdAffinity, idAffinity.ToString() } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreZonaPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
            return null;

        try
        {
            var solicitud = new ObtenerZonaPorIdAffinitySolicitud { IdAffinity = idAffinity };
            var respuesta = await _cliente.ObtenerZonaPorIdAffinityAsync(solicitud, cancellationToken: cancellationToken);
            return string.IsNullOrWhiteSpace(respuesta.NombreZona) ? null : respuesta.NombreZona;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Zona no encontrada por IdAffinity (gRPC NotFound); se retorna null.",
                ex,
                new Dictionary<string, string> { { ClaveLogIdAffinity, idAffinity.ToString() } });
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ContextoZonaUsuarioDto> ObtenerContextoZonaUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerContextoZonaUsuarioSolicitud
        {
            IdUsuario = idUsuario.ToString()
        };

        var respuesta = await _cliente.ObtenerContextoZonaUsuarioAsync(solicitud, cancellationToken: cancellationToken);

        var idZona = Guid.TryParse(respuesta.IdZona, out var z) ? z : Guid.Empty;
        var idsZonasVisibles = respuesta.IdsZonasVisibles
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();

        // Pasar siempre la lista de lugares visibles (aunque vacía) para que Ventas restrinja por conjunto de lugares según zonificación
        IReadOnlyList<Guid>? idsLugaresVisibles = respuesta.IdsLugaresVisibles != null
            ? respuesta.IdsLugaresVisibles
                .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .ToList()
            : null;

        IReadOnlyList<Guid>? idsTenantsJerarquia = null;
        if (respuesta.IgnorarZonificacion)
        {
            idsTenantsJerarquia = respuesta.IdsTenantsVentasJerarquia
                .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .ToList();
        }

        return new ContextoZonaUsuarioDto(
            IdZona: idZona,
            EsUltimoNivel: respuesta.EsUltimoNivel,
            IdsZonasVisibles: idsZonasVisibles,
            IgnorarZonificacion: respuesta.IgnorarZonificacion,
            IdsLugaresVisibles: idsLugaresVisibles,
            IdsTenantsVentasJerarquia: idsTenantsJerarquia);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ObtenerIdsLugaresIncluyendoHijosAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerIdsLugaresIncluyendoHijosSolicitud
        {
            IdLugar = idLugar.ToString(),
            IdCompania = idCompania?.ToString() ?? string.Empty
        };

        var respuesta = await _cliente.ObtenerIdsLugaresIncluyendoHijosAsync(solicitud, cancellationToken: cancellationToken);
        return respuesta.IdsLugares
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> FiltrarUsuariosPorCompaniaYZonificacionAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default)
    {
        var solicitud = new FiltrarUsuariosPorCompaniaYZonificacionSolicitud
        {
            IdTenant = idTenant.ToString()
        };
        if (idLugares != null)
        {
            solicitud.IdsLugares.AddRange(idLugares.Select(g => g.ToString()));
        }

        var respuesta = await _cliente.FiltrarUsuariosPorCompaniaYZonificacionAsync(solicitud, cancellationToken: cancellationToken);
        return respuesta.IdsLugares
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .ToList();
    }

    public async Task<(int? IdAffinity, bool Encontrado, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob, Guid? IdTenant)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerIdAffinityPorCompaniaSolicitud
            {
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _cliente.ObtenerIdAffinityPorCompaniaAsync(
                solicitud,
                cancellationToken: cancellationToken);

            // Convertir 0 a null (gRPC no acepta null en int32)
            int? idAffinity = respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity;
            string? nombreCompania = string.IsNullOrEmpty(respuesta.NombreCompania) ? null : respuesta.NombreCompania;
            string? logoUrl = string.IsNullOrEmpty(respuesta.LogoUrl) ? null : respuesta.LogoUrl;
            string? nombreCarpetaBlob = string.IsNullOrWhiteSpace(respuesta.NombreCarpetaBlob) ? null : respuesta.NombreCarpetaBlob.Trim();
            Guid? idTenant = null;
            if (!string.IsNullOrWhiteSpace(respuesta.IdTenant) &&
                Guid.TryParse(respuesta.IdTenant, out var tenantParsed) &&
                tenantParsed != Guid.Empty)
            {
                idTenant = tenantParsed;
            }

            return (idAffinity, respuesta.Encontrado, nombreCompania, logoUrl, nombreCarpetaBlob, idTenant);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCompania", idCompania.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? string.Empty }
                });
            throw new ErrorOperacionException(
                $"Error gRPC al obtener IdAffinity por compañía ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCompania", idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error inesperado al obtener IdAffinity por compañía.",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<(bool Exito, string? Mensaje)> ActualizarNombreCarpetaBlobPorIdTenantAsync(
        Guid idTenant,
        string nombreCarpetaBlob,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ActualizarNombreCarpetaBlobPorIdTenantSolicitud
            {
                IdTenant = idTenant.ToString(),
                NombreCarpetaBlob = nombreCarpetaBlob
            };

            var respuesta = await _cliente.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                solicitud,
                cancellationToken: cancellationToken);

            var mensaje = string.IsNullOrEmpty(respuesta.Mensaje) ? null : respuesta.Mensaje;
            return (respuesta.Exito, mensaje);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al actualizar NombreCarpetaBlob por IdTenant",
                ex,
                new Dictionary<string, string>
                {
                    { "IdTenant", idTenant.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? string.Empty }
                });
            return (false, ex.Status.Detail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al actualizar NombreCarpetaBlob por IdTenant",
                ex,
                new Dictionary<string, string> { { "IdTenant", idTenant.ToString() } });
            return (false, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<(bool Encontrado, string? NombreCompania, string? LogoUrl, Guid? IdTenant)> ObtenerLogoUrlPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerLogoUrlPorIdAffinitySolicitud
            {
                IdAffinity = idAffinity
            };

            _loggerEventGrid.Info($"Enviando solicitud gRPC ObtenerLogoUrlPorIdAffinity. IdAffinity: {idAffinity}");

            var respuesta = await _cliente.ObtenerLogoUrlPorIdAffinityAsync(
                solicitud,
                cancellationToken: cancellationToken);

            _loggerEventGrid.Info($"Respuesta gRPC recibida - IdAffinity: {idAffinity}, Respuesta.Encontrado: {respuesta.Encontrado}, Respuesta.NombreCompania: {respuesta.NombreCompania ?? ValorNull}, Respuesta.LogoUrl: {respuesta.LogoUrl ?? ValorNull}");

            string? nombreCompania = string.IsNullOrEmpty(respuesta.NombreCompania) ? null : respuesta.NombreCompania;
            string? logoUrl = string.IsNullOrEmpty(respuesta.LogoUrl) ? null : respuesta.LogoUrl;
            Guid? idTenant = null;
            if (!string.IsNullOrWhiteSpace(respuesta.IdTenant) &&
                Guid.TryParse(respuesta.IdTenant, out var tenantParsed) &&
                tenantParsed != Guid.Empty)
            {
                idTenant = tenantParsed;
            }

            _loggerEventGrid.Info($"Valores procesados - IdAffinity: {idAffinity}, Encontrado: {respuesta.Encontrado}, NombreCompania: {nombreCompania ?? ValorNull}, LogoUrl: {logoUrl ?? ValorNull}");

            return (respuesta.Encontrado, nombreCompania, logoUrl, idTenant);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener LogoUrl por IdAffinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdAffinity, idAffinity.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? string.Empty }
                });
            throw new ErrorOperacionException(
                $"Error gRPC al obtener LogoUrl por IdAffinity ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener LogoUrl por IdAffinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdAffinity, idAffinity.ToString() }
                });
            throw new ErrorOperacionException(
                "Error inesperado al obtener LogoUrl por IdAffinity.",
                ex);
        }
    }
}
