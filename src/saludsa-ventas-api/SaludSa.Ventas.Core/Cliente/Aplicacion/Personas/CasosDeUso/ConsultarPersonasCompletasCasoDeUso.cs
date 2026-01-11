using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar personas completas con todas sus relaciones cargadas
/// Soporta búsqueda por IdClientes y NumeroIdentificacion
/// </summary>
public class ConsultarPersonasCompletasCasoDeUso
{
    private readonly ConsultarPersonasCasoDeUso _consultarPersonasCasoDeUso;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IPersonaRepositorio _personaRepositorio;
    private readonly ILogger<ConsultarPersonasCompletasCasoDeUso> _logger;

    public ConsultarPersonasCompletasCasoDeUso(
        ConsultarPersonasCasoDeUso consultarPersonasCasoDeUso,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IPersonaRepositorio personaRepositorio,
        ILogger<ConsultarPersonasCompletasCasoDeUso> logger)
    {
        _consultarPersonasCasoDeUso = consultarPersonasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPersonasCasoDeUso));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _personaRepositorio = personaRepositorio ?? throw new ArgumentNullException(nameof(personaRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de personas completas con todas sus relaciones
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<PersonaCompletaDto>> EjecutarAsync(
        ConsultarPersonasCompletasRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            List<PersonaCompletaDto> personasCompletas;

            // Si se busca por IdClientes, obtener persona desde el cliente
            if (request.IdClientes.HasValue)
            {
                var cliente = await _clienteRepositorio.ObtenerPorIdAsync(
                    request.IdClientes.Value,
                    cancellationToken);

                if (cliente == null)
                {
                    return RespuestaConsultaRepositorio<PersonaCompletaDto>.SinPaginacion(new List<PersonaCompletaDto>());
                }

                // Obtener persona del cliente usando repositorio
                var persona = await _personaRepositorio.ObtenerPorIdAsync(
                    cliente.IdPersonas,
                    cancellationToken);

                if (persona == null || !persona.Activo)
                {
                    return RespuestaConsultaRepositorio<PersonaCompletaDto>.SinPaginacion(new List<PersonaCompletaDto>());
                }

                // Cargar relaciones para esta persona
                var personaCompleta = await CargarRelacionesPersona(persona, cliente, cancellationToken);
                personasCompletas = new List<PersonaCompletaDto> { personaCompleta };
            }
            // Si se busca por NumeroIdentificacion, obtener directamente
            else if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var persona = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion,
                    cancellationToken);

                if (persona == null || !persona.Activo || persona.IdCompania != request.IdCompania)
                {
                    return RespuestaConsultaRepositorio<PersonaCompletaDto>.SinPaginacion(new List<PersonaCompletaDto>());
                }

                // Obtener cliente si existe
                var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                    persona.IdPersonas,
                    cancellationToken);

                // Cargar relaciones para esta persona
                var personaCompleta = await CargarRelacionesPersona(persona, cliente, cancellationToken);
                personasCompletas = new List<PersonaCompletaDto> { personaCompleta };
            }
            else
            {
                // Consulta normal usando ConsultarPersonasCasoDeUso
                var consultarPersonasRequest = new ConsultarPersonasRequest(
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    Nombres: request.Nombres,
                    Apellidos: request.Apellidos,
                    IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad);

                // Si hay filtro por IdPersonas específico, usar directamente el repositorio
                List<PersonaDto> personasFiltradas;
                RespuestaConsultaRepositorio<PersonaDto> respuestaPersonas;

                if (request.IdPersonas.HasValue)
                {
                    // Búsqueda directa por ID (más eficiente)
                    var personaEntidad = await _personaRepositorio.ObtenerPorIdAsync(
                        request.IdPersonas.Value,
                        cancellationToken);

                    // Si se busca por IdPersonas específico, no filtrar por IdCompania
                    // (permite consultar personas de cualquier empresa)
                    if (personaEntidad == null || !personaEntidad.Activo)
                    {
                        personasFiltradas = new List<PersonaDto>();
                        respuestaPersonas = RespuestaConsultaRepositorio<PersonaDto>.SinPaginacion(personasFiltradas);
                    }
                    else
                    {
                        var personaDto = new PersonaDto(
                            IdPersonas: personaEntidad.IdPersonas,
                            IdCompania: personaEntidad.IdCompania,
                            IdCatTipoIdentificacion: personaEntidad.IdCatTipoIdentificacion,
                            NumeroIdentificacion: personaEntidad.NumeroIdentificacion,
                            Nombres: personaEntidad.Nombres,
                            Apellidos: personaEntidad.Apellidos,
                            IdCatProvincia: personaEntidad.IdCatProvincia,
                            IdCatCiudad: personaEntidad.IdCatCiudad,
                            Direccion: personaEntidad.Direccion,
                            Telefono: personaEntidad.Telefono,
                            Celular: personaEntidad.Celular,
                            CorreoElectronico: personaEntidad.CorreoElectronico,
                            Activo: personaEntidad.Activo,
                            FechaCreacion: personaEntidad.FechaCreacion,
                            FechaModificacion: personaEntidad.FechaModificacion,
                            UsuarioCreacion: personaEntidad.UsuarioCreacion,
                            UsuarioModificacion: personaEntidad.UsuarioModificacion);
                        personasFiltradas = new List<PersonaDto> { personaDto };
                        respuestaPersonas = RespuestaConsultaRepositorio<PersonaDto>.SinPaginacion(personasFiltradas);
                    }
                }
                else
                {
                    respuestaPersonas = await _consultarPersonasCasoDeUso.EjecutarAsync(
                        consultarPersonasRequest,
                        request.IdCompania,
                        pagina,
                        tamanoPagina,
                        cancellationToken);
                    personasFiltradas = respuestaPersonas.Datos;
                }

                // Para cada persona, cargar relaciones
                personasCompletas = new List<PersonaCompletaDto>();
                foreach (var personaDto in personasFiltradas)
                {
                    // Obtener entidad persona usando repositorio
                    var personaEntidad = await _personaRepositorio.ObtenerPorIdAsync(
                        personaDto.IdPersonas,
                        cancellationToken);

                    if (personaEntidad == null) continue;

                    // Obtener cliente si existe
                    var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                        personaEntidad.IdPersonas,
                        cancellationToken);

                    // Cargar relaciones
                    var personaCompleta = await CargarRelacionesPersona(personaEntidad, cliente, cancellationToken);
                    personasCompletas.Add(personaCompleta);
                }

                // Retornar respuesta con la misma estructura de paginación
                if (pagina.HasValue && tamanoPagina.HasValue)
                {
                    return RespuestaConsultaRepositorio<PersonaCompletaDto>.ConPaginacion(
                        datos: personasCompletas,
                        totalRegistros: respuestaPersonas.TotalRegistros ?? personasCompletas.Count,
                        pagina: pagina.Value,
                        tamanoPagina: tamanoPagina.Value);
                }
                else
                {
                    return RespuestaConsultaRepositorio<PersonaCompletaDto>.SinPaginacion(personasCompletas);
                }
            }

            // Para búsquedas específicas (IdClientes o NumeroIdentificacion), retornar sin paginación
            return RespuestaConsultaRepositorio<PersonaCompletaDto>.SinPaginacion(personasCompletas);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar personas completas: {Mensaje}", ex.Message);
            throw;
        }
    }

    private async Task<PersonaCompletaDto> CargarRelacionesPersona(
        Core.Cliente.Dominio.Entidades.Persona persona,
        Core.Cliente.Dominio.Entidades.Cliente? cliente,
        CancellationToken cancellationToken)
    {
        // Mapear Persona a DTO
        var personaDto = new PersonaDto(
            IdPersonas: persona.IdPersonas,
            IdCompania: persona.IdCompania,
            IdCatTipoIdentificacion: persona.IdCatTipoIdentificacion,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            Nombres: persona.Nombres,
            Apellidos: persona.Apellidos,
            IdCatProvincia: persona.IdCatProvincia,
            IdCatCiudad: persona.IdCatCiudad,
            Direccion: persona.Direccion,
            Telefono: persona.Telefono,
            Celular: persona.Celular,
            CorreoElectronico: persona.CorreoElectronico,
            Activo: persona.Activo,
            FechaCreacion: persona.FechaCreacion,
            FechaModificacion: persona.FechaModificacion,
            UsuarioCreacion: persona.UsuarioCreacion,
            UsuarioModificacion: persona.UsuarioModificacion);

        // Mapear Cliente a DTO si existe
        ClienteDto? clienteDto = null;
        List<ContactoDto> contactosDto = new List<ContactoDto>();

        if (cliente != null)
        {
            clienteDto = new ClienteDto(
                IdClientes: cliente.IdClientes,
                IdPersonas: cliente.IdPersonas,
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
                Identificacion: c.Identificacion,
                Nombres: c.Nombres,
                Apellidos: c.Apellidos,
                Correo: c.Correo,
                Telefono1: c.Telefono1,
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

        return new PersonaCompletaDto(
            Persona: personaDto,
            Cliente: clienteDto,
            Contactos: contactosDto);
    }
}
