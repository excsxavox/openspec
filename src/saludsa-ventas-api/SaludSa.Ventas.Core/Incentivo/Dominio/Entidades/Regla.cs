using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

/// <summary>
/// Entidad que representa una regla del esquema Incentivo.Regla
/// </summary>
public class Regla : EntidadAuditable
{
    public Guid    IdRegla           { get; private set; }
    public Guid    IdApi             { get; private set; }
    public string? ParametrosEntrada { get; private set; }
    public string? ParametrosSalida  { get; private set; }

    // Constructor privado para Entity Framework
    private Regla() { }

    /// <summary>
    /// Constructor para crear una nueva regla de incentivo
    /// </summary>
    public Regla(Guid idApi, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null)
    {
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));

        IdRegla           = Guid.NewGuid();
        IdApi             = idApi;
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de la regla
    /// </summary>
    public void Actualizar(Guid idApi, string usuarioAuditoria,
        string? parametrosEntrada = null, string? parametrosSalida = null)
    {
        if (idApi == Guid.Empty)
            throw new ArgumentException("El IdApi no puede ser un Guid vacío", nameof(idApi));

        IdApi             = idApi;
        ParametrosEntrada = parametrosEntrada;
        ParametrosSalida  = parametrosSalida;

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
