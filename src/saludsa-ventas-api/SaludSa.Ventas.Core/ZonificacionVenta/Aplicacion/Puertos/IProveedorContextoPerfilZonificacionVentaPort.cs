namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;

/// <summary>
/// Provee el contexto de perfil y códigos de rol de ventas (GERENTE, COMISIONA, VENDEDOR)
/// del usuario que opera, según ComponentesUI bajo VENTAS y Perfil API.
/// </summary>
public interface IProveedorContextoPerfilZonificacionVentaPort
{
    /// <summary>
    /// Resuelve <see cref="ContextoPerfilZonificacionVenta"/> para el usuario indicado.
    /// </summary>
    /// <param name="idUsuario">Identificador del usuario autenticado que realiza la operación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contexto; puede traer solo <see cref="ContextoPerfilZonificacionVenta.IdPerfil"/> si Menu no está disponible.</returns>
    Task<ContextoPerfilZonificacionVenta> ObtenerParaUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Identificador de perfil activo y códigos de componente hijos de VENTAS concedidos al usuario, unidos por coma.
/// </summary>
/// <param name="IdPerfil">Id del perfil activo del usuario, si existe.</param>
/// <param name="CodigoPerfil">Códigos GERENTE, COMISIONA y/o VENDEDOR presentes en sus permisos, separados por coma.</param>
public sealed record ContextoPerfilZonificacionVenta(Guid? IdPerfil, string? CodigoPerfil);
