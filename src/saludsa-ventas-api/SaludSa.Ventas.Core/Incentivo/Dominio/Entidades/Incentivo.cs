using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa un incentivo del esquema Incentivo.Incentivo
/// </summary>
public class Incentivo : EntidadAuditable
{
    public Guid    IdIncentivo     { get; private set; }
    public int     IdTipoIncentivo { get; private set; }
    public int     IdCompania      { get; private set; }
    public string  Codigo          { get; private set; } = string.Empty;
    public string? Descripcion     { get; private set; }

    // Constructor privado para Entity Framework
    private Incentivo() { }

    /// <summary>
    /// Constructor para crear un nuevo incentivo
    /// </summary>
    public Incentivo(int idTipoIncentivo, int idCompania, string codigo,
        string usuarioAuditoria, string? descripcion = null)
    {
        if (idTipoIncentivo <= 0)
            throw new ArgumentException("El IdTipoIncentivo debe ser mayor a cero", nameof(idTipoIncentivo));
        if (idCompania <= 0)
            throw new ArgumentException("El IdCompania debe ser mayor a cero", nameof(idCompania));
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);

        IdIncentivo     = Guid.NewGuid();
        IdTipoIncentivo = idTipoIncentivo;
        IdCompania      = idCompania;
        Codigo          = codigo.Trim();
        Descripcion     = descripcion?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del incentivo
    /// </summary>
    public void Actualizar(int idTipoIncentivo, int idCompania, string codigo,
        string usuarioAuditoria, string? descripcion = null)
    {
        if (idTipoIncentivo <= 0)
            throw new ArgumentException("El IdTipoIncentivo debe ser mayor a cero", nameof(idTipoIncentivo));
        if (idCompania <= 0)
            throw new ArgumentException("El IdCompania debe ser mayor a cero", nameof(idCompania));
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);

        IdTipoIncentivo = idTipoIncentivo;
        IdCompania      = idCompania;
        Codigo          = codigo.Trim();
        Descripcion     = descripcion?.Trim();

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
