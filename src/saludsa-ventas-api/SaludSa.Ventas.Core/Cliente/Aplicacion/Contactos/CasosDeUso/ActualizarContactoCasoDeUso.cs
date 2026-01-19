using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un contacto existente
/// </summary>
public class ActualizarContactoCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly ILogger<ActualizarContactoCasoDeUso> _logger;

    public ActualizarContactoCasoDeUso(
        IContactoRepositorio repositorio,
        ILogger<ActualizarContactoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de un contacto
    /// </summary>
    public async Task<Resultado<ActualizarContactoResponse>> EjecutarAsync(
        ActualizarContactoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(request.Identificacion))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "La identificación es requerida");
            }

            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "Los nombres son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Apellidos))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "Los apellidos son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Correo))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El correo es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.Telefonos))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El teléfono es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El IdCatTipoContacto es requerido");
            }

            // Validar existencia primero (sin tracking)
            var contactoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdContactos,
                cancellationToken);

            if (contactoExistente == null)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            if (!contactoExistente.Activo)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "No se puede actualizar un contacto inactivo");
            }

            // Obtener con tracking para actualizar
            var contactoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdContactos,
                cancellationToken);

            if (contactoParaActualizar == null)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            // Actualizar propiedades usando método de dominio
            var configuracionContacto = new Contacto.ContactoConfiguracion
            {
                IdCatTipoContacto = request.IdCatTipoContacto,
                Identificacion = request.Identificacion,
                Nombres = request.Nombres,
                Apellidos = request.Apellidos,
                Correo = request.Correo,
                Telefonos = request.Telefonos,
                Telefono2 = null,
                Telefono3 = null
            };

            contactoParaActualizar.Actualizar(configuracionContacto, usuarioAuditoria);

            // Guardar cambios
            var contactoActualizado = await _repositorio.ActualizarAsync(contactoParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarContactoResponse(
                IdContactos: contactoActualizado.IdContactos,
                FechaModificacion: contactoActualizado.FechaModificacion            );

            return Resultado<ActualizarContactoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar contacto: {Mensaje}", ex.Message);
            }
            return Resultado<ActualizarContactoResponse>.Fallo(
                $"Error al actualizar contacto: {ex.Message}");
        }
    }
}
