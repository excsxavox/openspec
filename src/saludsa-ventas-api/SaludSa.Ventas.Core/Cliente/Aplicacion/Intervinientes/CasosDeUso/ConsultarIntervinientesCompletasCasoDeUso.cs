using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Caso de uso para consultar intervinientes completos con todas sus relaciones cargadas
/// Soporta búsqueda por IdClientes y NumeroIdentificacion
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public class ConsultarIntervinientesCompletasCasoDeUso
{
    private readonly ConsultarIntervinientesCasoDeUso _consultarIntervinientesCasoDeUso;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarIntervinientesCompletasCasoDeUso(
        ConsultarIntervinientesCasoDeUso consultarIntervinientesCasoDeUso,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _consultarIntervinientesCasoDeUso = consultarIntervinientesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarIntervinientesCasoDeUso));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de intervinientes completos con todas sus relaciones
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<IntervinienteCompletaDto>> EjecutarAsync(
        ConsultarIntervinientesCompletasRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            List<IntervinienteCompletaDto> intervinientesCompletos;

            // Si se busca por IdClientes, obtener interviniente desde el cliente
            if (request.IdClientes.HasValue)
            {
                var cliente = await _clienteRepositorio.ObtenerPorIdAsync(
                    request.IdClientes.Value,
                    cancellationToken);

                if (cliente == null)
                {
                    return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
                }

                // Obtener interviniente del cliente usando repositorio
                var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                    cliente.IdIntervinientes,
                    cancellationToken);

                if (interviniente == null || !interviniente.Activo)
                {
                    return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
                }

                // Cargar relaciones para este interviniente
                var intervinienteCompleto = await CargarRelacionesInterviniente(interviniente, cliente, cancellationToken);
                intervinientesCompletos = new List<IntervinienteCompletaDto> { intervinienteCompleto };
            }
            // Si se busca por NumeroIdentificacion, obtener directamente
            else if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion,
                    cancellationToken);

                if (interviniente == null || !interviniente.Activo || interviniente.IdCompania != request.IdCompania)
                {
                    return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
                }

                // Obtener cliente si existe
                var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                    interviniente.IdIntervinientes,
                    cancellationToken);

                // Cargar relaciones para este interviniente
                var intervinienteCompleto = await CargarRelacionesInterviniente(interviniente, cliente, cancellationToken);
                intervinientesCompletos = new List<IntervinienteCompletaDto> { intervinienteCompleto };
            }
            else
            {
                // Consulta normal usando ConsultarIntervinientesCasoDeUso
                var consultarIntervinientesRequest = new ConsultarIntervinientesRequest(
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    Nombres: request.Nombres,
                    Apellidos: request.Apellidos,
                    IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad);

                // Si hay filtro por IdIntervinientes específico, usar directamente el repositorio
                List<IntervinienteDto> intervinientesFiltrados;
                RespuestaConsultaRepositorio<IntervinienteDto> respuestaIntervinientes;

                if (request.IdIntervinientes.HasValue)
                {
                    // Búsqueda directa por ID (más eficiente)
                    var intervinienteEntidad = await _intervinienteRepositorio.ObtenerPorIdAsync(
                        request.IdIntervinientes.Value,
                        cancellationToken);

                    // Si se busca por IdIntervinientes específico, no filtrar por IdCompania
                    // (permite consultar intervinientes de cualquier empresa)
                    if (intervinienteEntidad == null || !intervinienteEntidad.Activo)
                    {
                        intervinientesFiltrados = new List<IntervinienteDto>();
                        respuestaIntervinientes = RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(intervinientesFiltrados);
                    }
                    else
                    {
                        var intervinienteDto = new IntervinienteDto(
                            IdIntervinientes: intervinienteEntidad.IdIntervinientes,
                            IdCompania: intervinienteEntidad.IdCompania,
                            IdCatTipoIdentificacion: intervinienteEntidad.IdCatTipoIdentificacion,
                            NumeroIdentificacion: intervinienteEntidad.NumeroIdentificacion,
                            Nombres: intervinienteEntidad.Nombres,
                            Apellidos: intervinienteEntidad.Apellidos,
                            RazonSocial: intervinienteEntidad.RazonSocial,
                            NombreComercial: intervinienteEntidad.NombreComercial,
                            GiroNegocio: intervinienteEntidad.GiroNegocio,
                            IdCatProvincia: intervinienteEntidad.IdCatProvincia,
                            IdCatCiudad: intervinienteEntidad.IdCatCiudad,
                            Direccion: intervinienteEntidad.Direccion,
                            Telefono: intervinienteEntidad.Telefono,
                            Celular: intervinienteEntidad.Celular,
                            CorreoElectronico: intervinienteEntidad.CorreoElectronico,
                            Activo: intervinienteEntidad.Activo,
                            FechaCreacion: intervinienteEntidad.FechaCreacion,
                            FechaModificacion: intervinienteEntidad.FechaModificacion,
                            UsuarioCreacion: intervinienteEntidad.UsuarioCreacion,
                            UsuarioModificacion: intervinienteEntidad.UsuarioModificacion);
                        intervinientesFiltrados = new List<IntervinienteDto> { intervinienteDto };
                        respuestaIntervinientes = RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(intervinientesFiltrados);
                    }
                }
                else
                {
                    respuestaIntervinientes = await _consultarIntervinientesCasoDeUso.EjecutarAsync(
                        consultarIntervinientesRequest,
                        request.IdCompania,
                        pagina,
                        tamanoPagina,
                        cancellationToken);
                    intervinientesFiltrados = respuestaIntervinientes.Datos;
                }

                // Para cada interviniente, cargar relaciones
                intervinientesCompletos = new List<IntervinienteCompletaDto>();
                foreach (var intervinienteDto in intervinientesFiltrados)
                {
                    // Obtener entidad interviniente usando repositorio
                    var intervinienteEntidad = await _intervinienteRepositorio.ObtenerPorIdAsync(
                        intervinienteDto.IdIntervinientes,
                        cancellationToken);

                    if (intervinienteEntidad == null) continue;

                    // Obtener cliente si existe
                    var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                        intervinienteEntidad.IdIntervinientes,
                        cancellationToken);

                    // Cargar relaciones
                    var intervinienteCompleto = await CargarRelacionesInterviniente(intervinienteEntidad, cliente, cancellationToken);
                    intervinientesCompletos.Add(intervinienteCompleto);
                }

                // Retornar respuesta con la misma estructura de paginación
                if (pagina.HasValue && tamanoPagina.HasValue)
                {
                    return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.ConPaginacion(
                        datos: intervinientesCompletos,
                        totalRegistros: respuestaIntervinientes.TotalRegistros ?? intervinientesCompletos.Count,
                        pagina: pagina.Value,
                        tamanoPagina: tamanoPagina.Value);
                }
                else
                {
                    return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(intervinientesCompletos);
                }
            }

            // Para búsquedas específicas (IdClientes o NumeroIdentificacion), retornar sin paginación
            return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(intervinientesCompletos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar intervinientes completos",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private async Task<IntervinienteCompletaDto> CargarRelacionesInterviniente(
        Core.Cliente.Dominio.Entidades.Interviniente interviniente,
        Core.Cliente.Dominio.Entidades.Cliente? cliente,
        CancellationToken cancellationToken)
    {
        // Mapear Interviniente a DTO
        var intervinienteDto = new IntervinienteDto(
            IdIntervinientes: interviniente.IdIntervinientes,
            IdCompania: interviniente.IdCompania,
            IdCatTipoIdentificacion: interviniente.IdCatTipoIdentificacion,
            NumeroIdentificacion: interviniente.NumeroIdentificacion,
            Nombres: interviniente.Nombres,
            Apellidos: interviniente.Apellidos,
            RazonSocial: interviniente.RazonSocial,
            NombreComercial: interviniente.NombreComercial,
            GiroNegocio: interviniente.GiroNegocio,
            IdCatProvincia: interviniente.IdCatProvincia,
            IdCatCiudad: interviniente.IdCatCiudad,
            Direccion: interviniente.Direccion,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular,
            CorreoElectronico: interviniente.CorreoElectronico,
            Activo: interviniente.Activo,
            FechaCreacion: interviniente.FechaCreacion,
            FechaModificacion: interviniente.FechaModificacion,
            UsuarioCreacion: interviniente.UsuarioCreacion,
            UsuarioModificacion: interviniente.UsuarioModificacion);

        // Mapear Cliente a DTO si existe
        ClienteDto? clienteDto = null;
        List<ContactoDto> contactosDto = new List<ContactoDto>();

        if (cliente != null)
        {
            clienteDto = new ClienteDto(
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

            // Cargar contactos del cliente
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                cliente.IdClientes,
                new ConsultarContactosFiltros(),
                cancellationToken);

            contactosDto = contactos.Select(c => new ContactoDto(
                IdContactos: c.IdContactos,
                IdClientes: c.IdClientes,
                IdCatTipoContacto: c.IdCatTipoContacto,
                Identificacion: c.Identificacion,
                Nombres: c.Nombres,
                Apellidos: c.Apellidos,
                Correo: c.Correo,
                Telefonos: c.Telefonos,
                Telefono2: c.Telefono2,
                Telefono3: c.Telefono3,
                Activo: c.Activo,
                FechaCreacion: c.FechaCreacion,
                FechaModificacion: c.FechaModificacion,
                FechaEliminacion: c.FechaEliminacion,
                UsuarioCreacion: c.UsuarioCreacion,
                UsuarioModificacion: c.UsuarioModificacion,
                UsuarioEliminacion: c.UsuarioEliminacion)).ToList();
        }

        return new IntervinienteCompletaDto(
            Interviniente: intervinienteDto,
            Cliente: clienteDto,
            Contactos: contactosDto);
    }
}
