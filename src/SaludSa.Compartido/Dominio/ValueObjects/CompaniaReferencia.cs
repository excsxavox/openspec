namespace SaludSa.Compartido.Dominio.ValueObjects;

/// <summary>
/// Value Object reutilizable para referenciar una Compañía en el sistema.
/// No representa la entidad completa, solo la referencia básica para relaciones.
/// </summary>
public class CompaniaReferencia
{
    /// <summary>
    /// Identificador único de la compañía
    /// </summary>
    public Guid IdCompania { get; private set; }

    /// <summary>
    /// Código de la compañía (ej: ANDINA, BANCO_INT)
    /// </summary>
    public string CodigoCompania { get; private set; } = string.Empty;

    /// <summary>
    /// Razón social de la compañía
    /// </summary>
    public string RazonSocial { get; private set; } = string.Empty;

    // Constructor privado para EF Core
    private CompaniaReferencia() { }

    /// <summary>
    /// Constructor para crear una referencia de compañía
    /// </summary>
    public CompaniaReferencia(Guid idCompania, string codigoCompania, string razonSocial)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));

        if (string.IsNullOrWhiteSpace(codigoCompania))
            throw new ArgumentException("El código de compañía es requerido", nameof(codigoCompania));

        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("La razón social es requerida", nameof(razonSocial));

        IdCompania = idCompania;
        CodigoCompania = codigoCompania;
        RazonSocial = razonSocial;
    }

    /// <summary>
    /// Crea una referencia de compañía desde valores existentes
    /// </summary>
    public static CompaniaReferencia Crear(Guid idCompania, string codigoCompania, string razonSocial)
    {
        return new CompaniaReferencia(idCompania, codigoCompania, razonSocial);
    }
}

