namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Evento de auditoría para cambios críticos en entidades.
/// </summary>
public class CambioCriticoEvento : AuditoriaEventoBase
{
    public string Entidad { get; set; } = default!;
    public string IdEntidad { get; set; } = default!;
    public string Accion { get; set; } = default!;
    public string? ValoresAntes { get; set; }
    public string? ValoresDespues { get; set; }

    public CambioCriticoEvento()
    {
        TipoEvento = "auditoria.cambio.critico";
    }

    public static CambioCriticoEvento Crear(string entidad, string idEntidad, string valoresDespues, string? usuario = null) =>
        new() { Entidad = entidad, IdEntidad = idEntidad, Accion = "CREATE", ValoresDespues = valoresDespues, Usuario = usuario };

    public static CambioCriticoEvento Actualizar(string entidad, string idEntidad, string valoresAntes, string valoresDespues, string? usuario = null) =>
        new() { Entidad = entidad, IdEntidad = idEntidad, Accion = "UPDATE", ValoresAntes = valoresAntes, ValoresDespues = valoresDespues, Usuario = usuario };

    public static CambioCriticoEvento Eliminar(string entidad, string idEntidad, string valoresAntes, string? usuario = null) =>
        new() { Entidad = entidad, IdEntidad = idEntidad, Accion = "DELETE", ValoresAntes = valoresAntes, Usuario = usuario };
}

