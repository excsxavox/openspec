using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarClientesCasoDeUso(
        IClienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error(
                "Error al consultar clientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private static ClienteDto MapearADto(Entidades.Cliente cliente)
    {
        return new ClienteDto(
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
    }
}
