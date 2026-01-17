using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo contacto
/// </summary>
public class CrearContactoCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearContactoCasoDeUso(
        IContactoRepositorio repositorio,
        IClienteRepositorio clienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo contacto
    /// </summary>
    public async Task<Resultado<CrearContactoResponse>> EjecutarAsync(
        CrearContactoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones de negocio
            if (string.IsNullOrWhiteSpace(request.Identificacion))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "La identificación es requerida");
            }

            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "Los nombres son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Apellidos))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "Los apellidos son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Correo))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "El correo es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.Telefonos))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "El teléfono es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "El IdCatTipoContacto es requerido");
            }

            // Validar que el cliente exista
            var cliente = await _clienteRepositorio.ObtenerPorIdAsync(
                request.IdClientes,
                cancellationToken);

            if (cliente == null)
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            if (!cliente.Activo)
            {
                return Resultado<CrearContactoResponse>.Fallo(
                    "El cliente está inactivo");
            }

            // Crear entidad
            var configuracion = new Contacto.ContactoConfiguracion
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
            
            var contacto = new Contacto(request.IdClientes, configuracion, usuarioAuditoria);

            // Guardar en repositorio
            var contactoGuardado = await _repositorio.CrearAsync(contacto, cancellationToken);

            // Mapear a DTO
            var response = new CrearContactoResponse(
                IdContactos: contactoGuardado.IdContactos,
                IdClientes: contactoGuardado.IdClientes,
                FechaCreacion: contactoGuardado.FechaCreacion);

            return Resultado<CrearContactoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear contacto",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            return Resultado<CrearContactoResponse>.Fallo(
                $"Error al crear contacto: {ex.Message}");
        }
    }
}
