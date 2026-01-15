using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para consultar contactos con filtros y paginación opcional
/// </summary>
public class ConsultarContactosCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly ILogger<ConsultarContactosCasoDeUso> _logger;

    public ConsultarContactosCasoDeUso(
        IContactoRepositorio repositorio,
        ILogger<ConsultarContactosCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de contactos. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ContactoDto>> EjecutarAsync(
        Guid idCliente,
        ConsultarContactosRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarContactosFiltros(
                Identificacion: request.Identificacion,
                Nombres: request.Nombres,
                Apellidos: request.Apellidos);

            RespuestaConsultaRepositorio<ContactoDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (contactos, totalRegistros) = await _repositorio.ConsultarAsync(
                    idCliente,
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var contactosDto = contactos.Select(c => MapearADto(c)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<ContactoDto>.ConPaginacion(
                    datos: contactosDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var contactos = await _repositorio.ConsultarTodosAsync(
                    idCliente,
                    filtros,
                    cancellationToken);

                var contactosDto = contactos.Select(c => MapearADto(c)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<ContactoDto>.SinPaginacion(contactosDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar contactos: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    private ContactoDto MapearADto(Contacto contacto)
    {
        return new ContactoDto(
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
    }
}
