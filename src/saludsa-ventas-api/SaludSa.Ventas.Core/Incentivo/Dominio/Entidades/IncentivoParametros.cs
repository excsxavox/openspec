using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa los parámetros de un incentivo del esquema Incentivo.IncentivoParametros
/// </summary>
public class IncentivoParametros : EntidadAuditable
{
    public Guid     IdIncentivoParametros { get; private set; }
    public Guid     IdIncentivo           { get; private set; }
    public int      IdTipoIncentivo       { get; private set; }
    public string?  Descripcion           { get; private set; }
    public string   Tipo                  { get; private set; } = string.Empty;
    public decimal  Valor                 { get; private set; }
    public string?  ParametroRegla        { get; private set; }
    public string?  CalculoExtra          { get; private set; }
    public DateOnly VigenciaDesde         { get; private set; }
    public DateOnly? VigenciaHasta        { get; private set; }
    public Guid?    RelacionId            { get; private set; }

    // Constructor privado para Entity Framework
    private IncentivoParametros() { }

    /// <summary>
    /// Constructor para crear nuevos parámetros de incentivo
    /// </summary>
    public IncentivoParametros(
        Guid     idIncentivo,
        int      idTipoIncentivo,
        string   tipo,
        decimal  valor,
        DateOnly vigenciaDesde,
        string   usuarioAuditoria,
        string?  descripcion    = null,
        string?  parametroRegla = null,
        string?  calculoExtra   = null,
        DateOnly? vigenciaHasta = null,
        Guid?    relacionId     = null)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        if (idTipoIncentivo <= 0)
            throw new ArgumentException("El IdTipoIncentivo debe ser mayor a cero", nameof(idTipoIncentivo));
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);
        if (vigenciaHasta.HasValue && vigenciaHasta.Value < vigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(vigenciaHasta));

        IdIncentivoParametros = Guid.NewGuid();
        IdIncentivo           = idIncentivo;
        IdTipoIncentivo       = idTipoIncentivo;
        Tipo                  = tipo.Trim();
        Valor                 = valor;
        VigenciaDesde         = vigenciaDesde;
        Descripcion           = descripcion?.Trim();
        ParametroRegla        = parametroRegla;
        CalculoExtra          = calculoExtra;
        VigenciaHasta         = vigenciaHasta;
        RelacionId            = relacionId;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los parámetros del incentivo
    /// </summary>
    public void Actualizar(
        Guid     idIncentivo,
        int      idTipoIncentivo,
        string   tipo,
        decimal  valor,
        DateOnly vigenciaDesde,
        string   usuarioAuditoria,
        string?  descripcion    = null,
        string?  parametroRegla = null,
        string?  calculoExtra   = null,
        DateOnly? vigenciaHasta = null,
        Guid?    relacionId     = null)
    {
        if (idIncentivo == Guid.Empty)
            throw new ArgumentException("El IdIncentivo no puede ser un Guid vacío", nameof(idIncentivo));
        if (idTipoIncentivo <= 0)
            throw new ArgumentException("El IdTipoIncentivo debe ser mayor a cero", nameof(idTipoIncentivo));
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);
        if (vigenciaHasta.HasValue && vigenciaHasta.Value < vigenciaDesde)
            throw new ArgumentException("La VigenciaHasta no puede ser anterior a la VigenciaDesde", nameof(vigenciaHasta));

        IdIncentivo     = idIncentivo;
        IdTipoIncentivo = idTipoIncentivo;
        Tipo            = tipo.Trim();
        Valor           = valor;
        VigenciaDesde   = vigenciaDesde;
        Descripcion     = descripcion?.Trim();
        ParametroRegla  = parametroRegla;
        CalculoExtra    = calculoExtra;
        VigenciaHasta   = vigenciaHasta;
        RelacionId      = relacionId;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de los parámetros del incentivo
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
