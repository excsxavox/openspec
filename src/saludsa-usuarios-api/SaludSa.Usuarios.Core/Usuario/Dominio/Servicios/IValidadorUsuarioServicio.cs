namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para validación de usuarios
/// </summary>
public interface IValidadorUsuarioServicio
{
    /// <summary>
    /// Valida el formato de un correo electrónico
    /// </summary>
    bool ValidarFormatoCorreo(string correo);

    /// <summary>
    /// Valida que el nombre sea válido
    /// </summary>
    bool ValidarNombre(string nombre);

    /// <summary>
    /// Valida que el apellido sea válido
    /// </summary>
    bool ValidarApellido(string apellido);

    /// <summary>
    /// Valida los datos completos de un usuario
    /// </summary>
    (bool EsValido, List<string> Errores) ValidarUsuario(
        string correo,
        string nombre,
        string apellido,
        Guid idCompania);
}
