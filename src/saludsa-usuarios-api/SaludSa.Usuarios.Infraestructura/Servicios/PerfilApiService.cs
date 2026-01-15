using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Perfil.Api.Grpc;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// DTO local para representar un perfil desde el API de Perfiles
/// </summary>
public record PerfilItemDtoLocal(
    [property: JsonPropertyName("idPerfil")]
    Guid IdPerfil,
    
    [property: JsonPropertyName("codigoPerfil")]
    string CodigoPerfil,
    
    [property: JsonPropertyName("nombrePerfil")]
    string NombrePerfil,
    
    [property: JsonPropertyName("descripcionPerfil")]
    string? DescripcionPerfil,
    
    [property: JsonPropertyName("activo")]
    bool Activo,
    
    [property: JsonPropertyName("idCompania")]
    Guid IdCompania
);

/// <summary>
/// Servicio para consultar perfiles desde el API de Perfiles vía gRPC
/// </summary>
public class PerfilApiService
{
    private readonly IClientePerfilGrpc _clientePerfilGrpc;
    private readonly ILogger<PerfilApiService> _logger;

    public PerfilApiService(
        IClientePerfilGrpc clientePerfilGrpc,
        ILogger<PerfilApiService> logger)
    {
        _clientePerfilGrpc = clientePerfilGrpc ?? throw new ArgumentNullException(nameof(clientePerfilGrpc));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene todos los perfiles de una compañía vía gRPC
    /// </summary>
    public async Task<List<PerfilItemDtoLocal>> ObtenerPerfilesPorCompaniaAsync(
        Guid idCompania, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando perfiles por compañía vía gRPC: {IdCompania}", idCompania);

            var respuesta = await _clientePerfilGrpc.ObtenerPerfilesPorCompaniaAsync(
                idCompania, 
                cancellationToken);

            if (respuesta == null || !respuesta.Exito)
            {
                var mensaje = respuesta?.Mensaje ?? "No se recibió respuesta del servicio gRPC";
                _logger.LogWarning("Error al obtener perfiles por compañía. Mensaje: {Mensaje}", mensaje);
                return new List<PerfilItemDtoLocal>();
            }

            var perfiles = respuesta.Perfiles
                .Select(p => MapearAGrpc(p))
                .Where(p => p != null)
                .ToList()!;

            _logger.LogInformation("Se obtuvieron {Count} perfiles para la compañía {IdCompania}", 
                perfiles.Count, idCompania);
            
            return perfiles;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfiles para la compañía {IdCompania} vía gRPC", idCompania);
            throw;
        }
    }

    /// <summary>
    /// Mapea un PerfilRespuestaGrpc a PerfilItemDtoLocal
    /// </summary>
    private static PerfilItemDtoLocal? MapearAGrpc(PerfilRespuestaGrpc perfilGrpc)
    {
        if (perfilGrpc == null)
        {
            return null;
        }

        if (!Guid.TryParse(perfilGrpc.IdPerfil, out var idPerfil) ||
            !Guid.TryParse(perfilGrpc.IdCompania, out var idCompania))
        {
            return null;
        }

        return new PerfilItemDtoLocal(
            IdPerfil: idPerfil,
            CodigoPerfil: perfilGrpc.CodigoPerfil,
            NombrePerfil: perfilGrpc.NombrePerfil,
            DescripcionPerfil: string.IsNullOrWhiteSpace(perfilGrpc.DescripcionPerfil) 
                ? null 
                : perfilGrpc.DescripcionPerfil,
            Activo: perfilGrpc.Activo,
            IdCompania: idCompania
        );
    }

    /// <summary>
    /// Valida que los IDs de perfil del Excel existan y estén activos en la compañía
    /// </summary>
    public async Task<List<(int Fila, Guid IdPerfil, string Mensaje)>> ValidarIdsPerfilAsync(
        List<FilaCargaMasivaDto> filas,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var errores = new List<(int Fila, Guid IdPerfil, string Mensaje)>();

        // Obtener todos los perfiles de la compañía
        var perfiles = await ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);
        var idsPerfilValidos = perfiles
            .Where(p => p.Activo) // Solo perfiles activos
            .Select(p => p.IdPerfil)
            .ToHashSet();

        // Validar cada fila
        foreach (var fila in filas)
        {
            if (!fila.IdPerfil.HasValue || fila.IdPerfil.Value == Guid.Empty)
            {
                continue; // Si no tiene ID de perfil, se valida en otro lugar
            }

            if (!idsPerfilValidos.Contains(fila.IdPerfil.Value))
            {
                errores.Add((
                    fila.NumeroFila,
                    fila.IdPerfil.Value,
                    $"El ID de perfil '{fila.IdPerfil.Value}' no existe o no está activo en la compañía"
                ));
            }
        }

        return errores;
    }
}