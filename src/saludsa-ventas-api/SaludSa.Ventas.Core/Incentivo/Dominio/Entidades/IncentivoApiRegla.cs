using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa la relación entre un incentivo, una API y una regla
/// del esquema Incentivo.IncentivoApiRegla
/// </summary>
public class IncentivoApiRegla : EntidadAuditable
{
    public Guid IdIncentivoApiRegla { get; private set; }
    public Guid IdIncentivo         { get; private set; }
    public Guid IdApi               { get; private set; }
    public Guid IdRegla             { get; private set; }

    // Constructor privado para Entity Framework
    private IncentivoApiRegla() { }

    /// <summary>
    /// Constructor para crear una nueva relación incentivo-API-regla
    /// </summary>
    public IncentivoApiRegla(Guid idIncentivo, Guid idApi, Guid idRegla, string usuarioAuditoria)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));
        if (idRegla == Guid.Empty)
            throw new ArgumentException("El IdRegla no puede ser un Guid vacío", nameof(idRegla));

        IdIncentivoApiRegla = Guid.NewGuid();
        IdIncentivo         = idIncentivo;
        IdApi               = idApi;
        IdRegla             = idRegla;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la relación incentivo-API-regla
    /// </summary>
    public void Actualizar(Guid idIncentivo, Guid idApi, Guid idRegla, string usuarioAuditoria)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));
        if (idRegla == Guid.Empty)
            throw new ArgumentException("El IdRegla no puede ser un Guid vacío", nameof(idRegla));

        IdIncentivo = idIncentivo;
        IdApi       = idApi;
        IdRegla     = idRegla;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la relación
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
