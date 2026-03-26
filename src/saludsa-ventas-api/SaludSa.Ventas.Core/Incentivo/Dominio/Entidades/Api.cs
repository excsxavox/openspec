using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa una API del esquema Incentivo.Api
/// </summary>
public class Api : EntidadAuditable
{
    /// <summary>Identificador único de la API</summary>
    public Guid    IdApi             { get; private set; }
    /// <summary>Ruta de la API</summary>
    public string  Ruta              { get; private set; } = string.Empty;
    /// <summary>Tipo: query, mutation</summary>
    public string  Tipo              { get; private set; } = string.Empty;
    /// <summary>Parámetros de entrada</summary>
    public string? ParametrosEntrada { get; private set; }
    /// <summary>Parámetros de salida</summary>
    public string? ParametrosSalida  { get; private set; }
    /// <summary>Query o mutation GraphQL (cuando Tipo es query/mutation)</summary>
    public string? Query             { get; private set; }

    // Constructor privado para Entity Framework
    private Api() { }

    /// <summary>
    /// Constructor para crear una nueva API
    /// </summary>
    /// <param name="ruta">Ruta de la API</param>
    /// <param name="tipo">Tipo (query, mutation)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="parametrosEntrada">Parámetros de entrada opcionales</param>
    /// <param name="parametrosSalida">Parámetros de salida opcionales</param>
    /// <param name="query">Query o mutation GraphQL (opcional)</param>
    public Api(string ruta, string tipo, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null, string? query = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);

        IdApi             = Guid.NewGuid();
        Ruta              = ruta.Trim();
        Tipo              = tipo.Trim();
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;
        Query             = query;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de la API
    /// </summary>
    public void Actualizar(string ruta, string tipo, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null, string? query = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);

        Ruta              = ruta.Trim();
        Tipo              = tipo.Trim();
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;
        Query             = query;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la API
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
