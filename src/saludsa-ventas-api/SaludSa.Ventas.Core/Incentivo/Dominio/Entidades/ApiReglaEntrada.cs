using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa la entrada de parámetros entre una API y una regla
/// del esquema Incentivo.ApiReglaEntrada
/// </summary>
public class ApiReglaEntrada : EntidadAuditable
{
    public Guid   IdApiReglaEntrada    { get; private set; }
    public Guid   IdIncentivoApiRegla  { get; private set; }
    public Guid   IdApi                { get; private set; }
    public Guid   IdRegla              { get; private set; }
    public string ParametroApi         { get; private set; } = string.Empty;
    public string ParametroRegla       { get; private set; } = string.Empty;

    // Constructor privado para Entity Framework
    private ApiReglaEntrada() { }

    /// <summary>
    /// Constructor para crear una nueva entrada de parámetros API-Regla
    /// </summary>
    public ApiReglaEntrada(Guid idIncentivoApiRegla, Guid idApi, Guid idRegla,
        string parametroApi, string parametroRegla, string usuarioAuditoria)
    {
        if (idIncentivoApiRegla == Guid.Empty)
            throw new ArgumentException("El IdIncentivoApiRegla no puede ser un Guid vacío", nameof(idIncentivoApiRegla));
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));
        if (idRegla == Guid.Empty)
            throw new ArgumentException("El IdRegla no puede ser un Guid vacío", nameof(idRegla));
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroApi);
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroRegla);

        IdApiReglaEntrada   = Guid.NewGuid();
        IdIncentivoApiRegla = idIncentivoApiRegla;
        IdApi               = idApi;
        IdRegla             = idRegla;
        ParametroApi        = parametroApi.Trim();
        ParametroRegla      = parametroRegla.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los parámetros de la entrada API-Regla
    /// </summary>
    public void Actualizar(Guid idIncentivoApiRegla, Guid idApi, Guid idRegla,
        string parametroApi, string parametroRegla, string usuarioAuditoria)
    {
        if (idIncentivoApiRegla == Guid.Empty)
            throw new ArgumentException("El IdIncentivoApiRegla no puede ser un Guid vacío", nameof(idIncentivoApiRegla));
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));
        if (idRegla == Guid.Empty)
            throw new ArgumentException("El IdRegla no puede ser un Guid vacío", nameof(idRegla));
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroApi);
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroRegla);

        IdIncentivoApiRegla = idIncentivoApiRegla;
        IdApi               = idApi;
        IdRegla             = idRegla;
        ParametroApi        = parametroApi.Trim();
        ParametroRegla      = parametroRegla.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la entrada API-Regla
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
