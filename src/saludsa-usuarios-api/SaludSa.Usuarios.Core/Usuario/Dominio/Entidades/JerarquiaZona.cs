using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad JerarquiaZona - Define zonas jerárquicas dentro de una compañía
/// </summary>
public class JerarquiaZona : EntidadAuditableConCompania
{
    /// <summary>
    /// Identificador único de la zona
    /// </summary>
    public Guid IdZona { get; private set; }

    /// <summary>
    /// Identificador de la zona padre (nullable - NULL si es raíz)
    /// </summary>
    public Guid? IdZonaPadre { get; private set; }

    /// <summary>
    /// Tipo de zona (REGION, ZONA, AGENCIA, etc)
    /// </summary>
    public string TipoZona { get; private set; }

    /// <summary>
    /// Nombre descriptivo de la zona
    /// </summary>
    public string NombreZona { get; private set; }

    /// <summary>
    /// Ruta materializada /&lt;Prefijo&gt;/&lt;IdRaiz&gt;/.../&lt;IdZona&gt;
    /// </summary>
    public string RutaZona { get; private set; }

    /// <summary>
    /// Nivel jerárquico informativo
    /// </summary>
    public int Nivel { get; private set; }

    /// <summary>
    /// Identificador de Affinity (nullable)
    /// </summary>
    public int? IdAffinity { get; private set; }

    // Constructor privado para Entity Framework
    private JerarquiaZona()
    {
        TipoZona = string.Empty;
        NombreZona = string.Empty;
        RutaZona = string.Empty;
    }

    /// <summary>
    /// Constructor para crear una nueva zona jerárquica
    /// </summary>
    public JerarquiaZona(
        Guid idCompania,
        Guid? idZonaPadre,
        string tipoZona,
        string nombreZona,
        string rutaZona,
        int nivel,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania es requerido", nameof(idCompania));

        if (string.IsNullOrWhiteSpace(tipoZona))
            throw new ArgumentException("El tipo de zona es requerido", nameof(tipoZona));

        if (string.IsNullOrWhiteSpace(nombreZona))
            throw new ArgumentException("El nombre de la zona es requerido", nameof(nombreZona));

        if (string.IsNullOrWhiteSpace(rutaZona))
            throw new ArgumentException("La ruta de la zona es requerida", nameof(rutaZona));

        if (nivel < 0)
            throw new ArgumentException("El nivel debe ser mayor o igual a cero", nameof(nivel));

        IdZona = Guid.NewGuid();
        EstablecerCompania(idCompania);
        IdZonaPadre = idZonaPadre;
        TipoZona = tipoZona;
        NombreZona = nombreZona;
        RutaZona = rutaZona;
        Nivel = nivel;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la información de la zona
    /// </summary>
    public void Actualizar(
        string tipoZona,
        string nombreZona,
        string rutaZona,
        int nivel,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(tipoZona))
            throw new ArgumentException("El tipo de zona es requerido", nameof(tipoZona));

        if (string.IsNullOrWhiteSpace(nombreZona))
            throw new ArgumentException("El nombre de la zona es requerido", nameof(nombreZona));

        if (string.IsNullOrWhiteSpace(rutaZona))
            throw new ArgumentException("La ruta de la zona es requerida", nameof(rutaZona));

        if (nivel < 0)
            throw new ArgumentException("El nivel debe ser mayor o igual a cero", nameof(nivel));

        TipoZona = tipoZona;
        NombreZona = nombreZona;
        RutaZona = rutaZona;
        Nivel = nivel;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la zona padre (para reorganización jerárquica)
    /// </summary>
    public void CambiarZonaPadre(Guid? idZonaPadre, string rutaZona, int nivel, string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(rutaZona))
            throw new ArgumentException("La ruta de la zona es requerida", nameof(rutaZona));

        if (nivel < 0)
            throw new ArgumentException("El nivel debe ser mayor o igual a cero", nameof(nivel));

        IdZonaPadre = idZonaPadre;
        RutaZona = rutaZona;
        Nivel = nivel;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la zona
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la zona
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el IdAffinity de la zona
    /// </summary>
    public void EstablecerIdAffinity(int? idAffinity, string usuarioAuditoria)
    {
        IdAffinity = idAffinity;
        MarcarModificacion(usuarioAuditoria);
    }
}

