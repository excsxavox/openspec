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
            if (request.IdClientes.HasValue)
            {
                return await ConsultarPorIdClienteAsync(request.IdClientes.Value, cancellationToken);
            }

            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                return await ConsultarPorNumeroIdentificacionAsync(request, cancellationToken);
            }

            return await ConsultarIntervinientesAsync(request, pagina, tamanoPagina, cancellationToken);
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
            throw new InvalidOperationException($"Error al consultar intervinientes completos: {ex.Message}", ex);
        }
    }

    private async Task<RespuestaConsultaRepositorio<IntervinienteCompletaDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null)
        {
            return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
        if (interviniente == null || !interviniente.Activo)
        {
            return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
        }

        var intervinienteCompleto = await CargarRelacionesInterviniente(interviniente, cliente, cancellationToken);
        return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto> { intervinienteCompleto });
    }

    private async Task<RespuestaConsultaRepositorio<IntervinienteCompletaDto>> ConsultarPorNumeroIdentificacionAsync(
        ConsultarIntervinientesCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            request.NumeroIdentificacion!,
            cancellationToken);

        if (interviniente == null || !interviniente.Activo || interviniente.IdCompania != request.IdCompania)
        {
            return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto>());
        }

        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, cancellationToken);
        var intervinienteCompleto = await CargarRelacionesInterviniente(interviniente, cliente, cancellationToken);
        return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(new List<IntervinienteCompletaDto> { intervinienteCompleto });
    }

    private async Task<RespuestaConsultaRepositorio<IntervinienteCompletaDto>> ConsultarIntervinientesAsync(
        ConsultarIntervinientesCompletasRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var intervinientesFiltrados = await ObtenerIntervinientesFiltradosAsync(request, pagina, tamanoPagina, cancellationToken);
        var intervinientesCompletos = await CargarRelacionesParaIntervinientesAsync(intervinientesFiltrados.Datos, cancellationToken);

        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.ConPaginacion(
                datos: intervinientesCompletos,
                totalRegistros: intervinientesFiltrados.TotalRegistros ?? intervinientesCompletos.Count,
                pagina: pagina.Value,
                tamanoPagina: tamanoPagina.Value);
        }

        return RespuestaConsultaRepositorio<IntervinienteCompletaDto>.SinPaginacion(intervinientesCompletos);
    }

    private async Task<RespuestaConsultaRepositorio<IntervinienteDto>> ObtenerIntervinientesFiltradosAsync(
        ConsultarIntervinientesCompletasRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (request.IdIntervinientes.HasValue)
        {
            return await ObtenerIntervinientePorIdAsync(request.IdIntervinientes.Value, cancellationToken);
        }

        var consultarIntervinientesRequest = new ConsultarIntervinientesRequest(
            NumeroIdentificacion: request.NumeroIdentificacion,
            Nombres: request.Nombres,
            Apellidos: request.Apellidos,
            IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            IdCatProvincia: request.IdCatProvincia,
            IdCatCiudad: request.IdCatCiudad);

        return await _consultarIntervinientesCasoDeUso.EjecutarAsync(
            consultarIntervinientesRequest,
            request.IdCompania,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    private async Task<RespuestaConsultaRepositorio<IntervinienteDto>> ObtenerIntervinientePorIdAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken)
    {
        var intervinienteEntidad = await _intervinienteRepositorio.ObtenerPorIdAsync(idInterviniente, cancellationToken);

        if (intervinienteEntidad == null || !intervinienteEntidad.Activo)
        {
            return RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(new List<IntervinienteDto>());
        }

        var intervinienteDto = MapearIntervinienteADto(intervinienteEntidad);
        return RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(new List<IntervinienteDto> { intervinienteDto });
    }

    private async Task<List<IntervinienteCompletaDto>> CargarRelacionesParaIntervinientesAsync(
        List<IntervinienteDto> intervinientesDto,
        CancellationToken cancellationToken)
    {
        if (intervinientesDto.Count == 0)
        {
            return new List<IntervinienteCompletaDto>();
        }

        // Obtener todos los intervinientes de una vez
        var idsIntervinientes = intervinientesDto.Select(dto => dto.IdIntervinientes).ToList();
        var intervinientesEntidades = await _intervinienteRepositorio.ObtenerPorIdsAsync(idsIntervinientes, cancellationToken);
        var intervinientesDict = intervinientesEntidades.ToDictionary(i => i.IdIntervinientes);

        // Obtener todos los clientes de una vez
        var clientesDict = new Dictionary<Guid, Dominio.Entidades.Cliente>();
        foreach (var idInterviniente in idsIntervinientes)
        {
            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(idInterviniente, cancellationToken);
            if (cliente != null)
            {
                clientesDict[idInterviniente] = cliente;
            }
        }

        // Construir los DTOs completos
        var intervinientesCompletos = new List<IntervinienteCompletaDto>();
        foreach (var intervinienteDto in intervinientesDto)
        {
            if (!intervinientesDict.TryGetValue(intervinienteDto.IdIntervinientes, out var intervinienteEntidad))
            {
                continue;
            }

            clientesDict.TryGetValue(intervinienteEntidad.IdIntervinientes, out var cliente);
            var intervinienteCompleto = await CargarRelacionesInterviniente(intervinienteEntidad, cliente, cancellationToken);
            intervinientesCompletos.Add(intervinienteCompleto);
        }

        return intervinientesCompletos;
    }

    private static IntervinienteDto MapearIntervinienteADto(Dominio.Entidades.Interviniente interviniente)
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

    private async Task<IntervinienteCompletaDto> CargarRelacionesInterviniente(
        Core.Cliente.Dominio.Entidades.Interviniente interviniente,
        Core.Cliente.Dominio.Entidades.Cliente? cliente,
        CancellationToken cancellationToken)
    {
        var intervinienteDto = MapearIntervinienteADto(interviniente);
        var clienteDto = cliente != null ? MapearClienteADto(cliente) : null;
        var contactosDto = cliente != null 
            ? await CargarContactosClienteAsync(cliente.IdClientes, cancellationToken)
            : new List<ContactoDto>();

        return new IntervinienteCompletaDto(
            Interviniente: intervinienteDto,
            Cliente: clienteDto,
            Contactos: contactosDto);
    }

    private static ClienteDto MapearClienteADto(Core.Cliente.Dominio.Entidades.Cliente cliente)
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

    private async Task<List<ContactoDto>> CargarContactosClienteAsync(
        Guid idClientes,
        CancellationToken cancellationToken)
    {
        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            idClientes,
            new ConsultarContactosFiltros(),
            cancellationToken);

        return contactos.Select(MapearContactoADto).ToList();
    }

    private static ContactoDto MapearContactoADto(Core.Cliente.Dominio.Entidades.Contacto contacto)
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
            Activo: contacto.Activo,
            FechaCreacion: contacto.FechaCreacion,
            FechaModificacion: contacto.FechaModificacion,
            FechaEliminacion: contacto.FechaEliminacion,
            UsuarioCreacion: contacto.UsuarioCreacion,
            UsuarioModificacion: contacto.UsuarioModificacion,
            UsuarioEliminacion: contacto.UsuarioEliminacion);
    }
}
