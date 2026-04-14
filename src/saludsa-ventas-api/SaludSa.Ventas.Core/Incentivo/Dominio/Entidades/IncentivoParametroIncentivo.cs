namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Relación muchos a muchos entre un incentivo y un parámetro de incentivo, sin metadatos adicionales.
/// </summary>
public class IncentivoParametroIncentivo
{
    /// <summary>Identificador del incentivo.</summary>
    public Guid IdIncentivo { get; private set; }

    /// <summary>Identificador del parámetro de incentivo.</summary>
    public Guid IdIncentivoParametros { get; private set; }

    /// <summary>
    /// Constructor para Entity Framework.
    /// </summary>
    private IncentivoParametroIncentivo()
    {
    }

    /// <summary>
    /// Crea el vínculo entre incentivo y parámetro.
    /// </summary>
    /// <param name="idIncentivo">Identificador del incentivo.</param>
    /// <param name="idIncentivoParametros">Identificador del parámetro.</param>
    public IncentivoParametroIncentivo(Guid idIncentivo, Guid idIncentivoParametros)
    {
        if (idIncentivo == Guid.Empty)
        {
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        }

        if (idIncentivoParametros == Guid.Empty)
        {
            throw new ArgumentException("El IdIncentivoParametros no puede ser un Guid vacío", nameof(idIncentivoParametros));
        }

        IdIncentivo           = idIncentivo;
        IdIncentivoParametros = idIncentivoParametros;
    }
}
