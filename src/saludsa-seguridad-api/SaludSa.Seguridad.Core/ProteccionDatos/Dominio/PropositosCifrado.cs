namespace SaludSa.Seguridad.Core.ProteccionDatos.Dominio;

/// <summary>
/// Constantes para Purpose Strings de Data Protection.
/// Los Purpose Strings aíslan los usos/ámbitos de cifrado por tipo de dato/escenario.
/// Esto asegura que datos cifrados con un propósito no puedan ser desencriptados con otro.
/// </summary>
public static class PropositosCifrado
{
    /// <summary>
    /// Propósito para cifrar datos de usuarios (correos, documentos, etc.)
    /// </summary>
    public const string DatosUsuario = "SaludSa.DatosUsuario";

    /// <summary>
    /// Propósito para cifrar información de ventas (datos de clientes, métodos de pago, etc.)
    /// </summary>
    public const string DatosVenta = "SaludSa.DatosVenta";

    /// <summary>
    /// Propósito para cifrar información médica/salud
    /// </summary>
    public const string DatosMedicos = "SaludSa.DatosMedicos";

    /// <summary>
    /// Propósito para cifrar información financiera (tarjetas, cuentas bancarias, etc.)
    /// </summary>
    public const string DatosFinancieros = "SaludSa.DatosFinancieros";

    /// <summary>
    /// Propósito para cifrar información de identificación personal (cédulas, pasaportes, etc.)
    /// </summary>
    public const string DatosIdentificacion = "SaludSa.DatosIdentificacion";

    /// <summary>
    /// Propósito para cifrar información de contacto (teléfonos, direcciones, etc.)
    /// </summary>
    public const string DatosContacto = "SaludSa.DatosContacto";

    /// <summary>
    /// Propósito para cifrar tokens y credenciales temporales
    /// </summary>
    public const string Tokens = "SaludSa.Tokens";

    /// <summary>
    /// Propósito para cifrar información de autenticación
    /// </summary>
    public const string Autenticacion = "SaludSa.Autenticacion";
}