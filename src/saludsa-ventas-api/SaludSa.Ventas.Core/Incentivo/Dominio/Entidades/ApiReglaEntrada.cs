using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa la entrada de parámetros entre una API y una regla
/// del esquema Incentivo.ApiReglaEntrada
/// </summary>
public class ApiReglaEntrada : EntidadAuditable
{
    /// <summary>Identificador único de la entrada API-Regla</summary>
    public Guid   IdApiReglaEntrada   { get; private set; }
    /// <summary>Identificador de la relación Incentivo-Api-Regla</summary>
    public Guid   IdIncentivoApiRegla { get; private set; }
    /// <summary>Nombre del parámetro en la API</summary>
    public string ParametroApi        { get; private set; } = string.Empty;
    /// <summary>Nombre del parámetro en la regla</summary>
    public string ParametroRegla      { get; private set; } = string.Empty;

    // Constructor privado para Entity Framework
    private ApiReglaEntrada() { }

    /// <summary>
    /// Constructor para crear una nueva entrada de parámetros API-Regla
    /// </summary>
    /// <param name="idIncentivoApiRegla">Identificador de la relación Incentivo-Api-Regla</param>
    /// <param name="parametroApi">Nombre del parámetro en la API</param>
    /// <param name="parametroRegla">Nombre del parámetro en la regla</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public ApiReglaEntrada(Guid idIncentivoApiRegla,
        string parametroApi, string parametroRegla, string usuarioAuditoria)
    {
        if (idIncentivoApiRegla == Guid.Empty)
            throw new ArgumentException("El IdIncentivoApiRegla no puede ser un Guid vacío", nameof(idIncentivoApiRegla));
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroApi);
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroRegla);

        IdApiReglaEntrada   = Guid.NewGuid();
        IdIncentivoApiRegla = idIncentivoApiRegla;
        ParametroApi        = parametroApi.Trim();
        ParametroRegla      = parametroRegla.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los parámetros de la entrada API-Regla
    /// </summary>
    /// <param name="idIncentivoApiRegla">Identificador de la relación Incentivo-Api-Regla</param>
    /// <param name="parametroApi">Nombre del parámetro en la API</param>
    /// <param name="parametroRegla">Nombre del parámetro en la regla</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    public void Actualizar(Guid idIncentivoApiRegla,
        string parametroApi, string parametroRegla, string usuarioAuditoria)
    {
        if (idIncentivoApiRegla == Guid.Empty)
            throw new ArgumentException("El IdIncentivoApiRegla no puede ser un Guid vacío", nameof(idIncentivoApiRegla));
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroApi);
        ArgumentException.ThrowIfNullOrWhiteSpace(parametroRegla);

        IdIncentivoApiRegla = idIncentivoApiRegla;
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
