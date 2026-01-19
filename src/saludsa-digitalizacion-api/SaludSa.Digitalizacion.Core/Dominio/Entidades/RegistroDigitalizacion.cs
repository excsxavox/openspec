using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Dominio.Entidades;

/// <summary>
/// Entidad que representa un registro de digitalización (certificado/venta)
/// </summary>
public class RegistroDigitalizacion : EntidadAuditable
{
    /// <summary>
    /// ID único del registro
    /// </summary>
    public Guid IdRegistro { get; private set; }

    /// <summary>
    /// ID del Sponsor (jerarquía)
    /// </summary>
    public Guid? IdSponsor { get; private set; }

    /// <summary>
    /// Grupo de producto
    /// </summary>
    public string? GrupoProducto { get; private set; }

    /// <summary>
    /// Producto
    /// </summary>
    public string? Producto { get; private set; }

    /// <summary>
    /// Plan
    /// </summary>
    public string? Plan { get; private set; }

    /// <summary>
    /// Fecha de venta
    /// </summary>
    public DateTime? FechaVenta { get; private set; }

    /// <summary>
    /// ID del asesor/vendedor
    /// </summary>
    public Guid? IdAsesor { get; private set; }

    /// <summary>
    /// Identificación del asesor
    /// </summary>
    public string? IdentificacionAsesor { get; private set; }

    /// <summary>
    /// Nombre del asesor
    /// </summary>
    public string? NombreAsesor { get; private set; }

    /// <summary>
    /// ID del cliente/titular
    /// </summary>
    public Guid? IdCliente { get; private set; }

    /// <summary>
    /// Nombre del cliente
    /// </summary>
    public string? NombreCliente { get; private set; }

    /// <summary>
    /// Identificación del cliente
    /// </summary>
    public string? IdentificacionCliente { get; private set; }

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string? NumCertificado { get; private set; }

    /// <summary>
    /// Estado del registro
    /// </summary>
    public string Estado { get; private set; } = "Pendiente";

    /// <summary>
    /// Código de digitalización (generado automáticamente)
    /// </summary>
    public string CodigoDigitalizacion { get; private set; } = string.Empty;

    /// <summary>
    /// Número de archivos adjuntos
    /// </summary>
    public int NumeroArchivos { get; private set; }

    /// <summary>
    /// ID de la agencia (jerarquía)
    /// </summary>
    public Guid? IdAgencia { get; private set; }

    /// <summary>
    /// ID de la región (jerarquía)
    /// </summary>
    public Guid? IdRegion { get; private set; }

    /// <summary>
    /// Navegación: Documentos asociados
    /// </summary>
    public ICollection<DocumentoDigitalizacion> Documentos { get; private set; } = new List<DocumentoDigitalizacion>();

    private RegistroDigitalizacion() { }

    public RegistroDigitalizacion(
        Guid? idSponsor,
        string? grupoProducto,
        string? producto,
        string? plan,
        DateTime? fechaVenta,
        Guid? idAsesor,
        string? identificacionAsesor,
        string? nombreAsesor,
        Guid? idCliente,
        string? identificacionCliente,
        string? nombreCliente,
        string? numCertificado,
        Guid? idAgencia,
        Guid? idRegion)
    {
        IdRegistro = Guid.NewGuid();
        IdSponsor = idSponsor;
        GrupoProducto = grupoProducto;
        Producto = producto;
        Plan = plan;
        FechaVenta = fechaVenta;
        IdAsesor = idAsesor;
        IdentificacionAsesor = identificacionAsesor;
        NombreAsesor = nombreAsesor;
        IdCliente = idCliente;
        IdentificacionCliente = identificacionCliente;
        NombreCliente = nombreCliente;
        NumCertificado = numCertificado;
        Estado = "Pendiente";
        CodigoDigitalizacion = GenerarCodigoDigitalizacion();
        NumeroArchivos = 0;
        IdAgencia = idAgencia;
        IdRegion = idRegion;
        FechaCreacion = DateTime.UtcNow;
        UsuarioCreacion = "sistema";
    }

    /// <summary>
    /// Incrementa el contador de archivos
    /// </summary>
    public void IncrementarNumeroArchivos()
    {
        NumeroArchivos++;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Decrementa el contador de archivos
    /// </summary>
    public void DecrementarNumeroArchivos(int cantidad)
    {
        NumeroArchivos = Math.Max(0, NumeroArchivos - cantidad);
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza el estado del registro
    /// </summary>
    public void ActualizarEstado(string nuevoEstado, string usuario)
    {
        Estado = nuevoEstado;
        FechaModificacion = DateTime.UtcNow;
        UsuarioModificacion = usuario;
    }

    private static string GenerarCodigoDigitalizacion()
    {
        // Formato: Prefijo + número secuencial (ej: FPP4003516)
        // Por ahora generamos un código único, pero debería venir del sistema de ventas
        var random = new Random();
        var numero = random.Next(1000000, 9999999);
        return $"DIG{numero}";
    }
}
