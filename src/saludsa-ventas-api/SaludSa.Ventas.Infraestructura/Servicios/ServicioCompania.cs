using Grpc.Core;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que obtiene el nombre de compañía mediante gRPC
/// </summary>
public class ServicioCompania : IServicioCompania
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdTenant = "IdTenant";

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    public ServicioCompania(
        IUsuariosGrpcClient usuariosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Resultado<string?>> ObtenerNombreCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, nombreCompania, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant, cancellationToken);

            if (!string.IsNullOrWhiteSpace(nombreCompania))
            {
                return Resultado<string?>.Exito(nombreCompania);
            }

            // Fallback: si tenemos IdAffinity pero nombre vacío (ej. RazonSocial null en BD), intentar por IdAffinity
            if (encontrado && idAffinity.HasValue)
            {
                var (encontradoPorAffinity, nombrePorAffinity, _) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(
                    idAffinity.Value, cancellationToken);
                if (encontradoPorAffinity && !string.IsNullOrWhiteSpace(nombrePorAffinity))
                {
                    return Resultado<string?>.Exito(nombrePorAffinity);
                }
            }

            if (!encontrado)
            {
                _loggerEventGrid.Warning(
                    "Compania no encontrada por IdTenant (registrar en Usuarios: CompaniaNegocio con IdTenant y Compania.RazonSocial)",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idTenant.ToString() } });
            }
            else
            {
                _loggerEventGrid.Warning(
                    "Compania encontrada pero NombreCompania vacío (completar Compania.RazonSocial en Usuarios)",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idTenant.ToString() } });
            }

            return Resultado<string?>.Exito(null);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Warning(
                "Compania no encontrada por IdTenant mediante gRPC",
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Exito(null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de compañía mediante gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Fallo(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<Resultado<ContextoSponsorDto>> ObtenerContextoSponsorAsync(
        int? idAffinity,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity.HasValue && idAffinity.Value > 0)
        {
            try
            {
                var (encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(
                    idAffinity.Value, cancellationToken);
                var dto = new ContextoSponsorDto
                {
                    LogoUrl = logoUrl ?? string.Empty,
                    NombreSponsor = nombreCompania ?? string.Empty
                };
                return Resultado<ContextoSponsorDto>.Exito(dto);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                _loggerEventGrid.Warning(
                    "Contexto sponsor no encontrado por IdAffinity",
                    new Dictionary<string, string> { { "IdAffinity", idAffinity.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Exito(new ContextoSponsorDto { LogoUrl = string.Empty, NombreSponsor = string.Empty });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener contexto sponsor por IdAffinity", ex,
                    new Dictionary<string, string> { { "IdAffinity", idAffinity.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Fallo(ex.Message);
            }
        }

        if (idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            try
            {
                var (_, _, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                    idCompania.Value, cancellationToken);
                var dto = new ContextoSponsorDto
                {
                    LogoUrl = logoUrl ?? string.Empty,
                    NombreSponsor = nombreCompania ?? string.Empty
                };
                return Resultado<ContextoSponsorDto>.Exito(dto);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                _loggerEventGrid.Warning(
                    "Contexto sponsor no encontrado por IdCompania",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idCompania.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Exito(new ContextoSponsorDto { LogoUrl = string.Empty, NombreSponsor = string.Empty });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al obtener contexto sponsor por IdCompania", ex,
                    new Dictionary<string, string> { { ClaveLogIdTenant, idCompania.Value.ToString() }, { ClaveLogMensaje, ex.Message } });
                return Resultado<ContextoSponsorDto>.Fallo(ex.Message);
            }
        }

        return Resultado<ContextoSponsorDto>.Fallo("Se requiere idAffinity o idCompania.");
    }
}
