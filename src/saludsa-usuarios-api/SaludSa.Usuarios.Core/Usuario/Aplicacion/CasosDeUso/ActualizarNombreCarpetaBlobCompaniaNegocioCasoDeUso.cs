using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Actualiza <c>NombreCarpetaBlob</c> en <c>CompaniaNegocios</c> tras aprovisionar la estructura en Blob (solo si el campo estaba vacío).
/// </summary>
public class ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso : IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso
{
    private const string UsuarioAuditoriaSistemaVentasCertificado = "Sistema-Ventas-AprovisionamientoCertificado";

    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso(ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
    }

    /// <inheritdoc />
    public async Task<(bool Exito, string? Mensaje)> EjecutarAsync(
        Guid idTenant,
        string nombreCarpetaBlob,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreCarpetaBlob))
        {
            return (false, "El nombre de carpeta Blob es requerido.");
        }

        try
        {
            var negocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idTenant, cancellationToken);
            if (negocio == null)
            {
                return (false, "CompaniaNegocio no encontrado para el IdTenant indicado.");
            }

            if (!negocio.Activo)
            {
                return (false, "CompaniaNegocio inactivo; no se actualiza NombreCarpetaBlob.");
            }

            if (!string.IsNullOrWhiteSpace(negocio.NombreCarpetaBlob))
            {
                return (true, null);
            }

            negocio.EstablecerNombreCarpetaBlob(nombreCarpetaBlob.Trim(), UsuarioAuditoriaSistemaVentasCertificado);
            await _companiaNegocioRepositorio.ActualizarAsync(negocio, cancellationToken);
            await _companiaNegocioRepositorio.GuardarCambiosAsync(cancellationToken);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
