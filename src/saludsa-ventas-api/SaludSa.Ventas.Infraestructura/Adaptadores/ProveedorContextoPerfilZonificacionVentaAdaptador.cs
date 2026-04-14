using Grpc.Core;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Obtiene el perfil activo y los códigos GERENTE/COMISIONA/VENDEDOR asignados al usuario
/// cruzando Perfil API (ComponentesUI del perfil) con Menu (jerarquía bajo VENTAS).
/// </summary>
public sealed class ProveedorContextoPerfilZonificacionVentaAdaptador : IProveedorContextoPerfilZonificacionVentaPort
{
    private const string ClaveLogMensaje = "Mensaje";

    private readonly PerfilGrpc.PerfilGrpcClient _perfilGrpc;
    private readonly MenuGrpc.MenuGrpcClient? _menuGrpc;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el adaptador con clientes gRPC de Perfil y opcionalmente Menu.
    /// </summary>
    /// <param name="perfilGrpc">Cliente gRPC de Perfil (requerido).</param>
    /// <param name="menuGrpc">Cliente gRPC de Menu; si es null solo se expone <see cref="ContextoPerfilZonificacionVenta.IdPerfil"/>.</param>
    /// <param name="logger">Logger de aplicación.</param>
    public ProveedorContextoPerfilZonificacionVentaAdaptador(
        PerfilGrpc.PerfilGrpcClient perfilGrpc,
        MenuGrpc.MenuGrpcClient? menuGrpc,
        ILoggerPort logger)
    {
        _perfilGrpc = perfilGrpc ?? throw new ArgumentNullException(nameof(perfilGrpc));
        _menuGrpc = menuGrpc;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ContextoPerfilZonificacionVenta> ObtenerParaUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        if (idUsuario == Guid.Empty)
        {
            return new ContextoPerfilZonificacionVenta(null, null);
        }

        try
        {
            var solicitudPerfil = new ObtenerComponentesUIUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                SoloAsignadosVisiblesEnPerfil = true
            };

            var respuestaPerfil = await _perfilGrpc.ObtenerComponentesUIUsuarioAsync(
                solicitudPerfil,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            if (!respuestaPerfil.TienePerfil)
            {
                return new ContextoPerfilZonificacionVenta(null, null);
            }

            Guid? idPerfil = Guid.TryParse(respuestaPerfil.IdPerfil, out var idPerfilGuid)
                ? idPerfilGuid
                : null;

            var idsComponentesUsuario = respuestaPerfil.IdComponentesUi
                .Where(id => Guid.TryParse(id, out _))
                .Select(Guid.Parse)
                .ToHashSet();

            if (_menuGrpc == null || idsComponentesUsuario.Count == 0)
            {
                return new ContextoPerfilZonificacionVenta(idPerfil, null);
            }

            var codigoPerfil = await ConstruirCodigoPerfilVentasAsync(
                idsComponentesUsuario,
                cancellationToken).ConfigureAwait(false);

            return new ContextoPerfilZonificacionVenta(idPerfil, codigoPerfil);
        }
        catch (RpcException ex)
        {
            _logger.Error(
                "Error gRPC al resolver contexto de perfil para zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdUsuario", idUsuario.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return new ContextoPerfilZonificacionVenta(null, null);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al resolver contexto de perfil para zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdUsuario", idUsuario.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return new ContextoPerfilZonificacionVenta(null, null);
        }
    }

    private async Task<string?> ConstruirCodigoPerfilVentasAsync(
        HashSet<Guid> idsComponentesUsuario,
        CancellationToken cancellationToken)
    {
        var respuestaVentas = await _menuGrpc!.ObtenerComponentePorCodigoAsync(
            new ObtenerComponentePorCodigoSolicitud
            {
                Codigo = ZonificacionVentaComponenteUiVentasConstantes.CodigoComponenteRaizVentas
            },
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (respuestaVentas?.Componente == null
            || string.IsNullOrWhiteSpace(respuestaVentas.Componente.Id)
            || !Guid.TryParse(respuestaVentas.Componente.Id, out var idRaizVentas))
        {
            return null;
        }

        var idRaizStr = idRaizVentas.ToString();
        var idsParaConsultar = idsComponentesUsuario.ToList();
        var solicitudComponentes = new ObtenerComponentesSolicitud();
        foreach (var id in idsParaConsultar)
        {
            solicitudComponentes.Ids.Add(id.ToString());
        }

        var detalleComponentes = await _menuGrpc.ObtenerComponentesAsync(
            solicitudComponentes,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (detalleComponentes?.Componentes == null || detalleComponentes.Componentes.Count == 0)
        {
            return null;
        }

        var codigosEncontrados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in detalleComponentes.Componentes)
        {
            if (!c.Activo
                || string.IsNullOrWhiteSpace(c.Codigo)
                || string.IsNullOrWhiteSpace(c.IdPadre)
                || string.IsNullOrWhiteSpace(c.Id)
                || !Guid.TryParse(c.Id, out var idComponente)
                || !string.Equals(c.IdPadre, idRaizStr, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!idsComponentesUsuario.Contains(idComponente))
            {
                continue;
            }

            var cod = c.Codigo.Trim();
            if (string.Equals(cod, ZonificacionVentaComponenteUiVentasConstantes.CodigoGerente, StringComparison.OrdinalIgnoreCase)
                || string.Equals(cod, ZonificacionVentaComponenteUiVentasConstantes.CodigoComisiona, StringComparison.OrdinalIgnoreCase)
                || string.Equals(cod, ZonificacionVentaComponenteUiVentasConstantes.CodigoVendedor, StringComparison.OrdinalIgnoreCase))
            {
                codigosEncontrados.Add(cod.ToUpperInvariant());
            }
        }

        if (codigosEncontrados.Count == 0)
        {
            return null;
        }

        return string.Join(
            ',',
            OrdenCodigosPerfilVentas.Where(codigosEncontrados.Contains));
    }

    private static readonly string[] OrdenCodigosPerfilVentas =
    {
        ZonificacionVentaComponenteUiVentasConstantes.CodigoGerente,
        ZonificacionVentaComponenteUiVentasConstantes.CodigoComisiona,
        ZonificacionVentaComponenteUiVentasConstantes.CodigoVendedor
    };
}
