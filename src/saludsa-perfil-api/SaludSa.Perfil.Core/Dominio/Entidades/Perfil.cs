using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Representa un perfil de usuario en el sistema
/// </summary>
public class Perfil : EntidadAuditableConCompania
{
    public Guid IdPerfil { get; private set; }
    public string CodigoPerfil { get; private set; } = string.Empty;
    public string NombrePerfil { get; private set; } = string.Empty;
    public string? DescripcionPerfil { get; private set; }
    public int? IdAffinity { get; private set; }

    // Navegación
    public ICollection<PerfilComponenteUI> PerfilComponentesUI { get; private set; } = new List<PerfilComponenteUI>();
    public ICollection<PerfilPermiso> PerfilPermisos { get; private set; } = new List<PerfilPermiso>();

    // Constructor para EF Core
    private Perfil() { }

    /// <summary>
    /// Constructor de la entidad Perfil
    /// </summary>
    /// <param name="codigoPerfil">Código único del perfil</param>
    /// <param name="nombrePerfil">Nombre del perfil</param>
    /// <param name="idCompania">ID de la compañía a la que pertenece</param>
    /// <param name="descripcionPerfil">Descripción opcional del perfil</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="idAffinity">ID opcional de Affinity</param>
    public Perfil(
        string codigoPerfil,
        string nombrePerfil,
        Guid idCompania,
        string? descripcionPerfil,
        string usuarioAuditoria,
        int? idAffinity = null)
    {
        IdPerfil = Guid.NewGuid();
        CodigoPerfil = codigoPerfil;
        NombrePerfil = nombrePerfil;
        DescripcionPerfil = descripcionPerfil;
        IdAffinity = idAffinity;
        EstablecerCompania(idCompania);

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos básicos del perfil
    /// </summary>
    /// <param name="nombrePerfil">Nuevo nombre del perfil</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="descripcionPerfil">Nueva descripción del perfil</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="idAffinity">ID opcional de Affinity</param>
    public void Actualizar(
        string nombrePerfil,
        Guid idCompania,
        string? descripcionPerfil,
        string usuarioAuditoria,
        int? idAffinity = null)
    {
        NombrePerfil = nombrePerfil;
        DescripcionPerfil = descripcionPerfil;
        IdAffinity = idAffinity;
        EstablecerCompania(idCompania);

        MarcarModificacion(usuarioAuditoria);
    }

    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Asigna componentes UI al perfil
    /// </summary>
    public void AsignarComponentes(
        List<(Guid idComponenteUI, bool esVisible)> componentes,
        string usuarioAuditoria)
    {
        foreach (var (idComponenteUI, esVisible) in componentes)
        {
            var relacion = new PerfilComponenteUI(
                IdPerfil,
                idComponenteUI,
                esVisible,
                usuarioAuditoria);
            
            PerfilComponentesUI.Add(relacion);
        }
        
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Sincroniza los componentes UI del perfil.
    /// Actualiza los existentes, crea los nuevos y desactiva los que no vienen en la lista.
    /// </summary>
    /// <param name="componentesNuevos">Lista de componentes nuevos con su visibilidad</param>
    /// <param name="componentesExistentes">Diccionario de componentes existentes por ID</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la sincronización</param>
    public void SincronizarComponentes(
        List<(Guid idComponenteUI, bool esVisible)> componentesNuevos,
        Dictionary<Guid, PerfilComponenteUI> componentesExistentes,
        string usuarioAuditoria)
    {
        var idsComponentesNuevos = componentesNuevos.Select(c => c.idComponenteUI).ToHashSet();
        
        // 1. Actualizar componentes existentes o crear nuevos
        foreach (var (idComponenteUI, esVisible) in componentesNuevos)
        {
            if (componentesExistentes.TryGetValue(idComponenteUI, out var componenteExistente))
            {
                // Actualizar componente existente
                if (componenteExistente.Activo)
                {
                    componenteExistente.ActualizarVisibilidad(esVisible, usuarioAuditoria);
                }
                else
                {
                    // Reactivar si estaba desactivado
                    componenteExistente.Reactivar(usuarioAuditoria);
                    componenteExistente.ActualizarVisibilidad(esVisible, usuarioAuditoria);
                }
            }
            else
            {
                // Crear nueva relación
                var nuevoComponente = new PerfilComponenteUI(
                    IdPerfil,
                    idComponenteUI,
                    esVisible,
                    usuarioAuditoria);
                
                PerfilComponentesUI.Add(nuevoComponente);
            }
        }
        
        // 2. Desactivar componentes que no vienen en la lista nueva
        foreach (var componenteExistente in componentesExistentes.Values)
        {
            if (!idsComponentesNuevos.Contains(componenteExistente.IdComponenteUI) && componenteExistente.Activo)
            {
                componenteExistente.Eliminar(usuarioAuditoria);
            }
        }
        
        MarcarModificacion(usuarioAuditoria);
    }
}

