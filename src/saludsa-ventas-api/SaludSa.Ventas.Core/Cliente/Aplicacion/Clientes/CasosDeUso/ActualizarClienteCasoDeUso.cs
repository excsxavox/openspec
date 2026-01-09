using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un cliente existente
/// </summary>
public class ActualizarClienteCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly ILogger<ActualizarClienteCasoDeUso> _logger;

    public ActualizarClienteCasoDeUso(
        IClienteRepositorio repositorio,
        ILogger<ActualizarClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de un cliente
    /// </summary>
    public async Task<Resultado<ActualizarClienteResponse>> EjecutarAsync(
        ActualizarClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var clienteExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdClientes,
                cancellationToken);

            if (clienteExistente == null)
            {
                return Resultado<ActualizarClienteResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            if (!clienteExistente.Activo)
            {
                return Resultado<ActualizarClienteResponse>.Fallo(
                    "No se puede actualizar un cliente inactivo");
            }

            // Obtener con tracking para actualizar
            var clienteParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdClientes,
                cancellationToken);

            if (clienteParaActualizar == null)
            {
                return Resultado<ActualizarClienteResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            // Actualizar propiedades usando método de dominio
            clienteParaActualizar.Actualizar(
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

            // Guardar cambios
            var clienteActualizado = await _repositorio.ActualizarAsync(clienteParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarClienteResponse(
                IdClientes: clienteActualizado.IdClientes,
                FechaModificacion: clienteActualizado.FechaModificacion);

            _logger.LogInformation(
                "Cliente actualizado exitosamente. IdClientes: {IdClientes}",
                clienteActualizado.IdClientes);

            return Resultado<ActualizarClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar cliente: {Mensaje}", ex.Message);
            return Resultado<ActualizarClienteResponse>.Fallo(
                $"Error al actualizar cliente: {ex.Message}");
        }
    }
}
