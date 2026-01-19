namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Opciones que agrupan todos los casos de uso del controlador de Perfil
/// Reduce la cantidad de parámetros en el constructor del controlador
/// </summary>
public class CasosDeUsoPerfilOpciones
{
    public ObtenerMenuUsuarioCasoDeUso ObtenerMenuUsuario { get; set; } = null!;
    public ListarPerfilesCasoDeUso ListarPerfiles { get; set; } = null!;
    public BuscarPerfilesCasoDeUso BuscarPerfiles { get; set; } = null!;
    public ObtenerPerfilPorIdCasoDeUso ObtenerPerfilPorId { get; set; } = null!;
    public CrearPerfilCasoDeUso CrearPerfil { get; set; } = null!;
    public ActualizarPerfilCasoDeUso ActualizarPerfil { get; set; } = null!;
    public CambiarEstadoPerfilCasoDeUso CambiarEstadoPerfil { get; set; } = null!;
}
