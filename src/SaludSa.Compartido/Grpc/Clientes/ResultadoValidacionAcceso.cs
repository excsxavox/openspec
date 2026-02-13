namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Resultado de la validación de acceso completo
/// </summary>
public class ResultadoValidacionAcceso
{
    /// <summary>
    /// Indica si el acceso está permitido
    /// </summary>
    public bool Permitido { get; set; }

    /// <summary>
    /// Mensaje descriptivo del resultado
    /// </summary>
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>
    /// Código de error si no está permitido
    /// </summary>
    public string CodigoError { get; set; } = string.Empty;

    /// <summary>
    /// ID del usuario extraído del token (si fue válido)
    /// </summary>
    public Guid? IdUsuario { get; set; }
}
