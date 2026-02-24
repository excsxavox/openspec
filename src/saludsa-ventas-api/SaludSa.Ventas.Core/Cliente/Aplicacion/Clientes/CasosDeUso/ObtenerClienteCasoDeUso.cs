using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un cliente por ID
/// </summary>
public class ObtenerClienteCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly ILogger<ObtenerClienteCasoDeUso> _logger;

    public ObtenerClienteCasoDeUso(
        IClienteRepositorio repositorio,
        ILogger<ObtenerClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de un cliente por ID
    /// </summary>
    public async Task<Resultado<ObtenerClienteResponse>> EjecutarAsync(
        ObtenerClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cliente = await _repositorio.ObtenerPorIdAsync(
                request.IdClientes,
                cancellationToken);

            if (cliente == null)
            {
                return Resultado<ObtenerClienteResponse>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            if (!cliente.Activo)
            {
                return Resultado<ObtenerClienteResponse>.Fallo(
                    "El cliente está inactivo");
            }

            var clienteDto = new ClienteDto(
                IdClientes: cliente.IdClientes,
                IdIntervinientes: cliente.IdIntervinientes,
                IdCatGenero: cliente.IdCatGenero ?? string.Empty,
                IdCatEstadoCivil: cliente.IdCatEstadoCivil ?? string.Empty,
                IdCatNacionalidad: cliente.IdCatNacionalidad ?? string.Empty,
                IdCatProvinciaNacimiento: cliente.IdCatProvinciaNacimiento ?? string.Empty,
                FechaNacimiento: cliente.FechaNacimiento,
                IdCatProvinciaResidencia: cliente.IdCatProvinciaResidencia ?? string.Empty,
                IdCatCiudadResidencia: cliente.IdCatCiudadResidencia ?? string.Empty,
                IdCatOcupacion: cliente.IdCatOcupacion ?? string.Empty,
                NombreEmpresaTrabajo: cliente.NombreEmpresaTrabajo,
                IdCatProvinciaTrabajo: cliente.IdCatProvinciaTrabajo,
                IdCatCiudadTrabajo: cliente.IdCatCiudadTrabajo,
                TelefonoTrabajo: cliente.TelefonoTrabajo,
                Activo: cliente.Activo,
                FechaCreacion: cliente.FechaCreacion,
                FechaModificacion: cliente.FechaModificacion,
                FechaEliminacion: cliente.FechaEliminacion,
                UsuarioCreacion: cliente.UsuarioCreacion,
                UsuarioModificacion: cliente.UsuarioModificacion,
                UsuarioEliminacion: cliente.UsuarioEliminacion);

            var response = new ObtenerClienteResponse(Cliente: clienteDto);

            return Resultado<ObtenerClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cliente: {Mensaje}", ex.Message);
            return Resultado<ObtenerClienteResponse>.Fallo(
                $"Error al obtener cliente: {ex.Message}");
        }
    }
}
