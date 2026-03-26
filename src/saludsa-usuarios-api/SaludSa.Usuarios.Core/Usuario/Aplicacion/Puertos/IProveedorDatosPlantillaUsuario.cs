using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

public interface IProveedorDatosPlantillaUsuario
{
    Task<DatosPlantillaUsuarioExcel> ObtenerDatosAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
