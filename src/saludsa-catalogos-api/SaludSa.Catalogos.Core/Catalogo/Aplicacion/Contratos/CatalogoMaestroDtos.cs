namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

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

