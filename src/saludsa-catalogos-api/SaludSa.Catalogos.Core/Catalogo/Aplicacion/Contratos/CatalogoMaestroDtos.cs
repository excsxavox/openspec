using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

// CatalogoMaestroDto ahora está en SaludSa.Compartido.Grpc.Contratos

/// <summary>
/// DTO para crear un Catálogo Maestro
/// </summary>
public record CrearCatalogoMaestroDto
{
    public Guid? IdEmpresa { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
}

/// <summary>
/// DTO para actualizar un Catálogo Maestro
/// </summary>
public record ActualizarCatalogoMaestroDto
{
    public Guid IdCatalogoMaestro { get; init; }
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public bool EstaActivo { get; init; }
}

/// <summary>
/// Respuesta para la obtención de todos los catálogos maestros
/// </summary>
public class ObtenerTodosCatalogosMaestrosResultado
{
    public bool Exitoso { get; set; }
    public List<CatalogoMaestroDto>? Catalogos { get; set; }
    public string? CodigoError { get; set; }
    public string? MensajeError { get; set; }
    public int CodigoHttp { get; set; }
}

