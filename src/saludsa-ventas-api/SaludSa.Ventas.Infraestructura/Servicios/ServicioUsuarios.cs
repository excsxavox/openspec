using System.Net.Http;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioUsuarios
/// Usa exclusivamente gRPC para comunicarse con el microservicio de Usuarios
/// </summary>
public class ServicioUsuarios : IServicioUsuarios
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogIdZona = "IdZona";
    private const string ClaveLogIdLugar = "IdLugar";
    private const string ClaveLogIdUsuario = "IdUsuario";
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly UsuariosGrpc.UsuariosGrpcClient _usuariosGrpcClientDirecto;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioUsuarios(
        IUsuariosGrpcClient usuariosGrpcClient,
        UsuariosGrpc.UsuariosGrpcClient usuariosGrpcClientDirecto,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _usuariosGrpcClientDirecto = usuariosGrpcClientDirecto ?? throw new ArgumentNullException(nameof(usuariosGrpcClientDirecto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<string?> ObtenerNombreZonaAsync(
        Guid idZona,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
            return zona.NombreZona;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por gRPC", ex, new Dictionary<string, string>
            {
                { ClaveLogIdZona, idZona.ToString() },
                { ClaveLogMensaje, ex.Message }
            });
            throw;
        }
    }

    public async Task<string?> ObtenerNombreLugarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
            return lugar.NombreLugar;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener lugar por gRPC", ex, new Dictionary<string, string>
            {
                { ClaveLogIdLugar, idLugar.ToString() },
                { ClaveLogMensaje, ex.Message }
            });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreZonaPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        return await _usuariosGrpcClient
            .ObtenerNombreZonaPorIdAffinityAsync(idAffinity, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Guid?> ObtenerIdLugarPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        var detalle = await _usuariosGrpcClient
            .ObtenerLugarPorIdAffinityCompletoAsync(idAffinity, cancellationToken)
            .ConfigureAwait(false);
        return detalle?.IdLugar;
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, Guid>> ObtenerIdZonaPorIdsLugarAsync(
        IEnumerable<Guid> idsLugares,
        CancellationToken cancellationToken = default)
    {
        var idsList = idsLugares.Where(id => id != Guid.Empty).Distinct().ToList();
        var resultado = new Dictionary<Guid, Guid>();
        foreach (var idLugar in idsList)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
                resultado[idLugar] = lugar.IdZona;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener id de zona por lugar (gRPC); el lugar se excluye del mapa.",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdLugar, idLugar.ToString() },
                        { ClaveLogMensaje, ex.Message }
                    });
            }
        }

        return resultado;
    }

    public async Task<Dictionary<Guid, string>> ObtenerNombresZonasAsync(
        IEnumerable<Guid> idsZonas,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER NOMBRES ZONAS - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsZonas", idsZonas.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsZonasList = idsZonas.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsZonasList.Count == 0)
        {
            _loggerEventGrid.Info("No hay zonas para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, string>();
        }

        return await ObtenerNombresZonasPorGrpcAsync(idsZonasList, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>> ObtenerZonasConRutaAsync(
        IEnumerable<Guid> idsZonas,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        var idsZonasList = idsZonas.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idsZonasList.Count == 0)
        {
            return new Dictionary<Guid, (string?, string?)>();
        }

        return await ObtenerZonasConRutaPorGrpcAsync(idsZonasList, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>> ObtenerNombresZonasPorGrpcAsync(
        List<Guid> idsZonasList,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        foreach (var idZona in idsZonasList)
        {
            try
            {
                var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
                nombresDict[idZona] = zona.NombreZona;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener zona por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdZona, idZona.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return nombresDict;
    }

    private async Task<Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>> ObtenerZonasConRutaPorGrpcAsync(
        List<Guid> idsZonasList,
        CancellationToken cancellationToken)
    {
        var resultado = new Dictionary<Guid, (string?, string?)>();

        foreach (var idZona in idsZonasList)
        {
            try
            {
                var zona = await _usuariosGrpcClient.ObtenerZonaPorIdAsync(idZona, cancellationToken);
                var nombre = zona.NombreZona;
                var ruta = string.IsNullOrWhiteSpace(zona.RutaZona) ? null : zona.RutaZona;
                resultado[idZona] = (nombre, ruta);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener zona por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdZona, idZona.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return resultado;
    }



    public async Task<Dictionary<Guid, string>> ObtenerNombresLugaresAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER NOMBRES LUGARES - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsLugares", idsLugares.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsLugaresList = idsLugares.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsLugaresList.Count == 0)
        {
            _loggerEventGrid.Info("No hay lugares para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, string>();
        }

        return await ObtenerNombresLugaresPorGrpcAsync(idsLugaresList, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)>> ObtenerLugaresNombreEIdLugarPadreAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        var idsLugaresList = idsLugares.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idsLugaresList.Count == 0)
        {
            return new Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)>();
        }

        return await ObtenerLugaresNombreEIdLugarPadrePorGrpcAsync(idsLugaresList, cancellationToken);
    }

    private async Task<Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)>> ObtenerLugaresNombreEIdLugarPadrePorGrpcAsync(
        List<Guid> idsLugaresList,
        CancellationToken cancellationToken)
    {
        var resultado = new Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)>();

        foreach (var idLugar in idsLugaresList)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
                resultado[idLugar] = (lugar.NombreLugar, lugar.IdLugarPadre);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener lugar con padre por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdLugar, idLugar.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return resultado;
    }

    private async Task<Dictionary<Guid, string>> ObtenerNombresLugaresPorGrpcAsync(
        List<Guid> idsLugaresList,
        CancellationToken cancellationToken)
    {
        var nombresDict = new Dictionary<Guid, string>();

        foreach (var idLugar in idsLugaresList)
        {
            try
            {
                var lugar = await _usuariosGrpcClient.ObtenerLugarPorIdAsync(idLugar, cancellationToken);
                nombresDict[idLugar] = lugar.NombreLugar;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning("Error al obtener lugar por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdLugar, idLugar.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            }
        }

        return nombresDict;
    }




    /// <inheritdoc />
    public async Task<(int? IdAffinity, bool Encontrado, Guid? IdTenant)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, _, _, _, idTenant) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);
            return (idAffinity, encontrado, idTenant);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener IdAffinity por compañía mediante gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<(bool Encontrado, Guid? IdTenant)> ObtenerIdTenantPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
        {
            return (false, null);
        }

        try
        {
            var (encontrado, _, _, idTenant) = await _usuariosGrpcClient
                .ObtenerLogoUrlPorIdAffinityAsync(idAffinity, cancellationToken)
                .ConfigureAwait(false);

            if (!encontrado || !idTenant.HasValue || idTenant.Value == Guid.Empty)
            {
                return (false, null);
            }

            return (true, idTenant);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al resolver IdTenant por IdAffinity del sponsor (gRPC Usuarios)",
                ex,
                new Dictionary<string, string>
                {
                    { "IdAffinity", idAffinity.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return (false, null);
        }
    }

    /// <summary>
    /// Obtiene información de múltiples usuarios/vendedores por sus IDs mediante gRPC.
    /// Incluye Usuario (correo) para detalle en reportes e integraciones.
    /// </summary>
    public async Task<Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>> ObtenerInformacionUsuariosAsync(
        IEnumerable<Guid> idsUsuarios,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info("=== OBTENER INFORMACION USUARIOS - INICIO ===", new Dictionary<string, string>
        {
            { "TotalIdsUsuarios", idsUsuarios.Count().ToString() },
            { ClaveLogIdCompania, idCompania?.ToString() ?? "null" }
        });
        
        var idsUsuariosList = idsUsuarios.Where(id => id != Guid.Empty).Distinct().ToList();
        
        if (idsUsuariosList.Count == 0)
        {
            _loggerEventGrid.Info("No hay usuarios para consultar", new Dictionary<string, string>());
            return new Dictionary<Guid, (string?, string?, string?)>();
        }

        var usuariosDict = new Dictionary<Guid, (string?, string?, string?)>();

        // Consultar cada usuario individualmente usando gRPC
        var tareasUsuarios = idsUsuariosList.Select(async idUsuario =>
            await ObtenerInformacionUsuarioPorGrpcAsync(idUsuario, cancellationToken));

        var resultados = await Task.WhenAll(tareasUsuarios);
        foreach (var (idUsuario, info) in resultados)
        {
            usuariosDict[idUsuario] = info;
        }

        LogResumenUsuariosObtenidos(idsUsuariosList, usuariosDict);
        return usuariosDict;
    }

    private async Task<(Guid idUsuario, (string? nombreCompleto, string? numeroIdentificacion, string? usuario) info)> ObtenerInformacionUsuarioPorGrpcAsync(
        Guid idUsuario,
        CancellationToken cancellationToken)
    {
        try
        {
            var solicitud = new ObtenerPorIdSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _usuariosGrpcClientDirecto.ObtenerPorIdAsync(solicitud, cancellationToken: cancellationToken);

            if (respuesta == null)
            {
                _loggerEventGrid.Warning("Usuario no encontrado por gRPC", new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() }
                });
                return (idUsuario, ((string?)null, (string?)null, (string?)null));
            }

            var nombreCompleto = !string.IsNullOrWhiteSpace(respuesta.Nombre) && !string.IsNullOrWhiteSpace(respuesta.Apellido)
                ? $"{respuesta.Nombre} {respuesta.Apellido}".Trim()
                : null;

            var numeroIdentificacion = !string.IsNullOrWhiteSpace(respuesta.Documento)
                ? respuesta.Documento
                : null;

            var usuario = !string.IsNullOrWhiteSpace(respuesta.Correo)
                ? respuesta.Correo
                : null;

            _loggerEventGrid.Info("Usuario obtenido exitosamente por gRPC", new Dictionary<string, string>
            {
                { ClaveLogIdUsuario, idUsuario.ToString() },
                { "NombreCompleto", nombreCompleto ?? "null" },
                { "Identificacion", numeroIdentificacion ?? "null" },
                { "Usuario", usuario ?? "null" }
            });

            return (idUsuario, (nombreCompleto, numeroIdentificacion, usuario));
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error(
                "Error al obtener información de usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
        }
        
        return (idUsuario, ((string?)null, (string?)null, (string?)null));
    }

    /// <inheritdoc />
    public async Task<ContextoZonaUsuarioDto> ObtenerContextoZonaUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _usuariosGrpcClient.ObtenerContextoZonaUsuarioAsync(idUsuario, cancellationToken);
            return new ContextoZonaUsuarioDto(
                respuesta.IdZona,
                respuesta.EsUltimoNivel,
                respuesta.IdsZonasVisibles,
                respuesta.IgnorarZonificacion,
                respuesta.IdsLugaresVisibles,
                respuesta.IdsTenantsVentasJerarquia);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unimplemented || ex.StatusCode == StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "ObtenerContextoZonaUsuario no disponible en API Usuarios; se usa fallback sin zonas visibles",
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return new ContextoZonaUsuarioDto(
                Guid.Empty,
                EsUltimoNivel: true,
                IdsZonasVisibles: Array.Empty<Guid>(),
                IgnorarZonificacion: false,
                IdsLugaresVisibles: null,
                IdsTenantsVentasJerarquia: null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener contexto de zona del usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdUsuario, idUsuario.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ObtenerIdsLugaresIncluyendoHijosAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        return await _usuariosGrpcClient.ObtenerIdsLugaresIncluyendoHijosAsync(idLugar, idCompania, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ObtenerIdsLugaresExpandidosConHijosAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default)
    {
        if (idLugares == null || idLugares.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        return await _usuariosGrpcClient.FiltrarUsuariosPorCompaniaYZonificacionAsync(
            idTenant,
            idLugares,
            cancellationToken);
    }

    private void LogResumenUsuariosObtenidos(
        List<Guid> idsUsuariosList,
        Dictionary<Guid, (string?, string?, string?)> usuariosDict)
    {
        _loggerEventGrid.Info("Información de usuarios obtenida por gRPC", new Dictionary<string, string>
        {
            { "TotalUsuariosSolicitados", idsUsuariosList.Count.ToString() },
            { "TotalUsuariosObtenidos", usuariosDict.Count.ToString() },
            { "UsuariosConNombre", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item1)).ToString() },
            { "UsuariosConIdentificacion", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item2)).ToString() },
            { "UsuariosConCorreo", usuariosDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item3)).ToString() }
        });
    }
}
