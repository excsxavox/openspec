using System.Collections.Generic;
using System.Text.Json.Serialization;
using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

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

    public PerfilApiService(
        IClientePerfilGrpc clientePerfilGrpc)
    {
        _clientePerfilGrpc = clientePerfilGrpc ?? throw new ArgumentNullException(nameof(clientePerfilGrpc));
    }

    /// <summary>
    /// Obtiene todos los perfiles de una compañía vía gRPC
    /// </summary>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de perfiles de la compañía</returns>
    /// <exception cref="InvalidOperationException">Se lanza cuando el servicio de Perfil API no está disponible</exception>
    public async Task<List<PerfilItemDtoLocal>> ObtenerPerfilesPorCompaniaAsync(
        Guid idCompania, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _clientePerfilGrpc.ObtenerPerfilesPorCompaniaAsync(
                idCompania, 
                cancellationToken);

            if (respuesta == null || !respuesta.Exito)
            {
                return new List<PerfilItemDtoLocal>();
            }

            var perfiles = respuesta.Perfiles
                .Select(p => MapearAGrpc(p))
                .Where(p => p != null)
                .Cast<PerfilItemDtoLocal>()
                .ToList();
            
            return perfiles;
        }
        catch (Grpc.Core.RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            throw new InvalidOperationException(
                $"El servicio de Perfil API no está disponible. Verifique que el servicio esté corriendo en la URL configurada en 'gRPC:PerfilUrl'. " +
                $"Error: {rpcEx.Status.Detail}", rpcEx);
        }
        catch (Exception ex)
        {
            throw new ErrorOperacionException("Error al obtener perfiles desde el API de Perfil.", ex);
        }
    }

    /// <summary>
    /// Mapea un PerfilRespuestaGrpc a PerfilItemDtoLocal
    /// </summary>
    /// <param name="perfilGrpc">Objeto PerfilRespuestaGrpc a mapear</param>
    /// <returns>PerfilItemDtoLocal si el mapeo es exitoso, null si los datos son inválidos</returns>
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
    /// <param name="filas">Lista de filas del Excel con IDs de perfil a validar</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de tuplas con número de fila, ID de perfil y mensaje de error para cada perfil inválido</returns>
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