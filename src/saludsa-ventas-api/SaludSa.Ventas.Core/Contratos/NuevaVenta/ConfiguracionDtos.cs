namespace SaludSa.Ventas.Core.Contratos.NuevaVenta;

/// <summary>
/// Respuesta de configuración para consultar cliente
/// </summary>
public record ConsultarClienteConfigRespuesta
{
    public List<CampoFormulario> Campos { get; init; } = new();
    public Dictionary<string, string> Validaciones { get; init; } = new();
}

/// <summary>
/// Respuesta de configuración del card de agencia
/// </summary>
public record AgenciaCardConfigRespuesta
{
    public bool Visible { get; init; }
    public string Icon { get; init; } = string.Empty;
    public string Color { get; init; } = string.Empty;
    public bool ShowButton { get; init; }
    public string ButtonText { get; init; } = string.Empty;
    public string ButtonVariant { get; init; } = string.Empty;
}

/// <summary>
/// Respuesta de grupos de productos según tipo de cliente
/// </summary>
public record GruposProductosConfigRespuesta
{
    public string TipoCliente { get; init; } = string.Empty;
    /// <summary>
    /// Lista de grupos (vacía - los grupos se obtienen desde el API de catálogos)
    /// </summary>
    public List<GrupoProducto> Grupos { get; init; } = new();
    /// <summary>
    /// Items del accordion por ID de grupo (para compatibilidad con grupos dinámicos)
    /// </summary>
    public Dictionary<string, List<AccordionItem>> AccordionItemsByGrupo { get; init; } = new();
    /// <summary>
    /// Items del accordion por tipo de producto (PERSONA, BIENES)
    /// </summary>
    public Dictionary<string, List<AccordionItem>> AccordionItemsByTipoProducto { get; init; } = new();
    /// <summary>
    /// Descripciones por tipo de producto (PERSONA, BIENES)
    /// </summary>
    public Dictionary<string, string> DescripcionesPorTipoProducto { get; init; } = new();

    /// <summary>
    /// Visibilidad del título, subtítulo y badge de estado en las tarjetas de grupos (Nueva Venta).
    /// </summary>
    public TarjetasGrupoProductoVisibilidadDto? TarjetasGrupoProducto { get; init; }
}

/// <summary>
/// Parametrización UI de las tarjetas de selección de grupo de producto.
/// </summary>
public record TarjetasGrupoProductoVisibilidadDto
{
    public bool? MostrarEstado { get; init; }
    public bool? MostrarTitulo { get; init; }
    public bool? MostrarSubtitulo { get; init; }
}

/// <summary>
/// Item del accordion por grupo
/// </summary>
public record AccordionItem
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public bool Visible { get; init; } = true;
}

/// <summary>
/// Respuesta de configuración de formulario dinámico
/// </summary>
public record FormularioDinamicoConfigRespuesta
{
    public string Tipo { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public List<CampoFormulario> Campos { get; init; } = new();
    public Dictionary<string, string> Validaciones { get; init; } = new();
    public Dictionary<string, object> ConfiguracionAdicional { get; init; } = new();
}

/// <summary>
/// Respuesta de planes disponibles
/// </summary>
public record PlanDisponibleRespuesta
{
    public Guid IdPlan { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public decimal Precio { get; init; }
    public string TipoPlan { get; init; } = string.Empty;
    public bool EstaActivo { get; init; }
    public List<string> Caracteristicas { get; init; } = new();
}

/// <summary>
/// Respuesta de planes de hogar
/// </summary>
public record PlanHogarRespuesta
{
    public Guid IdPlan { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public decimal Precio { get; init; }
    public int NumeroPersonas { get; init; }
    public bool EstaActivo { get; init; }
    public List<string> Coberturas { get; init; } = new();
}

/// <summary>
/// Campo de formulario dinámico
/// </summary>
public record CampoFormulario
{
    public string Nombre { get; init; } = string.Empty;
    public string Etiqueta { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty; // text, email, number, select, date, etc.
    public bool Requerido { get; init; }
    public string? ValorPorDefecto { get; init; }
    public string? Placeholder { get; init; }
    public List<OpcionSelect>? Opciones { get; init; }
    public Dictionary<string, object>? PropiedadesAdicionales { get; init; }
}

/// <summary>
/// Campo del card de agencia
/// </summary>
public record CampoCard
{
    public string Nombre { get; init; } = string.Empty;
    public string Etiqueta { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string? Valor { get; init; }
}

/// <summary>
/// Grupo de productos
/// </summary>
public record GrupoProducto
{
    public string Id { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public string? BadgeLabel { get; init; }
    public int Orden { get; init; }
}

/// <summary>
/// Producto dentro de un grupo
/// </summary>
public record ProductoGrupo
{
    public Guid IdProducto { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public decimal Precio { get; init; }
    public bool Disponible { get; init; }
}

/// <summary>
/// Opción para campos de tipo select
/// </summary>
public record OpcionSelect
{
    public string Valor { get; init; } = string.Empty;
    public string Etiqueta { get; init; } = string.Empty;
    public bool Deshabilitado { get; init; }
}
