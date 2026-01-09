using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) un cliente
/// </summary>
public class EliminarClienteCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILogger<EliminarClienteCasoDeUso> _logger;

    public EliminarClienteCasoDeUso(
        IClienteRepositorio repositorio,
        IContactoRepositorio contactoRepositorio,
        ILogger<EliminarClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de un cliente
    /// </summary>
    public async Task<Resultado<EliminarClienteResponse>> EjecutarAsync(
        EliminarClienteRequest request,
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
                return Resultado<EliminarClienteResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            if (!clienteExistente.Activo)
            {
                return Resultado<EliminarClienteResponse>.Fallo(
                    "El cliente ya está inactivo");
            }

            // Validar que no tenga contactos activos asociados
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                request.IdClientes,
                new ConsultarContactosFiltros(),
                cancellationToken);

            if (contactos.Any(c => c.Activo))
            {
                return Resultado<EliminarClienteResponse>.Fallo(
                    "No se puede eliminar un cliente que tiene contactos activos asociados");
            }

            // Obtener con tracking para actualizar
            var cliente = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdClientes,
                cancellationToken);

            if (cliente == null)
            {
                return Resultado<EliminarClienteResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            // Soft delete usando método de dominio
            cliente.Eliminar(usuarioAuditoria);

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(cliente, cancellationToken);

            // Mapear a DTO
            var response = new EliminarClienteResponse(
                IdClientes: cliente.IdClientes,
                FechaEliminacion: cliente.FechaEliminacion!.Value);

            _logger.LogInformation(
                "Cliente eliminado exitosamente. IdClientes: {IdClientes}",
                cliente.IdClientes);

            return Resultado<EliminarClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar cliente: {Mensaje}", ex.Message);
            return Resultado<EliminarClienteResponse>.Fallo(
                $"Error al eliminar cliente: {ex.Message}");
        }
    }
}
