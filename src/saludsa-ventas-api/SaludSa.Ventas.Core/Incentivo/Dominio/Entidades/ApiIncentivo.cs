using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa una API del esquema Incentivo.Api
/// </summary>
public class ApiIncentivo : EntidadAuditable
{
    public Guid    IdApi             { get; private set; }
    public string  Ruta              { get; private set; } = string.Empty;
    public string  Tipo              { get; private set; } = string.Empty;
    public string? ParametrosEntrada { get; private set; }
    public string? ParametrosSalida  { get; private set; }

    // Constructor privado para Entity Framework
    private ApiIncentivo() { }

    /// <summary>
    /// Constructor para crear una nueva API de incentivo
    /// </summary>
    public ApiIncentivo(string ruta, string tipo, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);

        IdApi             = Guid.NewGuid();
        Ruta              = ruta.Trim();
        Tipo              = tipo.Trim();
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de la API de incentivo
    /// </summary>
    public void Actualizar(string ruta, string tipo, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipo);

        Ruta = ruta.Trim();
        Tipo = tipo.Trim();
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida = parametrosSalida;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la API de incentivo
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
