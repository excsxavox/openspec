using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa una regla del esquema Incentivo.Regla
/// </summary>
public class Regla : EntidadAuditable
{
    /// <summary>Identificador único de la regla</summary>
    public Guid    IdRegla           { get; private set; }
    /// <summary>Parámetros de entrada (ej. JSON)</summary>
    public string? ParametrosEntrada { get; private set; }
    /// <summary>Parámetros de salida (ej. JSON)</summary>
    public string? ParametrosSalida  { get; private set; }
    /// <summary>Valor para el header x-stageCode en el Motor de Reglas</summary>
#pragma warning disable S1144 // Unused private types or members - Private setter required for EF Core mapping and test setup (reflection).
    public string? XStageCode { get; private set; }
#pragma warning restore S1144
    /// <summary>Valor para el header x-plan en el Motor de Reglas</summary>
#pragma warning disable S1144 // Unused private types or members - Private setter required for EF Core mapping and test setup (reflection).
    public string? XPlan { get; private set; }
#pragma warning restore S1144

    /// <summary>Inicio de vigencia de la regla (inclusive). Con <see cref="FechaFinVigencia"/> define qué regla aplica según el período.</summary>
    public DateOnly? FechaInicioVigencia { get; private set; }

    /// <summary>Fin de vigencia de la regla (inclusive); <c>null</c> indica vigencia abierta desde <see cref="FechaInicioVigencia"/>.</summary>
    public DateOnly? FechaFinVigencia { get; private set; }

    // Constructor privado para Entity Framework
    private Regla() { }

    /// <summary>
    /// Constructor para crear una nueva regla de incentivo
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="parametrosEntrada">Parámetros de entrada opcionales</param>
    /// <param name="parametrosSalida">Parámetros de salida opcionales</param>
    /// <param name="fechaInicioVigencia">Inicio de vigencia opcional</param>
    /// <param name="fechaFinVigencia">Fin de vigencia opcional; <c>null</c> = vigencia abierta</param>
    public Regla(string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null,
        DateOnly? fechaInicioVigencia = null, DateOnly? fechaFinVigencia = null)
    {
        IdRegla              = Guid.NewGuid();
        ParametrosEntrada    = parametrosEntrada;
        ParametrosSalida     = parametrosSalida;
        FechaInicioVigencia  = fechaInicioVigencia;
        FechaFinVigencia     = fechaFinVigencia;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de la regla
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    /// <param name="parametrosEntrada">Parámetros de entrada opcionales</param>
    /// <param name="parametrosSalida">Parámetros de salida opcionales</param>
    public void Actualizar(string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null)
    {
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el rango de vigencia de la regla. Use <paramref name="fechaFinVigencia"/> <c>null</c> para vigencia abierta.
    /// </summary>
    public void EstablecerVigencia(DateOnly? fechaInicioVigencia, DateOnly? fechaFinVigencia, string usuarioAuditoria)
    {
        FechaInicioVigencia = fechaInicioVigencia;
        FechaFinVigencia = fechaFinVigencia;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la regla
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
