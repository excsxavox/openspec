using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para consultar clientes con filtros y paginación opcional
/// </summary>
public class ConsultarClientesCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly ILogger<ConsultarClientesCasoDeUso> _logger;

    public ConsultarClientesCasoDeUso(
        IClienteRepositorio repositorio,
        ILogger<ConsultarClientesCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de clientes. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ClienteDto>> EjecutarAsync(
        ConsultarClientesRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarClientesFiltros(
                IdInterviniente: request.IdInterviniente,
                IdCatGenero: request.IdCatGenero,
                IdCatEstadoCivil: request.IdCatEstadoCivil,
                IdCatProvinciaResidencia: request.IdCatProvinciaResidencia,
                IdCatCiudadResidencia: request.IdCatCiudadResidencia);

            RespuestaConsultaRepositorio<ClienteDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (clientes, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var clientesDto = clientes.Select(c => MapearADto(c)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<ClienteDto>.ConPaginacion(
                    datos: clientesDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var clientes = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var clientesDto = clientes.Select(c => MapearADto(c)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<ClienteDto>.SinPaginacion(clientesDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar clientes: {Mensaje}", ex.Message);
            throw;
        }
    }

    private static ClienteDto MapearADto(Entidades.Cliente cliente)
    {
        return new ClienteDto(
            IdClientes: cliente.IdClientes,
            IdIntervinientes: cliente.IdIntervinientes,
            IdCatGenero: cliente.IdCatGenero,
            IdCatEstadoCivil: cliente.IdCatEstadoCivil,
            IdCatNacionalidad: cliente.IdCatNacionalidad,
            IdCatProvinciaNacimiento: cliente.IdCatProvinciaNacimiento,
            FechaNacimiento: cliente.FechaNacimiento,
            IdCatProvinciaResidencia: cliente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia: cliente.IdCatCiudadResidencia,
            IdCatOcupacion: cliente.IdCatOcupacion,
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
    }
}
