namespace SaludSa.LoggingApi.Abstractions;

/// <summary>
/// Evento de auditoría para cambios críticos en entidades.
/// Captura CREATE, UPDATE, DELETE con valores antes/después.
/// </summary>
public class CambioCriticoEvento : AuditoriaEventoBase
{
    /// <summary>
    /// Nombre de la entidad (tabla) afectada
    /// </summary>
    public string Entidad { get; set; } = default!;

    /// <summary>
    /// ID del registro modificado
    /// </summary>
    public string IdEntidad { get; set; } = default!;

    /// <summary>
    /// Acción ejecutada: CREATE, UPDATE, DELETE
    /// </summary>
    public string Accion { get; set; } = default!;

    /// <summary>
    /// JSON con valores previos (para UPDATE y DELETE)
    /// </summary>
    public string? ValoresAntes { get; set; }

    /// <summary>
    /// JSON con valores nuevos (para CREATE y UPDATE)
    /// </summary>
    public string? ValoresDespues { get; set; }

    public CambioCriticoEvento()
    {
        TipoEvento = "auditoria.cambio.critico";
    }

    /// <summary>
    /// Crea un evento de creación
    /// </summary>
    public static CambioCriticoEvento Crear(string entidad, string idEntidad, string valoresDespues, string? usuario = null)
    {
        return new CambioCriticoEvento
        {
            Entidad = entidad,
            IdEntidad = idEntidad,
            Accion = "CREATE",
            ValoresDespues = valoresDespues,
            Usuario = usuario,
            FechaEvento = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un evento de actualización
    /// </summary>
    public static CambioCriticoEvento Actualizar(string entidad, string idEntidad, string valoresAntes, string valoresDespues, string? usuario = null)
    {
        return new CambioCriticoEvento
        {
            Entidad = entidad,
            IdEntidad = idEntidad,
            Accion = "UPDATE",
            ValoresAntes = valoresAntes,
            ValoresDespues = valoresDespues,
            Usuario = usuario,
            FechaEvento = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un evento de eliminación
    /// </summary>
    public static CambioCriticoEvento Eliminar(string entidad, string idEntidad, string valoresAntes, string? usuario = null)
    {
        return new CambioCriticoEvento
        {
            Entidad = entidad,
            IdEntidad = idEntidad,
            Accion = "DELETE",
            ValoresAntes = valoresAntes,
            Usuario = usuario,
            FechaEvento = DateTime.UtcNow
        };
    }
}

