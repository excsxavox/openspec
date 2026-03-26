using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad Lugar - Define lugares dentro de una zona jerárquica
/// </summary>
public class Lugar : EntidadAuditableConCompania
{
    /// <summary>
    /// Identificador único del lugar
    /// </summary>
    public Guid IdLugar { get; private set; }

    /// <summary>
    /// Identificador de la zona (referencia a JerarquiaZona)
    /// </summary>
    public Guid IdZona { get; private set; }

    /// <summary>
    /// Identificador del lugar padre (nullable - NULL si es raíz)
    /// </summary>
    public Guid? IdLugarPadre { get; private set; }

    /// <summary>
    /// Código único del lugar
    /// </summary>
    public string CodigoLugar { get; private set; }

    /// <summary>
    /// Nombre descriptivo del lugar
    /// </summary>
    public string NombreLugar { get; private set; }

    /// <summary>
    /// Identificador de Affinity (nullable)
    /// </summary>
    public int? IdAffinity { get; private set; }

    // Constructor privado para Entity Framework
    private Lugar()
    {
        CodigoLugar = string.Empty;
        NombreLugar = string.Empty;
    }

    /// <summary>
    /// Constructor para crear un nuevo lugar
    /// </summary>
    public Lugar(
        Guid idCompania,
        Guid idZona,
        Guid? idLugarPadre,
        string codigoLugar,
        string nombreLugar,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania es requerido", nameof(idCompania));

        if (idZona == Guid.Empty)
            throw new ArgumentException("El IdZona es requerido", nameof(idZona));

        if (string.IsNullOrWhiteSpace(codigoLugar))
            throw new ArgumentException("El código del lugar es requerido", nameof(codigoLugar));

        if (string.IsNullOrWhiteSpace(nombreLugar))
            throw new ArgumentException("El nombre del lugar es requerido", nameof(nombreLugar));

        IdLugar = Guid.NewGuid();
        EstablecerCompania(idCompania);
        IdZona = idZona;
        IdLugarPadre = idLugarPadre;
        CodigoLugar = codigoLugar;
        NombreLugar = nombreLugar;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la información del lugar
    /// </summary>
    public void Actualizar(
        Guid idZona,
        string codigoLugar,
        string nombreLugar,
        string usuarioAuditoria)
    {
        if (idZona == Guid.Empty)
            throw new ArgumentException("El IdZona es requerido", nameof(idZona));

        if (string.IsNullOrWhiteSpace(codigoLugar))
            throw new ArgumentException("El código del lugar es requerido", nameof(codigoLugar));

        if (string.IsNullOrWhiteSpace(nombreLugar))
            throw new ArgumentException("El nombre del lugar es requerido", nameof(nombreLugar));

        IdZona = idZona;
        CodigoLugar = codigoLugar;
        NombreLugar = nombreLugar;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el lugar padre (para reorganización jerárquica)
    /// </summary>
    public void CambiarLugarPadre(Guid? idLugarPadre, string usuarioAuditoria)
    {
        IdLugarPadre = idLugarPadre;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva el lugar
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa el lugar
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el IdAffinity del lugar
    /// </summary>
    public void EstablecerIdAffinity(int? idAffinity, string usuarioAuditoria)
    {
        IdAffinity = idAffinity;
        MarcarModificacion(usuarioAuditoria);
    }
}

