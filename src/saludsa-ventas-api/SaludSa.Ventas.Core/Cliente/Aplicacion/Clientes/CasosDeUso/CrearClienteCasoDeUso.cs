using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo cliente
/// </summary>
public class CrearClienteCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILogger<CrearClienteCasoDeUso> _logger;

    public CrearClienteCasoDeUso(
        IClienteRepositorio repositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILogger<CrearClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo cliente
    /// </summary>
    public async Task<Resultado<CrearClienteResponse>> EjecutarAsync(
        CrearClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que el interviniente exista
            var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                request.IdIntervinientes,
                cancellationToken);

            if (interviniente == null)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    $"No se encontró el interviniente con ID {request.IdIntervinientes}");
            }

            if (!interviniente.Activo)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    "El interviniente está inactivo");
            }

            // Validar que no exista otro cliente activo para este interviniente
            var clienteExistente = await _repositorio.ObtenerPorIdIntervinienteAsync(
                request.IdIntervinientes,
                cancellationToken);

            if (clienteExistente != null && clienteExistente.Activo)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    $"Ya existe un cliente activo para el interviniente con ID {request.IdIntervinientes}");
            }

            // Crear entidad
            var cliente = new Entidades.Cliente(
                idIntervinientes: request.IdIntervinientes,
                idCatGenero: request.IdCatGenero,
                idCatEstadoCivil: request.IdCatEstadoCivil,
                idCatNacionalidad: request.IdCatNacionalidad,
                idCatProvinciaNacimiento: request.IdCatProvinciaNacimiento,
                fechaNacimiento: request.FechaNacimiento,
                idCatProvinciaResidencia: request.IdCatProvinciaResidencia,
                idCatCiudadResidencia: request.IdCatCiudadResidencia,
                idCatOcupacion: request.IdCatOcupacion,
                nombreEmpresaTrabajo: request.NombreEmpresaTrabajo,
                idCatProvinciaTrabajo: request.IdCatProvinciaTrabajo,
                idCatCiudadTrabajo: request.IdCatCiudadTrabajo,
                telefonoTrabajo: request.TelefonoTrabajo,
                usuarioAuditoria: usuarioAuditoria);

            // Guardar en repositorio
            var clienteGuardado = await _repositorio.CrearAsync(cliente, cancellationToken);

            // Mapear a DTO
            var response = new CrearClienteResponse(
                IdClientes: clienteGuardado.IdClientes,
                IdIntervinientes: clienteGuardado.IdIntervinientes,
                FechaCreacion: clienteGuardado.FechaCreacion);

            _logger.LogInformation(
                "Cliente creado exitosamente. IdClientes: {IdClientes}, IdIntervinientes: {IdIntervinientes}",
                clienteGuardado.IdClientes,
                clienteGuardado.IdIntervinientes);

            return Resultado<CrearClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear cliente: {Mensaje}", ex.Message);
            return Resultado<CrearClienteResponse>.Fallo(
                $"Error al crear cliente: {ex.Message}");
        }
    }
}
