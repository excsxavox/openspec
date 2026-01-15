using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un contacto por ID
/// </summary>
public class ObtenerContactoCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerContactoCasoDeUso(
        IContactoRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención de un contacto por ID
    /// </summary>
    public async Task<Resultado<ObtenerContactoResponse>> EjecutarAsync(
        ObtenerContactoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var contacto = await _repositorio.ObtenerPorIdAsync(
                request.IdContactos,
                cancellationToken);

            if (contacto == null)
            {
                return Resultado<ObtenerContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            if (!contacto.Activo)
            {
                return Resultado<ObtenerContactoResponse>.Fallo(
                    "El contacto está inactivo");
            }

            var contactoDto = new ContactoDto(
                IdContactos: contacto.IdContactos,
                IdClientes: contacto.IdClientes,
                IdCatTipoContacto: contacto.IdCatTipoContacto,
                Identificacion: contacto.Identificacion,
                Nombres: contacto.Nombres,
                Apellidos: contacto.Apellidos,
                Correo: contacto.Correo,
                Telefonos: contacto.Telefonos,
                Telefono2: contacto.Telefono2,
                Telefono3: contacto.Telefono3,
                Activo: contacto.Activo,
                FechaCreacion: contacto.FechaCreacion,
                FechaModificacion: contacto.FechaModificacion,
                FechaEliminacion: contacto.FechaEliminacion,
                UsuarioCreacion: contacto.UsuarioCreacion,
                UsuarioModificacion: contacto.UsuarioModificacion,
                UsuarioEliminacion: contacto.UsuarioEliminacion);

            var response = new ObtenerContactoResponse(Contacto: contactoDto);

            return Resultado<ObtenerContactoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener contacto",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            return Resultado<ObtenerContactoResponse>.Fallo(
                $"Error al obtener contacto: {ex.Message}");
        }
    }
}
