namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Enumeración de tipos de usuario
/// </summary>
public enum TipoUsuario
{
    /// <summary>
    /// Usuario interno de la organización
    /// </summary>
    Interno = 1,

    /// <summary>
    /// Usuario externo (clientes, proveedores)
    /// </summary>
    Externo = 2
}
