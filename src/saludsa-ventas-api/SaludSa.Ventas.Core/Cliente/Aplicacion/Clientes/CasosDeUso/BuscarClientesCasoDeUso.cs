using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para buscar intervinientes por nombres/apellidos y número de identificación (búsqueda LIKE)
/// Solo devuelve intervinientes que tienen un Cliente asociado y que ese Cliente está en la tabla de Ventas como IdClienteTipoTitular
/// </summary>
public class BuscarClientesCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string MensajeErrorBuscarIntervinientes = "Error al buscar intervinientes";

    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public BuscarClientesCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la búsqueda de intervinientes. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// Solo devuelve intervinientes que tienen un Cliente asociado y que ese Cliente está en la tabla de Ventas como IdClienteTipoTitular.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<IntervinienteDto>> EjecutarAsync(
        BuscarClientesRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio de Intervinientes
            // SoloConClienteEnVentas = true para validar que el cliente esté en la tabla de ventas
            var filtros = new ConsultarIntervinientesFiltros(
                IdCompania: request.IdCompania,
                NombresApellidos: request.NombresApellidos,
                NumeroIdentificacionLike: request.NumeroIdentificacion,
                SoloConClienteEnVentas: true);

            RespuestaConsultaRepositorio<IntervinienteDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada directamente en Intervinientes
                var (intervinientes, totalRegistros) = await _intervinienteRepositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var intervinientesDto = intervinientes.Select(MapearIntervinienteADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<IntervinienteDto>.ConPaginacion(
                    datos: intervinientesDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros) directamente en Intervinientes
                var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var intervinientesDto = intervinientes.Select(MapearIntervinienteADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(intervinientesDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajeErrorBuscarIntervinientes,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { ClaveLogIdCompania, request.IdCompania.ToString() }
                });
            throw new InvalidOperationException($"{MensajeErrorBuscarIntervinientes}: {ex.Message}", ex);
        }
    }

    private static IntervinienteDto MapearIntervinienteADto(Entidades.Interviniente interviniente)
    {
        return new IntervinienteDto(
            IdIntervinientes: interviniente.IdIntervinientes,
            IdCompania: interviniente.IdCompania,
            IdCatTipoIdentificacion: interviniente.IdCatTipoIdentificacion,
            NumeroIdentificacion: interviniente.NumeroIdentificacion,
            Nombres: interviniente.Nombres,
            Apellidos: interviniente.Apellidos,
            RazonSocial: interviniente.RazonSocial,
            NombreComercial: interviniente.NombreComercial,
            GiroNegocio: interviniente.GiroNegocio,
            IdCatProvincia: interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad: interviniente.IdCatCiudad ?? string.Empty,
            Direccion: interviniente.Direccion,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular,
            CorreoElectronico: interviniente.CorreoElectronico,
            FechaFallecimiento: interviniente.FechaFallecimiento,
            Activo: interviniente.Activo,
            FechaCreacion: interviniente.FechaCreacion,
            FechaModificacion: interviniente.FechaModificacion,
            UsuarioCreacion: interviniente.UsuarioCreacion,
            UsuarioModificacion: interviniente.UsuarioModificacion);
    }
}
