namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Opciones que agrupan todos los casos de uso del controlador de Perfil
/// Reduce la cantidad de parámetros en el constructor del controlador
/// </summary>
public class CasosDeUsoPerfilOpciones
{
    /// <summary>
    /// Caso de uso para obtener el menu del usuario.
    /// </summary>
    public IObtenerMenuUsuarioCasoDeUso ObtenerMenuUsuario { get; set; } = null!;

    /// <summary>
    /// Caso de uso para listar perfiles.
    /// </summary>
    public IListarPerfilesCasoDeUso ListarPerfiles { get; set; } = null!;

    /// <summary>
    /// Caso de uso para buscar perfiles.
    /// </summary>
    public IBuscarPerfilesCasoDeUso BuscarPerfiles { get; set; } = null!;

    /// <summary>
    /// Caso de uso para obtener un perfil por identificador.
    /// </summary>
    public IObtenerPerfilPorIdCasoDeUso ObtenerPerfilPorId { get; set; } = null!;

    /// <summary>
    /// Caso de uso para crear perfil.
    /// </summary>
    public ICrearPerfilCasoDeUso CrearPerfil { get; set; } = null!;

    /// <summary>
    /// Caso de uso para actualizar perfil.
    /// </summary>
    public IActualizarPerfilCasoDeUso ActualizarPerfil { get; set; } = null!;

    /// <summary>
    /// Caso de uso para cambiar estado de perfil.
    /// </summary>
    public ICambiarEstadoPerfilCasoDeUso CambiarEstadoPerfil { get; set; } = null!;
}
