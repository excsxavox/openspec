using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoDesencriptacionHelper;
using SaludSa.Ventas.Infraestructura.DbContext;
using ActualizarClienteRequest = SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarClienteRequest;
using ActualizarContactoRequest = SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarContactoRequest;
using ActualizarMetodoPagoClienteIntervinienteRequest = SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarMetodoPagoClienteIntervinienteRequest;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para actualización parcial de un interviniente completo
/// Solo actualiza los campos que vengan en el request (no null)
/// Los campos que no vengan se mantienen como están en la base de datos
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public class ActualizarIntervinienteCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ActualizarIntervinienteCompletaCasoDeUso> _logger;

    public ActualizarIntervinienteCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<ActualizarIntervinienteCompletaCasoDeUso> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización parcial de un interviniente completo
    /// </summary>
    public async Task<Resultado<GuardarIntervinienteCompletaResponse>> EjecutarAsync(
        ActualizarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // Validar IdCompania
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo("El IdCompania es requerido");
        }
        
        // Asignar IdCompania del token al request si no viene o es diferente
        if (request.IdCompania == Guid.Empty || request.IdCompania != idCompania)
        {
            request.IdCompania = idCompania;
        }

        // Usar ExecutionStrategy para manejar errores transitorios y reintentos
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var interviniente = await ObtenerYValidarIntervinienteAsync(request, cancellationToken);
                if (interviniente.EsFallido)
                    return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(interviniente.Errores);

                var intervinienteEntidad = interviniente.Valor!;
                await ActualizarIntervinienteAsync(intervinienteEntidad, request, idCompania, usuarioAuditoria, cancellationToken);

                var clienteInfo = await ProcesarClienteYRelacionesAsync(request, intervinienteEntidad, usuarioAuditoria, cancellationToken);
                if (clienteInfo.EsFallido)
                    return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(clienteInfo.Errores);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return CrearRespuestaExito(intervinienteEntidad, clienteInfo.Valor!);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _loggerEventGrid.Error(
                    "Error en transacción de ActualizarIntervinienteCompleta",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Mensaje", ex.Message },
                        { "InnerException", ex.InnerException?.Message ?? string.Empty },
                        { "StackTrace", ex.StackTrace ?? string.Empty }
                    });

                var mensajeError = ex.InnerException != null
                    ? $"{ex.Message} | Inner: {ex.InnerException.Message}"
                    : ex.Message;

                return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                    $"Error al actualizar interviniente: {mensajeError}");
            }
        });
    }

    private async Task<Resultado<Interviniente>> ObtenerYValidarIntervinienteAsync(
        ActualizarIntervinienteCompletaRequest request,
        CancellationToken cancellationToken)
    {
        var interviniente = await _context.Intervinientes
            .FirstOrDefaultAsync(p => p.IdIntervinientes == request.IdIntervinientes && p.Activo, cancellationToken);

        if (interviniente == null)
        {
            return Resultado<Interviniente>.Fallo(
                $"No se encontró el interviniente con ID {request.IdIntervinientes}");
        }

        if (interviniente.IdCompania != request.IdCompania)
        {
            return Resultado<Interviniente>.Fallo(
                "El interviniente no pertenece a la compañía especificada");
        }

        return Resultado<Interviniente>.Exito(interviniente);
    }

    private async Task ActualizarIntervinienteAsync(
        Interviniente interviniente,
        ActualizarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var valoresActualizados = CombinarValoresInterviniente(request, interviniente);

        if (valoresActualizados.NumeroIdentificacion != interviniente.NumeroIdentificacion &&
            valoresActualizados.NumeroIdentificacion != null)
        {
            await ValidarNumeroIdentificacionUnicoAsync(
                valoresActualizados.NumeroIdentificacion, idCompania, request.IdIntervinientes, cancellationToken);
        }

        var datosInterviniente = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: valoresActualizados.IdCatTipoIdentificacion,
            NumeroIdentificacion: valoresActualizados.NumeroIdentificacion,
            Nombres: valoresActualizados.Nombres,
            Apellidos: valoresActualizados.Apellidos,
            IdCatProvincia: valoresActualizados.IdCatProvincia,
            IdCatCiudad: valoresActualizados.IdCatCiudad,
            Direccion: valoresActualizados.Direccion,
            RazonSocial: valoresActualizados.RazonSocial,
            NombreComercial: valoresActualizados.NombreComercial,
            GiroNegocio: valoresActualizados.GiroNegocio,
            Telefono: valoresActualizados.Telefono,
            CorreoElectronico: valoresActualizados.CorreoElectronico,
            Celular: valoresActualizados.Celular);

        interviniente.Actualizar(datosInterviniente, usuarioAuditoria);
    }

    private static (string IdCatTipoIdentificacion, string? NumeroIdentificacion, string? Nombres, string? Apellidos,
        string? RazonSocial, string? NombreComercial, string? GiroNegocio, string IdCatProvincia, string IdCatCiudad,
        string Direccion, string Telefono, string? Celular, string CorreoElectronico)
        CombinarValoresInterviniente(ActualizarIntervinienteCompletaRequest request, Interviniente interviniente)
    {
        return (
            IdCatTipoIdentificacion: request.IdCatTipoIdentificacion ?? interviniente.IdCatTipoIdentificacion,
            NumeroIdentificacion: request.NumeroIdentificacion ?? interviniente.NumeroIdentificacion,
            Nombres: request.Nombres ?? interviniente.Nombres,
            Apellidos: request.Apellidos ?? interviniente.Apellidos,
            RazonSocial: request.RazonSocial ?? interviniente.RazonSocial,
            NombreComercial: request.NombreComercial ?? interviniente.NombreComercial,
            GiroNegocio: request.GiroNegocio ?? interviniente.GiroNegocio,
            IdCatProvincia: (request.IdCatProvincia ?? interviniente.IdCatProvincia) ?? string.Empty,
            IdCatCiudad: (request.IdCatCiudad ?? interviniente.IdCatCiudad) ?? string.Empty,
            Direccion: request.Direccion ?? interviniente.Direccion,
            Telefono: request.Telefono ?? interviniente.Telefono ?? string.Empty,
            Celular: request.Celular ?? interviniente.Celular,
            CorreoElectronico: request.CorreoElectronico ?? interviniente.CorreoElectronico ?? string.Empty
        );
    }

    private async Task ValidarNumeroIdentificacionUnicoAsync(
        string numeroIdentificacion,
        Guid idCompania,
        Guid idIntervinienteActual,
        CancellationToken cancellationToken)
    {
        var intervinienteConMismoNumero = await _context.Intervinientes
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.NumeroIdentificacion == numeroIdentificacion &&
                p.IdCompania == idCompania &&
                p.IdIntervinientes != idIntervinienteActual &&
                p.Activo,
                cancellationToken);

        if (intervinienteConMismoNumero != null)
        {
            throw new InvalidOperationException(
                $"Ya existe otro interviniente activo con el número de identificación {numeroIdentificacion}");
        }
    }

    private async Task<Resultado<(ClienteDto? Cliente, List<ContactoDto> Contactos, List<MetodoPagoClienteDto> MetodosPago)>> ProcesarClienteYRelacionesAsync(
        ActualizarIntervinienteCompletaRequest request,
        Interviniente interviniente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Cliente != null)
        {
            return await ProcesarClienteConRelacionesAsync(request.Cliente, interviniente, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CargarClienteExistenteConRelacionesAsync(interviniente, cancellationToken);
        }
    }

    private async Task<Resultado<(ClienteDto? Cliente, List<ContactoDto> Contactos, List<MetodoPagoClienteDto> MetodosPago)>> ProcesarClienteConRelacionesAsync(
        ActualizarClienteRequest clienteRequest,
        Interviniente interviniente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultadoCliente = await ProcesarClienteAsync(
            clienteRequest,
            interviniente.IdIntervinientes,
            usuarioAuditoria,
            cancellationToken);

        if (resultadoCliente.EsFallido)
        {
            return Resultado<(ClienteDto?, List<ContactoDto>, List<MetodoPagoClienteDto>)>.Fallo(resultadoCliente.Errores);
        }

        var clienteDto = resultadoCliente.Valor!;
        var contactosDto = await CargarContactosAsync(clienteDto.IdClientes, cancellationToken);
        var metodosPagoDto = await CargarMetodosPagoAsync(clienteDto.IdClientes, cancellationToken);

        return Resultado<(ClienteDto?, List<ContactoDto>, List<MetodoPagoClienteDto>)>.Exito(
            (clienteDto, contactosDto, metodosPagoDto));
    }

    private async Task<Resultado<(ClienteDto? Cliente, List<ContactoDto> Contactos, List<MetodoPagoClienteDto> MetodosPago)>> CargarClienteExistenteConRelacionesAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken)
    {
        var clienteExistente = await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdIntervinientes == interviniente.IdIntervinientes && c.Activo, cancellationToken);

        if (clienteExistente == null)
        {
            return Resultado<(ClienteDto?, List<ContactoDto>, List<MetodoPagoClienteDto>)>.Exito(
                (null, new List<ContactoDto>(), new List<MetodoPagoClienteDto>()));
        }

        var clienteDto = MapearClienteADto(clienteExistente).Valor!;
        var contactosDto = await CargarContactosAsync(clienteDto.IdClientes, cancellationToken);
        var metodosPagoDto = await CargarMetodosPagoAsync(clienteDto.IdClientes, cancellationToken);

        return Resultado<(ClienteDto?, List<ContactoDto>, List<MetodoPagoClienteDto>)>.Exito(
            (clienteDto, contactosDto, metodosPagoDto));
    }

    private async Task<List<ContactoDto>> CargarContactosAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var contactos = await _context.Contactos
            .AsNoTracking()
            .Where(c => c.IdClientes == idCliente && c.Activo)
            .ToListAsync(cancellationToken);

        return contactos.Select(c => new ContactoDto(
            IdContactos: c.IdContactos,
            IdClientes: c.IdClientes,
            IdCatTipoContacto: c.IdCatTipoContacto,
            Identificacion: c.Identificacion,
            Nombres: c.Nombres,
            Apellidos: c.Apellidos,
            Correo: c.Correo,
            Telefonos: c.Telefonos,
            Activo: c.Activo,
            FechaCreacion: c.FechaCreacion,
            FechaModificacion: c.FechaModificacion,
            FechaEliminacion: c.FechaEliminacion,
            UsuarioCreacion: c.UsuarioCreacion,
            UsuarioModificacion: c.UsuarioModificacion,
            UsuarioEliminacion: c.UsuarioEliminacion)).ToList();
    }

    private async Task<List<MetodoPagoClienteDto>> CargarMetodosPagoAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var metodosPago = await _context.MetodosPagoClientes
            .AsNoTracking()
            .Where(mp => mp.IdClientes == idCliente && mp.Activo)
            .ToListAsync(cancellationToken);

        return metodosPago.Select(mp => MapearMetodoPagoClienteADto(mp)).ToList();
    }

    private static Resultado<GuardarIntervinienteCompletaResponse> CrearRespuestaExito(
        Interviniente interviniente,
        (ClienteDto? Cliente, List<ContactoDto> Contactos, List<MetodoPagoClienteDto> MetodosPago) clienteInfo)
    {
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
            IdCatProvincia: interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad: interviniente.IdCatCiudad ?? string.Empty,
            Direccion: interviniente.Direccion,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular,
            CorreoElectronico: interviniente.CorreoElectronico,
            Activo: interviniente.Activo,
            FechaCreacion: interviniente.FechaCreacion,
            FechaModificacion: interviniente.FechaModificacion,
            UsuarioCreacion: interviniente.UsuarioCreacion,
            UsuarioModificacion: interviniente.UsuarioModificacion);

        var response = new GuardarIntervinienteCompletaResponse(
            Interviniente: intervinienteDto,
            Cliente: clienteInfo.Cliente ?? null,
            Contactos: clienteInfo.Contactos ?? new List<ContactoDto>(),
            MetodosPago: clienteInfo.MetodosPago ?? new List<MetodoPagoClienteDto>());

        return Resultado<GuardarIntervinienteCompletaResponse>.Exito(response);
    }

    /// <summary>
    /// Procesa un cliente: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<ClienteDto>> ProcesarClienteAsync(
        ActualizarClienteRequest request,
        Guid idIntervinientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esActualizacion = request.IdClientes.HasValue && request.IdClientes.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarClienteExistenteAsync(request, idIntervinientes, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoClienteAsync(request, idIntervinientes, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<ClienteDto>> ActualizarClienteExistenteAsync(
        ActualizarClienteRequest request,
        Guid idIntervinientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idCliente = request.IdClientes!.Value;
        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.IdClientes == idCliente, cancellationToken);

        if (cliente == null)
        {
            return Resultado<ClienteDto>.Fallo($"No se encontró el cliente con ID {request.IdClientes}");
        }

        if (cliente.IdIntervinientes != idIntervinientes)
        {
            return Resultado<ClienteDto>.Fallo("El cliente no pertenece a este interviniente");
        }

        var valoresActualizados = CombinarValoresCliente(request, cliente);
        var configuracion = new Cliente.ClienteConfiguracion
        {
            IdCatGenero = valoresActualizados.IdCatGenero,
            IdCatEstadoCivil = valoresActualizados.IdCatEstadoCivil,
            IdCatNacionalidad = valoresActualizados.IdCatNacionalidad,
            IdCatProvinciaNacimiento = valoresActualizados.IdCatProvinciaNacimiento,
            FechaNacimiento = valoresActualizados.FechaNacimiento,
            IdCatProvinciaResidencia = valoresActualizados.IdCatProvinciaResidencia,
            IdCatCiudadResidencia = valoresActualizados.IdCatCiudadResidencia,
            IdCatOcupacion = valoresActualizados.IdCatOcupacion,
            NombreEmpresaTrabajo = valoresActualizados.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = valoresActualizados.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = valoresActualizados.IdCatCiudadTrabajo,
            TelefonoTrabajo = valoresActualizados.TelefonoTrabajo
        };
        
        cliente.Actualizar(configuracion, usuarioAuditoria);

        var resultadoRelaciones = await ProcesarRelacionesClienteAsync(request, cliente, usuarioAuditoria, cancellationToken);
        if (resultadoRelaciones.EsFallido)
        {
            return Resultado<ClienteDto>.Fallo(resultadoRelaciones.Errores);
        }

        return MapearClienteADto(cliente);
    }

    private async Task<Resultado<ClienteDto>> CrearNuevoClienteAsync(
        ActualizarClienteRequest request,
        Guid idIntervinientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosCliente(request);
        if (validacion != null)
        {
            return Resultado<ClienteDto>.Fallo(validacion);
        }

        var configuracion = new Cliente.ClienteConfiguracion
        {
            IdCatGenero = request.IdCatGenero!,
            IdCatEstadoCivil = request.IdCatEstadoCivil!,
            IdCatNacionalidad = request.IdCatNacionalidad!,
            IdCatProvinciaNacimiento = request.IdCatProvinciaNacimiento!,
            FechaNacimiento = request.FechaNacimiento!.Value,
            IdCatProvinciaResidencia = request.IdCatProvinciaResidencia!,
            IdCatCiudadResidencia = request.IdCatCiudadResidencia!,
            IdCatOcupacion = request.IdCatOcupacion!,
            NombreEmpresaTrabajo = request.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = request.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = request.IdCatCiudadTrabajo,
            TelefonoTrabajo = request.TelefonoTrabajo
        };
        
        var cliente = new Cliente(idIntervinientes, configuracion, usuarioAuditoria);

        await _context.Clientes.AddAsync(cliente, cancellationToken);

        var resultadoRelaciones = await ProcesarRelacionesClienteAsync(request, cliente, usuarioAuditoria, cancellationToken);
        if (resultadoRelaciones.EsFallido)
        {
            return Resultado<ClienteDto>.Fallo(resultadoRelaciones.Errores);
        }

        return MapearClienteADto(cliente);
    }

    private static (string IdCatGenero, string IdCatEstadoCivil, string IdCatNacionalidad, string IdCatProvinciaNacimiento,
        DateTime FechaNacimiento, string IdCatProvinciaResidencia, string IdCatCiudadResidencia, string IdCatOcupacion,
        string? NombreEmpresaTrabajo, string? IdCatProvinciaTrabajo, string? IdCatCiudadTrabajo, string? TelefonoTrabajo)
        CombinarValoresCliente(ActualizarClienteRequest request, Cliente cliente)
    {
        DateTime? fechaNacimiento = request.FechaNacimiento.HasValue ? request.FechaNacimiento.Value : cliente.FechaNacimiento;
        
        return (
            IdCatGenero: !string.IsNullOrWhiteSpace(request.IdCatGenero) ? request.IdCatGenero! : cliente.IdCatGenero,
            IdCatEstadoCivil: !string.IsNullOrWhiteSpace(request.IdCatEstadoCivil) ? request.IdCatEstadoCivil! : cliente.IdCatEstadoCivil,
            IdCatNacionalidad: !string.IsNullOrWhiteSpace(request.IdCatNacionalidad) ? request.IdCatNacionalidad! : cliente.IdCatNacionalidad,
            IdCatProvinciaNacimiento: !string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento) ? request.IdCatProvinciaNacimiento! : cliente.IdCatProvinciaNacimiento,
            FechaNacimiento: fechaNacimiento.GetValueOrDefault(),
            IdCatProvinciaResidencia: !string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia) ? request.IdCatProvinciaResidencia! : cliente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia: !string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia) ? request.IdCatCiudadResidencia! : cliente.IdCatCiudadResidencia,
            IdCatOcupacion: !string.IsNullOrWhiteSpace(request.IdCatOcupacion) ? request.IdCatOcupacion! : cliente.IdCatOcupacion,
            NombreEmpresaTrabajo: request.NombreEmpresaTrabajo ?? cliente.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo: !string.IsNullOrWhiteSpace(request.IdCatProvinciaTrabajo) ? request.IdCatProvinciaTrabajo : cliente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo: !string.IsNullOrWhiteSpace(request.IdCatCiudadTrabajo) ? request.IdCatCiudadTrabajo : cliente.IdCatCiudadTrabajo,
            TelefonoTrabajo: request.TelefonoTrabajo ?? cliente.TelefonoTrabajo
        );
    }

    private static string? ValidarCamposObligatoriosCliente(ActualizarClienteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatGenero))
            return "El IdCatGenero es requerido para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatEstadoCivil))
            return "El IdCatEstadoCivil es requerido para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatNacionalidad))
            return "El IdCatNacionalidad es requerido para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento))
            return "El IdCatProvinciaNacimiento es requerido para crear un nuevo cliente";

        if (!request.FechaNacimiento.HasValue)
            return "La FechaNacimiento es requerida para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia))
            return "El IdCatProvinciaResidencia es requerido para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia))
            return "El IdCatCiudadResidencia es requerido para crear un nuevo cliente";

        if (string.IsNullOrWhiteSpace(request.IdCatOcupacion))
            return "El IdCatOcupacion es requerido para crear un nuevo cliente";

        return null;
    }

    private async Task<Resultado> ProcesarRelacionesClienteAsync(
        ActualizarClienteRequest request,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Contactos != null && request.Contactos.Count > 0)
        {
            var resultadoContactos = await ProcesarContactosClienteAsync(request.Contactos, cliente, usuarioAuditoria, cancellationToken);
            if (resultadoContactos.EsFallido)
            {
                return resultadoContactos;
            }
        }

        if (request.MetodosPago != null && request.MetodosPago.Count > 0)
        {
            var resultadoMetodosPago = await ProcesarMetodosPagoClienteAsync(request.MetodosPago, cliente, usuarioAuditoria, cancellationToken);
            if (resultadoMetodosPago.EsFallido)
            {
                return resultadoMetodosPago;
            }
        }

        return Resultado.Exito();
    }

    private async Task<Resultado> ProcesarContactosClienteAsync(
        List<ActualizarContactoRequest> contactos,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var contactoRequest in contactos)
        {
            var resultadoContacto = await ProcesarContactoAsync(
                contactoRequest,
                cliente.IdClientes,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoContacto.EsFallido)
            {
                return Resultado.Fallo(resultadoContacto.Errores);
            }
        }

        return Resultado.Exito();
    }

    private async Task<Resultado> ProcesarMetodosPagoClienteAsync(
        List<ActualizarMetodoPagoClienteIntervinienteRequest> metodosPago,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var metodoPagoRequest in metodosPago)
        {
            var resultadoMetodoPago = await ProcesarMetodoPagoClienteAsync(
                metodoPagoRequest,
                cliente.IdClientes,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoMetodoPago.EsFallido)
            {
                return Resultado.Fallo(resultadoMetodoPago.Errores);
            }
        }

        return Resultado.Exito();
    }

    private static Resultado<ClienteDto> MapearClienteADto(Cliente cliente)
    {
        return Resultado<ClienteDto>.Exito(new ClienteDto(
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
            UsuarioEliminacion: cliente.UsuarioEliminacion));
    }

    /// <summary>
    /// Procesa un contacto: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<ContactoDto>> ProcesarContactoAsync(
        ActualizarContactoRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esActualizacion = request.IdContactos.HasValue && request.IdContactos.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarContactoExistenteAsync(request, idClientes, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoContactoAsync(request, idClientes, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<ContactoDto>> ActualizarContactoExistenteAsync(
        ActualizarContactoRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contacto = await _context.Contactos
            .FirstOrDefaultAsync(c => c.IdContactos == request.IdContactos!.Value, cancellationToken);

        if (contacto == null)
        {
            return Resultado<ContactoDto>.Fallo($"No se encontró el contacto con ID {request.IdContactos}");
        }

        if (contacto.IdClientes != idClientes)
        {
            return Resultado<ContactoDto>.Fallo("El contacto no pertenece a este cliente");
        }

        var valoresActualizados = CombinarValoresContacto(request, contacto);
        var configuracionContacto = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = valoresActualizados.IdCatTipoContacto,
            Identificacion = valoresActualizados.Identificacion,
            Nombres = valoresActualizados.Nombres,
            Apellidos = valoresActualizados.Apellidos,
            Correo = valoresActualizados.Correo,
            Telefonos = valoresActualizados.Telefonos
        };

        contacto.Actualizar(configuracionContacto, usuarioAuditoria);

        return MapearContactoADto(contacto);
    }

    private async Task<Resultado<ContactoDto>> CrearNuevoContactoAsync(
        ActualizarContactoRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosContacto(request);
        if (validacion != null)
        {
            return Resultado<ContactoDto>.Fallo(validacion);
        }

        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = request.IdCatTipoContacto ?? string.Empty,
            Identificacion = request.Identificacion ?? string.Empty,
            Nombres = request.Nombres ?? string.Empty,
            Apellidos = request.Apellidos ?? string.Empty,
            Correo = request.Correo ?? string.Empty,
            Telefonos = request.Telefonos ?? string.Empty
        };
        
        var contacto = new Contacto(idClientes, configuracion, usuarioAuditoria);

        await _context.Contactos.AddAsync(contacto, cancellationToken);
        return MapearContactoADto(contacto);
    }

    private static (string IdCatTipoContacto, string Identificacion, string Nombres, string Apellidos,
        string Correo, string Telefonos)
        CombinarValoresContacto(ActualizarContactoRequest request, Contacto contacto)
    {
        return (
            IdCatTipoContacto: !string.IsNullOrWhiteSpace(request.IdCatTipoContacto) ? request.IdCatTipoContacto! : contacto.IdCatTipoContacto,
            Identificacion: request.Identificacion ?? contacto.Identificacion,
            Nombres: request.Nombres ?? contacto.Nombres,
            Apellidos: request.Apellidos ?? contacto.Apellidos,
            Correo: request.Correo ?? contacto.Correo,
            Telefonos: request.Telefonos ?? contacto.Telefonos
        );
    }

    private static string? ValidarCamposObligatoriosContacto(ActualizarContactoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
            return "El IdCatTipoContacto es requerido para crear un nuevo contacto";

        if (string.IsNullOrWhiteSpace(request.Identificacion))
            return "La Identificacion es requerida para crear un nuevo contacto";

        if (string.IsNullOrWhiteSpace(request.Nombres))
            return "Los Nombres son requeridos para crear un nuevo contacto";

        if (string.IsNullOrWhiteSpace(request.Apellidos))
            return "Los Apellidos son requeridos para crear un nuevo contacto";

        if (string.IsNullOrWhiteSpace(request.Correo))
            return "El Correo es requerido para crear un nuevo contacto";

        if (string.IsNullOrWhiteSpace(request.Telefonos))
            return "El Telefonos es requerido para crear un nuevo contacto";

        return null;
    }

    private static Resultado<ContactoDto> MapearContactoADto(Contacto contacto)
    {
        return Resultado<ContactoDto>.Exito(new ContactoDto(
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
            UsuarioEliminacion: contacto.UsuarioEliminacion));
    }

    /// <summary>
    /// Procesa un método de pago de cliente: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<MetodoPagoClienteDto>> ProcesarMetodoPagoClienteAsync(
        ActualizarMetodoPagoClienteIntervinienteRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esActualizacion = request.IdMetodosPago.HasValue && request.IdMetodosPago.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarMetodoPagoClienteExistenteAsync(request, idClientes, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoMetodoPagoClienteAsync(request, idClientes, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<MetodoPagoClienteDto>> ActualizarMetodoPagoClienteExistenteAsync(
        ActualizarMetodoPagoClienteIntervinienteRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var metodoPago = await _context.MetodosPagoClientes
            .FirstOrDefaultAsync(mp => mp.IdMetodosPago == request.IdMetodosPago!.Value, cancellationToken);

        if (metodoPago == null)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo($"No se encontró el método de pago con ID {request.IdMetodosPago}");
        }

        if (metodoPago.IdClientes != idClientes)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo("El método de pago no pertenece a este cliente");
        }

        var valoresActualizados = CombinarValoresMetodoPago(request, metodoPago);
        var informacionJson = await ObtenerInformacionMetodoPagoJsonAsync(request, metodoPago, cancellationToken);

        metodoPago.IdCatTipoMetodoPago = valoresActualizados.IdCatTipoMetodoPago;
        metodoPago.InformacionMetodoPago = informacionJson;
        metodoPago.Observaciones = valoresActualizados.Observaciones;
        metodoPago.FechaModificacion = DateTime.UtcNow;
        metodoPago.UsuarioModificacion = usuarioAuditoria;

        return Resultado<MetodoPagoClienteDto>.Exito(MapearMetodoPagoClienteADto(metodoPago));
    }

    private async Task<Resultado<MetodoPagoClienteDto>> CrearNuevoMetodoPagoClienteAsync(
        ActualizarMetodoPagoClienteIntervinienteRequest request,
        Guid idClientes,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosMetodoPago(request);
        if (validacion != null)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo(validacion);
        }

        // Los últimos 4 dígitos ahora vienen desde el frontend en el request
        // Solo intentar desencriptar si no están presentes en el request
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (request.TarjetaCredito != null && string.IsNullOrWhiteSpace(request.TarjetaCredito.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                request.TarjetaCredito,
                null,
                _seguridadGrpcClient,
                _logger,
                cancellationToken);
            ultimos4DigitosTarjeta = ultimos4Digitos.Tarjeta;
        }
        else if (request.TarjetaCredito != null)
        {
            ultimos4DigitosTarjeta = request.TarjetaCredito.Ultimos4Digitos;
        }

        if (request.TransferenciaBancaria != null && string.IsNullOrWhiteSpace(request.TransferenciaBancaria.Ultimos4Digitos))
        {
            // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
            var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                null,
                request.TransferenciaBancaria,
                _seguridadGrpcClient,
                _logger,
                cancellationToken);
            ultimos4DigitosCuenta = ultimos4Digitos.Cuenta;
        }
        else if (request.TransferenciaBancaria != null)
        {
            ultimos4DigitosCuenta = request.TransferenciaBancaria.Ultimos4Digitos;
        }

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        var informacionJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago,
            ultimos4DigitosTarjeta,
            ultimos4DigitosCuenta);

        var metodoPago = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = idClientes,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago!,
            InformacionMetodoPago = informacionJson,
            Observaciones = request.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.MetodosPagoClientes.AddAsync(metodoPago, cancellationToken);
        return Resultado<MetodoPagoClienteDto>.Exito(MapearMetodoPagoClienteADto(metodoPago));
    }

    private static (string IdCatTipoMetodoPago, string? Observaciones) CombinarValoresMetodoPago(
        ActualizarMetodoPagoClienteIntervinienteRequest request,
        MetodoPagoCliente metodoPago)
    {
        return (
            IdCatTipoMetodoPago: !string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago) ? request.IdCatTipoMetodoPago! : metodoPago.IdCatTipoMetodoPago,
            Observaciones: request.Observaciones ?? metodoPago.Observaciones
        );
    }

    private async Task<string> ObtenerInformacionMetodoPagoJsonAsync(
        ActualizarMetodoPagoClienteIntervinienteRequest request,
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken)
    {
        if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
        {
            // Usar el IdCatTipoMetodoPago del request si viene, sino del método de pago existente
            var idCatTipoMetodoPago = request.IdCatTipoMetodoPago ?? metodoPago.IdCatTipoMetodoPago;
            
            // Los últimos 4 dígitos ahora vienen desde el frontend en el request
            // Solo intentar desencriptar si no están presentes en el request
            string? ultimos4DigitosTarjeta = null;
            string? ultimos4DigitosCuenta = null;

            if (request.TarjetaCredito != null && string.IsNullOrWhiteSpace(request.TarjetaCredito.Ultimos4Digitos))
            {
                // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
                var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                    request.TarjetaCredito,
                    null,
                    _seguridadGrpcClient,
                    _logger,
                    cancellationToken);
                ultimos4DigitosTarjeta = ultimos4Digitos.Tarjeta;
            }
            else if (request.TarjetaCredito != null)
            {
                ultimos4DigitosTarjeta = request.TarjetaCredito.Ultimos4Digitos;
            }

            if (request.TransferenciaBancaria != null && string.IsNullOrWhiteSpace(request.TransferenciaBancaria.Ultimos4Digitos))
            {
                // Solo desencriptar si no vienen los últimos 4 dígitos desde el frontend
                var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
                    null,
                    request.TransferenciaBancaria,
                    _seguridadGrpcClient,
                    _logger,
                    cancellationToken);
                ultimos4DigitosCuenta = ultimos4Digitos.Cuenta;
            }
            else if (request.TransferenciaBancaria != null)
            {
                ultimos4DigitosCuenta = request.TransferenciaBancaria.Ultimos4Digitos;
            }

            return MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                request.TarjetaCredito,
                request.TransferenciaBancaria,
                idCatTipoMetodoPago,
                ultimos4DigitosTarjeta,
                ultimos4DigitosCuenta);
        }

        return metodoPago.InformacionMetodoPago;
    }

    private static string? ValidarCamposObligatoriosMetodoPago(ActualizarMetodoPagoClienteIntervinienteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            return "El IdCatTipoMetodoPago es requerido para crear un nuevo método de pago";

        if (request.TarjetaCredito == null && request.TransferenciaBancaria == null)
            return "Debe proporcionar información de tarjeta de crédito o transferencia bancaria para crear un nuevo método de pago";

        return null;
    }

    private static MetodoPagoClienteDto MapearMetodoPagoClienteADto(MetodoPagoCliente metodoPago)
    {
        TarjetaCreditoClienteDto? tarjetaCredito = null;
        TransferenciaBancariaClienteDto? transferenciaBancaria = null;

        // Intentar deserializar la información del método de pago
        if (!string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(metodoPago.InformacionMetodoPago);
                var root = doc.RootElement;

                // Verificar si es tarjeta de crédito
                if (root.TryGetProperty("NumeroTarjeta", out _))
                {
                    // Intentar obtener Ultimos4Digitos del JSON
                    var ultimos4 = root.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop) 
                        ? ultimos4Prop.GetString() ?? string.Empty
                        : string.Empty;
                    tarjetaCredito = new TarjetaCreditoClienteDto
                    {
                        NumeroTarjeta = root.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                        TitularTarjeta = root.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                        FechaExpiracion = root.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                        TipoTarjeta = root.GetProperty("TipoTarjeta").GetString() ?? string.Empty,
                        Ultimos4Digitos = ultimos4
                    };
                }
                // Verificar si es transferencia bancaria
                else if (root.TryGetProperty("NombreBanco", out _))
                {
                    // Intentar obtener Ultimos4Digitos del JSON
                    var ultimos4Cuenta = root.TryGetProperty("Ultimos4Digitos", out var ultimos4CuentaProp)
                        ? ultimos4CuentaProp.GetString() ?? string.Empty
                        : string.Empty;
                    transferenciaBancaria = new TransferenciaBancariaClienteDto
                    {
                        NombreBanco = root.GetProperty("NombreBanco").GetString() ?? string.Empty,
                        NumeroCuenta = root.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                        TipoCuenta = root.GetProperty("TipoCuenta").GetString() ?? string.Empty,
                        Ultimos4Digitos = ultimos4Cuenta
                    };
                }
            }
            catch
            {
                // Si falla la deserialización, se dejan como null
            }
        }

        return new MetodoPagoClienteDto
        {
            IdMetodosPago = metodoPago.IdMetodosPago,
            IdClientes = metodoPago.IdClientes,
            IdCatTipoMetodoPago = metodoPago.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPago.InformacionMetodoPago,
            Observaciones = metodoPago.Observaciones,
            Activo = metodoPago.Activo,
            FechaCreacion = metodoPago.FechaCreacion,
            TarjetaCredito = tarjetaCredito,
            TransferenciaBancaria = transferenciaBancaria
        };
    }
}
