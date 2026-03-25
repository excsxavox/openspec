namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta estructurada para el endpoint info-detalle-venta.
/// Contiene toda la información de la venta organizada por secciones para el panel "Ver Detalles".
/// </summary>
public record DetalleVentaFichaClienteResponse
{
    /// <summary>Información general del producto (póliza, estado, certificado, vigencia, tarifa, vendedor, documentación).</summary>
    public InformacionProductoDto? Producto { get; init; }

    /// <summary>Información del contratante (identificación, nombres, dirección, cuenta, banco, tipo cuenta).</summary>
    public IInformacionContratanteDto? Contratante { get; init; }

    /// <summary>Datos de facturación (identificación, teléfono, nombres, email, dirección).</summary>
    public DatosFacturacionDto? Facturacion { get; init; }

    /// <summary>Coberturas y beneficios (rutas/URLs de coberturas y servicios de asistencia).</summary>
    public CoberturasBeneficiosDto? CoberturasBeneficios { get; init; }

    /// <summary>Especificaciones del producto para planes con bienes (producto, plan, valor anual, tipo estructura, giro negocio, representante legal, bienes asegurados).</summary>
    public ProductoEspecificacionesDto? ProductoEspecificaciones { get; init; }

    /// <summary>Dirección del bien asegurado (ciudad, dirección, material, representante legal). Aplica para planes con inmuebles.</summary>
    public BienAseguradoDto? BienAsegurado { get; init; }
}

/// <summary>
/// Coberturas y beneficios del plan (URLs o rutas para cargar el contenido).
/// </summary>
public record CoberturasBeneficiosDto
{
    /// <summary>Ruta relativa para el HTML de coberturas (ej: /servialamo/FA/coberturas.html).</summary>
    public string? Coverages { get; init; }

    /// <summary>Ruta relativa para el HTML de servicios de asistencia/beneficios (ej: /servialamo/FA/asistencias.html).</summary>
    public string? AssistanceServices { get; init; }
}

/// <summary>
/// Especificaciones del producto para planes con bienes asegurados.
/// </summary>
public record ProductoEspecificacionesDto
{
    /// <summary>Nombre del producto (desde catálogo de planes).</summary>
    public string Producto { get; init; } = string.Empty;

    /// <summary>Nombre del plan (desde catálogo de planes).</summary>
    public string Plan { get; init; } = string.Empty;

    /// <summary>
    /// Valor anual del plan: si la periodicidad es anual, coincide con la tarifa de ficha; si es mensual u otra no anual, tarifa × 12.
    /// </summary>
    public string ValorAnual { get; init; } = string.Empty;

    /// <summary>
    /// Etiqueta del select «Tipo de estructura» (catálogo TIPO_ESTRUCTURAS) según <c>Inmueble.IdCatTipoBien</c>.
    /// Los materiales por parte van en <see cref="BienAseguradoDto.Material"/> (detalle de estructura), no aquí.
    /// </summary>
    public string? TipoEstructura { get; init; }

    /// <summary>Giro de negocio del contratante. Aplica para planes empresariales.</summary>
    public string? GiroNegocio { get; init; }

    /// <summary>Representante legal (identificación y nombre). Aplica para planes empresariales.</summary>
    public string? RepresentanteLegal { get; init; }

    /// <summary>Bienes asegurados (ej: SOLO CONTENIDO, ESTRUCTURA Y CONTENIDO). Aplica para planes con bienes.</summary>
    public string? BienesAsegurados { get; init; }
}

/// <summary>
/// Dirección del bien asegurado (para planes con inmuebles).
/// </summary>
public record BienAseguradoDto
{
    /// <summary>Nombre de la ciudad del bien.</summary>
    public string? Ciudad { get; init; }

    /// <summary>Dirección completa del bien.</summary>
    public string? Direccion { get; init; }

    /// <summary>Material o tipo de construcción: texto legible derivado de <c>DetalleEstructura</c> (JSON) o valor plano legado.</summary>
    public string? Material { get; init; }

    /// <summary>Nombre del representante legal asociado al bien.</summary>
    public string? RepresentanteLegal { get; init; }
}
