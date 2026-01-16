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
            throw new Exception($"Error al consultar intervinientes completos: {ex.Message}", ex);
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
        var intervinientesCompletos = new List<IntervinienteCompletaDto>();

        foreach (var intervinienteDto in intervinientesDto)
        {
            var intervinienteEntidad = await _intervinienteRepositorio.ObtenerPorIdAsync(
                intervinienteDto.IdIntervinientes,
                cancellationToken);

            if (intervinienteEntidad == null) continue;

            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                intervinienteEntidad.IdIntervinientes,
                cancellationToken);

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
