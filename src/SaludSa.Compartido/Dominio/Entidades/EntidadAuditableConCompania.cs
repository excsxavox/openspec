namespace SaludSa.Compartido.Dominio.Entidades;

/// <summary>
/// Base reusable para entidades con campos de auditoría estándar y relación requerida con Compañía.
/// Hereda de EntidadAuditable y agrega el campo IdCompania como requerido.
/// </summary>
public abstract class EntidadAuditableConCompania : EntidadAuditable
{
    /// <summary>
    /// Identificador de la compañía (requerido)
    /// </summary>
    public Guid IdCompania { get; protected set; }

    /// <summary>
    /// Establece la compañía de la entidad
    /// </summary>
    /// <param name="idCompania">Identificador de la compañía</param>
    protected void EstablecerCompania(Guid idCompania)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));

        IdCompania = idCompania;
    }
}

