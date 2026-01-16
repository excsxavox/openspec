using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Base común para controladores de usuarios
/// </summary>
public abstract class UsuarioControladorBase : ControllerBase
{
    // Constantes para literales repetidos (S1192)
    protected const string ClaveIdUsuario = "IdUsuario";
    protected const string ClaveMensaje = "Mensaje";
    protected const string ClaveAccion = "Accion";
    protected const string ClaveIdCompania = "IdCompania";
    protected const string ClaveError = "Error";
    protected const string AccionListarUsuarios = "ListarUsuarios";
    protected const string AccionObtenerPlantilla = "ObtenerPlantilla";
    protected const string AccionObtenerPlantillaConCompaniaDiferente = "ObtenerPlantillaConCompaniaDiferente";
    protected const string AccionObtenerPlantillaSinTokenCompania = "ObtenerPlantillaSinTokenCompania";
    protected const string AccionDescargarPlantillaExcel = "DescargarPlantillaExcel";
    protected const string AccionObtenerUsuarioPorId = "ObtenerUsuarioPorId";
    protected const string AccionCrearUsuario = "CrearUsuario";
    protected const string AccionActualizarUsuario = "ActualizarUsuario";
    protected const string AccionCambiarEstadoUsuario = "CambiarEstadoUsuario";
    protected const string AccionExportarUsuarios = "ExportarUsuarios";
    protected const string AccionObtenerUsuariosPorJerarquia = "ObtenerUsuariosPorJerarquia";
    protected const string MensajeUsuarioNoEncontrado = "Usuario no encontrado";

    // Constantes para códigos de error repetidos
    protected const string ErrorValidacionDominio = "ValidacionDominio";
    protected const string ErrorUsuarioNoEncontrado = "UsuarioNoEncontrado";
    protected const string ErrorUsuarioYaExiste = "UsuarioYaExiste";
    protected const string ErrorEntidadNoEncontrada = "EntidadNoEncontrada";
    protected const string ErrorConflicto = "Conflicto";
    protected const string ErrorUnauthorizedAccess = "UnauthorizedAccess";
    protected const string ErrorInvalidOperation = "InvalidOperation";
    protected const string ErrorIdCompaniaInvalido = "IdCompaniaInvalido";
    protected const string ErrorUsuarioIdNoEncontrado = "UsuarioIdNoEncontrado";
    protected const string ErrorIdCompaniaNoEncontrado = "IdCompaniaNoEncontrado";
    protected const string ErrorNoHayDatos = "NoHayDatos";

    // Constantes para claves de logging repetidas
    protected const string ClaveIdUsuarioAutenticado = "IdUsuarioAutenticado";
    protected const string ClaveIdAffinity = "IdAffinity";
    protected const string ClaveIdAffinityHasValue = "IdAffinity_HasValue";
    protected const string ClaveCantidadUsuarios = "CantidadUsuarios";
    protected const string ClaveIdCompaniaQueryParam = "IdCompania_QueryParam";
    protected const string ClaveIdAffinityQueryParam = "IdAffinity_QueryParam";
    protected const string ValorNull = "NULL";
    protected const string ValorDelToken = "DelToken";
    protected const string ValorNoProporcionado = "No proporcionado";

    protected readonly ILoggerPort _loggerEventGrid;
    protected readonly IAuditoriaPort _auditoria;

    protected UsuarioControladorBase(
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }
}
