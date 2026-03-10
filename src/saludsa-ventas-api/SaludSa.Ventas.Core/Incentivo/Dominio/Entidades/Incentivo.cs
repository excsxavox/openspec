using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa un incentivo del esquema Incentivo.Incentivo
/// </summary>
public class Incentivo : EntidadAuditableConCompania
{
    public Guid    IdIncentivo     { get; private set; }
    public string  Codigo          { get; private set; } = string.Empty;
    public string? Descripcion     { get; private set; }

    // Constructor privado para Entity Framework
    private Incentivo() { }

    /// <summary>
    /// Constructor para crear un nuevo incentivo
    /// </summary>
    /// <param name="idCompania">Identificador de la compañía (tenant de negocio)</param>
    /// <param name="codigo">Código del incentivo</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="descripcion">Descripción opcional</param>
    public Incentivo(Guid idCompania, string codigo,
        string usuarioAuditoria, string? descripcion = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser un Guid vacío", nameof(idCompania));
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);

        IdIncentivo = Guid.NewGuid();
        EstablecerCompania(idCompania);
        Codigo      = codigo.Trim();
        Descripcion = descripcion?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del incentivo
    /// </summary>
    /// <param name="idCompania">Identificador de la compañía (tenant de negocio)</param>
    /// <param name="codigo">Código del incentivo</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    /// <param name="descripcion">Descripción opcional</param>
    public void Actualizar(Guid idCompania, string codigo,
        string usuarioAuditoria, string? descripcion = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser un Guid vacío", nameof(idCompania));
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);

        EstablecerCompania(idCompania);
        Codigo      = codigo.Trim();
        Descripcion = descripcion?.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del incentivo
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
