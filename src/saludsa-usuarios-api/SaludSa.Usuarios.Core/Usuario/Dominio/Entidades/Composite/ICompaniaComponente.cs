namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Interfaz del patrón Composite para representar compañías jerárquicas
/// </summary>
public interface ICompaniaComponente
{
    /// <summary>
    /// ID de la compañía
    /// </summary>
    Guid IdCompania { get; }

    /// <summary>
    /// Código de la compañía
    /// </summary>
    string? CodigoCompania { get; }

    /// <summary>
    /// Razón social de la compañía
    /// </summary>
    string RazonSocial { get; }

    /// <summary>
    /// Obtiene todas las compañías (incluyendo esta y sus descendientes)
    /// </summary>
    List<ICompaniaComponente> ObtenerTodasLasCompanias();

    /// <summary>
    /// Obtiene solo las compañías hoja (sin hijos)
    /// </summary>
    List<ICompaniaComponente> ObtenerCompaniasHoja();
}

