namespace SaludSa.Compartido.Dominio.Entidades;

/// <summary>
/// Base reusable para entidades con campos de auditoría estándar y relación requerida con Tenant de Negocio.
/// Hereda de EntidadAuditable y agrega el campo IdCompania como requerido.
/// IMPORTANTE: El campo IdCompania ahora referencia a IdTenant de CompaniaNegocio (no directamente a Compania.IdCompania).
/// Esto permite que las entidades estén asociadas a un tenant específico que representa una relación de negocio
/// entre compañías con un rol determinado.
/// </summary>
public abstract class EntidadAuditableConCompania : EntidadAuditable
{
    /// <summary>
    /// Identificador del tenant de negocio (requerido).
    /// Este campo referencia a CompaniaNegocio.IdTenant, que representa una relación de negocio
    /// entre una compañía principal, una compañía relacionada (opcional) y un rol específico.
    /// </summary>
    public Guid IdCompania { get; protected set; }

    /// <summary>
    /// Establece el tenant de negocio de la entidad.
    /// El parámetro idCompania debe ser un IdTenant válido de CompaniaNegocio.
    /// </summary>
    /// <param name="idCompania">Identificador del tenant de negocio (IdTenant de CompaniaNegocio)</param>
    protected void EstablecerCompania(Guid idCompania)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania (IdTenant) no puede ser vacío", nameof(idCompania));

        IdCompania = idCompania;
    }
}

