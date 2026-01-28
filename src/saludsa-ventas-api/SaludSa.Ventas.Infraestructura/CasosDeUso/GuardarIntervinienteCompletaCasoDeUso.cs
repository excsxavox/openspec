using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para guardar un interviniente completo con todas sus relaciones (crear o actualizar)
/// Maneja transacciones atómicas: si falla cualquier operación, se revierte la transacción completa
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public class GuardarIntervinienteCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public GuardarIntervinienteCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el guardado de un interviniente completo con todas sus relaciones
    /// </summary>
    public async Task<Resultado<GuardarIntervinienteCompletaResponse>> EjecutarAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        var validacionInterviniente = ValidarInterviniente(request);
        if (validacionInterviniente != null)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(validacionInterviniente);
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var interviniente = await ProcesarIntervinienteAsync(request, idCompania, usuarioAuditoria, cancellationToken);
                if (interviniente.EsFallido)
                {
                    return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(interviniente.Errores);
                }

                var resultado = request.Cliente != null
                    ? await ProcesarIntervinienteConClienteAsync(request, interviniente.Valor!, usuarioAuditoria, transaction, cancellationToken)
                    : await ProcesarIntervinienteSinClienteAsync(interviniente.Valor!, transaction, cancellationToken);

                return resultado;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _loggerEventGrid.Error(
                    "Error en transacción de GuardarIntervinienteCompleta",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Mensaje", ex.Message },
                        { "InnerException", ex.InnerException?.Message ?? string.Empty }
                    });
                return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                    $"Error al guardar interviniente completo: {ex.Message}");
            }
        });
    }

    private async Task<Resultado<Interviniente>> ProcesarIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esCreacion = request.IdIntervinientes == null || request.IdIntervinientes == Guid.Empty;

        if (esCreacion)
        {
            return await CrearIntervinienteAsync(request, idCompania, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await ActualizarIntervinienteAsync(request, idCompania, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<Interviniente>> CrearIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Buscar interviniente existente por número de identificación
        var intervinienteExistente = await _context.Intervinientes
            .FirstOrDefaultAsync(p =>
                p.NumeroIdentificacion == request.NumeroIdentificacion &&
                p.IdCompania == idCompania &&
                p.Activo,
                cancellationToken);

        if (intervinienteExistente != null)
        {
            // Si existe, actualizar con los datos del request (solo campos que vengan con valor)
            var datosIntervinienteActualizados = CombinarDatosInterviniente(request, intervinienteExistente);
            intervinienteExistente.Actualizar(datosIntervinienteActualizados, usuarioAuditoria);
            
            _loggerEventGrid.Info(
                "Interviniente existente actualizado por número de identificación",
                new Dictionary<string, string>
                {
                    { "IdInterviniente", intervinienteExistente.IdIntervinientes.ToString() },
                    { "NumeroIdentificacion", request.NumeroIdentificacion ?? string.Empty }
                });
            
            return Resultado<Interviniente>.Exito(intervinienteExistente);
        }

        // Si no existe, crear nuevo interviniente
        var datosInterviniente = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            NumeroIdentificacion: request.NumeroIdentificacion,
            Nombres: request.Nombres,
            Apellidos: request.Apellidos,
            IdCatProvincia: request.IdCatProvincia,
            IdCatCiudad: request.IdCatCiudad,
            Direccion: request.Direccion,
            RazonSocial: request.RazonSocial,
            NombreComercial: request.NombreComercial,
            GiroNegocio: request.GiroNegocio,
            Telefono: request.Telefono,
            CorreoElectronico: request.CorreoElectronico,
            Celular: request.Celular);

        var interviniente = new Interviniente(datosInterviniente, usuarioAuditoria);

        await _context.Intervinientes.AddAsync(interviniente, cancellationToken);
        return Resultado<Interviniente>.Exito(interviniente);
    }

    /// <summary>
    /// Combina los datos del request con los datos existentes del interviniente
    /// Solo actualiza los campos que vengan con valor en el request (no null/vacío)
    /// </summary>
    private static DatosInterviniente CombinarDatosInterviniente(
        GuardarIntervinienteCompletaRequest request,
        Interviniente intervinienteExistente)
    {
        return new DatosInterviniente(
            IdCompania: intervinienteExistente.IdCompania,
            IdCatTipoIdentificacion: !string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion) 
                ? request.IdCatTipoIdentificacion 
                : intervinienteExistente.IdCatTipoIdentificacion,
            NumeroIdentificacion: !string.IsNullOrWhiteSpace(request.NumeroIdentificacion) 
                ? request.NumeroIdentificacion 
                : intervinienteExistente.NumeroIdentificacion,
            Nombres: !string.IsNullOrWhiteSpace(request.Nombres) 
                ? request.Nombres 
                : intervinienteExistente.Nombres,
            Apellidos: !string.IsNullOrWhiteSpace(request.Apellidos) 
                ? request.Apellidos 
                : intervinienteExistente.Apellidos,
            IdCatProvincia: !string.IsNullOrWhiteSpace(request.IdCatProvincia) 
                ? request.IdCatProvincia 
                : intervinienteExistente.IdCatProvincia ?? string.Empty,
            IdCatCiudad: !string.IsNullOrWhiteSpace(request.IdCatCiudad) 
                ? request.IdCatCiudad 
                : intervinienteExistente.IdCatCiudad ?? string.Empty,
            Direccion: !string.IsNullOrWhiteSpace(request.Direccion) 
                ? request.Direccion 
                : intervinienteExistente.Direccion,
            RazonSocial: request.RazonSocial ?? intervinienteExistente.RazonSocial,
            NombreComercial: request.NombreComercial ?? intervinienteExistente.NombreComercial,
            GiroNegocio: request.GiroNegocio ?? intervinienteExistente.GiroNegocio,
            Telefono: !string.IsNullOrWhiteSpace(request.Telefono) 
                ? request.Telefono 
                : intervinienteExistente.Telefono,
            CorreoElectronico: !string.IsNullOrWhiteSpace(request.CorreoElectronico) 
                ? request.CorreoElectronico 
                : intervinienteExistente.CorreoElectronico,
            Celular: !string.IsNullOrWhiteSpace(request.Celular) 
                ? request.Celular 
                : intervinienteExistente.Celular);
    }

    private async Task<Resultado<Interviniente>> ActualizarIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idInterviniente = request.IdIntervinientes!.Value;
        var interviniente = await _context.Intervinientes
            .FirstOrDefaultAsync(p => p.IdIntervinientes == idInterviniente && p.Activo, cancellationToken);

        if (interviniente == null)
        {
            return Resultado<Interviniente>.Fallo($"No se encontró el interviniente con ID {idInterviniente}");
        }

        if (interviniente.IdCompania != idCompania)
        {
            return Resultado<Interviniente>.Fallo("El interviniente no pertenece a la compañía especificada");
        }

        if (interviniente.NumeroIdentificacion != request.NumeroIdentificacion)
        {
            var intervinienteConMismoNumero = await _context.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.NumeroIdentificacion == request.NumeroIdentificacion &&
                    p.IdCompania == idCompania &&
                    p.IdIntervinientes != idInterviniente &&
                    p.Activo,
                    cancellationToken);

            if (intervinienteConMismoNumero != null)
            {
                return Resultado<Interviniente>.Fallo(
                    $"Ya existe otro interviniente activo con el número de identificación {request.NumeroIdentificacion}");
            }
        }

        var datosInterviniente = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
            NumeroIdentificacion: request.NumeroIdentificacion,
            Nombres: request.Nombres,
            Apellidos: request.Apellidos,
            IdCatProvincia: request.IdCatProvincia,
            IdCatCiudad: request.IdCatCiudad,
            Direccion: request.Direccion,
            RazonSocial: request.RazonSocial,
            NombreComercial: request.NombreComercial,
            GiroNegocio: request.GiroNegocio,
            Telefono: request.Telefono,
            CorreoElectronico: request.CorreoElectronico,
            Celular: request.Celular);

        interviniente.Actualizar(datosInterviniente, usuarioAuditoria);

        return Resultado<Interviniente>.Exito(interviniente);
    }

    private async Task<Resultado<GuardarIntervinienteCompletaResponse>> ProcesarIntervinienteConClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Interviniente interviniente,
        string usuarioAuditoria,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var validacionCliente = ValidarCliente(request.Cliente!);
        if (validacionCliente != null)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(validacionCliente);
        }

        var clienteResultado = await ProcesarClienteAsync(request.Cliente!, interviniente, usuarioAuditoria, cancellationToken);
        if (clienteResultado.EsFallido)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(clienteResultado.Errores);
        }

        var cliente = clienteResultado.Valor!;
        var clienteDto = MapearClienteADto(cliente);

        var contactosDto = await ProcesarContactosAsync(request.Cliente!.Contactos, cliente, usuarioAuditoria, cancellationToken);
        if (contactosDto.EsFallido)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(contactosDto.Errores);
        }

        var metodosPagoDto = await ProcesarMetodosPagoAsync(request.Cliente.MetodosPago, cliente, usuarioAuditoria, cancellationToken);
        if (metodosPagoDto.EsFallido)
        {
            return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(metodosPagoDto.Errores);
        }

        await GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var intervinienteDto = MapearIntervinienteADto(interviniente);
        var response = new GuardarIntervinienteCompletaResponse(
            Interviniente: intervinienteDto,
            Cliente: clienteDto,
            Contactos: contactosDto.Valor!,
            MetodosPago: metodosPagoDto.Valor!);

        return Resultado<GuardarIntervinienteCompletaResponse>.Exito(response);
    }

    private async Task<Resultado<GuardarIntervinienteCompletaResponse>> ProcesarIntervinienteSinClienteAsync(
        Interviniente interviniente,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var intervinienteDto = MapearIntervinienteADto(interviniente);
        var response = new GuardarIntervinienteCompletaResponse(
            Interviniente: intervinienteDto,
            Cliente: null,
            Contactos: new List<ContactoDto>(),
            MetodosPago: new List<MetodoPagoClienteDto>());

        return Resultado<GuardarIntervinienteCompletaResponse>.Exito(response);
    }

    private async Task<Resultado<Cliente>> ProcesarClienteAsync(
        ClienteCompletoRequest request,
        Interviniente interviniente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esCreacion = request.IdClientes == null || request.IdClientes == Guid.Empty;

        if (esCreacion)
        {
            // Buscar si ya existe un cliente para este interviniente
            var clienteExistente = await _context.Clientes
                .FirstOrDefaultAsync(c => 
                    c.IdIntervinientes == interviniente.IdIntervinientes && 
                    c.Activo, 
                    cancellationToken);

            if (clienteExistente != null)
            {
                // Si existe, actualizar con los datos del request (solo campos que vengan con valor)
                var configuracionActualizada = CombinarConfiguracionCliente(request, clienteExistente);
                clienteExistente.Actualizar(configuracionActualizada, usuarioAuditoria);
                
                _loggerEventGrid.Info(
                    "Cliente existente actualizado para interviniente",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", clienteExistente.IdClientes.ToString() },
                        { "IdInterviniente", interviniente.IdIntervinientes.ToString() }
                    });
                
                return Resultado<Cliente>.Exito(clienteExistente);
            }

            // Si no existe, crear nuevo cliente
            var configuracion = new Cliente.ClienteConfiguracion
            {
                IdCatGenero = request.IdCatGenero ?? string.Empty,
                IdCatEstadoCivil = request.IdCatEstadoCivil ?? string.Empty,
                IdCatNacionalidad = request.IdCatNacionalidad ?? string.Empty,
                IdCatProvinciaNacimiento = request.IdCatProvinciaNacimiento ?? string.Empty,
                FechaNacimiento = request.FechaNacimiento,
                IdCatProvinciaResidencia = request.IdCatProvinciaResidencia ?? string.Empty,
                IdCatCiudadResidencia = request.IdCatCiudadResidencia ?? string.Empty,
                IdCatOcupacion = request.IdCatOcupacion ?? string.Empty,
                NombreEmpresaTrabajo = request.NombreEmpresaTrabajo,
                IdCatProvinciaTrabajo = request.IdCatProvinciaTrabajo,
                IdCatCiudadTrabajo = request.IdCatCiudadTrabajo,
                TelefonoTrabajo = request.TelefonoTrabajo
            };
            
            var cliente = new Cliente(interviniente.IdIntervinientes, configuracion, usuarioAuditoria);

            await _context.Clientes.AddAsync(cliente, cancellationToken);
            return Resultado<Cliente>.Exito(cliente);
        }
        else
        {
            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.IdClientes == request.IdClientes!.Value, cancellationToken);

            if (cliente == null)
            {
                return Resultado<Cliente>.Fallo($"No se encontró el cliente con ID {request.IdClientes}");
            }

            if (cliente.IdIntervinientes != interviniente.IdIntervinientes)
            {
                return Resultado<Cliente>.Fallo("El cliente no pertenece a este interviniente");
            }

            // Actualizar con los datos del request (solo campos que vengan con valor)
            var configuracionActualizada = CombinarConfiguracionCliente(request, cliente);
            cliente.Actualizar(configuracionActualizada, usuarioAuditoria);

            return Resultado<Cliente>.Exito(cliente);
        }
    }

    /// <summary>
    /// Combina los datos del request con los datos existentes del cliente
    /// Solo actualiza los campos que vengan con valor en el request (no null/vacío)
    /// </summary>
    private static Cliente.ClienteConfiguracion CombinarConfiguracionCliente(
        ClienteCompletoRequest request,
        Cliente clienteExistente)
    {
        return new Cliente.ClienteConfiguracion
        {
            IdCatGenero = !string.IsNullOrWhiteSpace(request.IdCatGenero) 
                ? request.IdCatGenero 
                : clienteExistente.IdCatGenero,
            IdCatEstadoCivil = !string.IsNullOrWhiteSpace(request.IdCatEstadoCivil) 
                ? request.IdCatEstadoCivil 
                : clienteExistente.IdCatEstadoCivil,
            IdCatNacionalidad = !string.IsNullOrWhiteSpace(request.IdCatNacionalidad) 
                ? request.IdCatNacionalidad 
                : clienteExistente.IdCatNacionalidad,
            IdCatProvinciaNacimiento = !string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento) 
                ? request.IdCatProvinciaNacimiento 
                : clienteExistente.IdCatProvinciaNacimiento,
            FechaNacimiento = request.FechaNacimiento ?? clienteExistente.FechaNacimiento,
            IdCatProvinciaResidencia = !string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia) 
                ? request.IdCatProvinciaResidencia 
                : clienteExistente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia = !string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia) 
                ? request.IdCatCiudadResidencia 
                : clienteExistente.IdCatCiudadResidencia,
            IdCatOcupacion = !string.IsNullOrWhiteSpace(request.IdCatOcupacion) 
                ? request.IdCatOcupacion 
                : clienteExistente.IdCatOcupacion,
            NombreEmpresaTrabajo = !string.IsNullOrWhiteSpace(request.NombreEmpresaTrabajo) 
                ? request.NombreEmpresaTrabajo 
                : clienteExistente.NombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = !string.IsNullOrWhiteSpace(request.IdCatProvinciaTrabajo) 
                ? request.IdCatProvinciaTrabajo 
                : clienteExistente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = !string.IsNullOrWhiteSpace(request.IdCatCiudadTrabajo) 
                ? request.IdCatCiudadTrabajo 
                : clienteExistente.IdCatCiudadTrabajo,
            TelefonoTrabajo = !string.IsNullOrWhiteSpace(request.TelefonoTrabajo) 
                ? request.TelefonoTrabajo 
                : clienteExistente.TelefonoTrabajo
        };
    }

    private async Task<Resultado<List<ContactoDto>>> ProcesarContactosAsync(
        List<ContactoCompletoRequest>? contactosRequest,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contactosDto = new List<ContactoDto>();

        if (contactosRequest == null || contactosRequest.Count == 0)
        {
            return Resultado<List<ContactoDto>>.Exito(contactosDto);
        }

        foreach (var contactoRequest in contactosRequest)
        {
            var validacionContacto = ValidarContacto(contactoRequest);
            if (validacionContacto != null)
            {
                return Resultado<List<ContactoDto>>.Fallo(validacionContacto);
            }

            var contactoResultado = await ProcesarContactoAsync(contactoRequest, cliente, usuarioAuditoria, cancellationToken);
            if (contactoResultado.EsFallido)
            {
                return Resultado<List<ContactoDto>>.Fallo(contactoResultado.Errores);
            }

            contactosDto.Add(MapearContactoADto(contactoResultado.Valor!));
        }

        return Resultado<List<ContactoDto>>.Exito(contactosDto);
    }

    private async Task<Resultado<Contacto>> ProcesarContactoAsync(
        ContactoCompletoRequest request,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esCreacion = request.IdContactos == null || request.IdContactos == Guid.Empty;

        if (esCreacion)
        {
            var configuracion = new Contacto.ContactoConfiguracion
            {
                IdCatTipoContacto = request.IdCatTipoContacto ?? string.Empty,
                Identificacion = request.Identificacion ?? string.Empty,
                Nombres = request.Nombres ?? string.Empty,
                Apellidos = request.Apellidos ?? string.Empty,
                Correo = request.Correo ?? string.Empty,
                Telefonos = request.Telefonos ?? string.Empty
            };
            
            var contacto = new Contacto(cliente.IdClientes, configuracion, usuarioAuditoria);

            await _context.Contactos.AddAsync(contacto, cancellationToken);
            return Resultado<Contacto>.Exito(contacto);
        }
        else
        {
            var contacto = await _context.Contactos
                .FirstOrDefaultAsync(c => c.IdContactos == request.IdContactos!.Value, cancellationToken);

            if (contacto == null)
            {
                return Resultado<Contacto>.Fallo($"No se encontró el contacto con ID {request.IdContactos}");
            }

            if (contacto.IdClientes != cliente.IdClientes)
            {
                return Resultado<Contacto>.Fallo("El contacto no pertenece a este cliente");
            }

            var configuracionContacto = new Contacto.ContactoConfiguracion
            {
                IdCatTipoContacto = request.IdCatTipoContacto,
                Identificacion = request.Identificacion,
                Nombres = request.Nombres,
                Apellidos = request.Apellidos,
                Correo = request.Correo,
                Telefonos = request.Telefonos
            };

            contacto.Actualizar(configuracionContacto, usuarioAuditoria);

            return Resultado<Contacto>.Exito(contacto);
        }
    }

    private async Task<Resultado<List<MetodoPagoClienteDto>>> ProcesarMetodosPagoAsync(
        List<MetodoPagoClienteCompletoRequest>? metodosPagoRequest,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var metodosPagoDto = new List<MetodoPagoClienteDto>();

        if (metodosPagoRequest == null || metodosPagoRequest.Count == 0)
        {
            return Resultado<List<MetodoPagoClienteDto>>.Exito(metodosPagoDto);
        }

        foreach (var metodoPagoRequest in metodosPagoRequest)
        {
            var validacionMetodoPago = ValidarMetodoPagoCliente(metodoPagoRequest);
            if (validacionMetodoPago != null)
            {
                return Resultado<List<MetodoPagoClienteDto>>.Fallo(validacionMetodoPago);
            }

            var metodoPagoResultado = await ProcesarMetodoPagoClienteAsync(metodoPagoRequest, cliente, usuarioAuditoria, cancellationToken);
            if (metodoPagoResultado.EsFallido)
            {
                return Resultado<List<MetodoPagoClienteDto>>.Fallo(metodoPagoResultado.Errores);
            }

            metodosPagoDto.Add(MapearMetodoPagoClienteADto(metodoPagoResultado.Valor!));
        }

        return Resultado<List<MetodoPagoClienteDto>>.Exito(metodosPagoDto);
    }

    private async Task<Resultado<MetodoPagoCliente>> ProcesarMetodoPagoClienteAsync(
        MetodoPagoClienteCompletoRequest request,
        Cliente cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago);

        var esCreacion = request.IdMetodosPago == null || request.IdMetodosPago == Guid.Empty;

        if (esCreacion)
        {
            var metodoPago = new MetodoPagoCliente
            {
                IdMetodosPago = Guid.NewGuid(),
                IdClientes = cliente.IdClientes,
                IdCatTipoMetodoPago = request.IdCatTipoMetodoPago,
                InformacionMetodoPago = informacionMetodoPagoJson,
                Observaciones = request.Observaciones,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _context.MetodosPagoClientes.AddAsync(metodoPago, cancellationToken);
            return Resultado<MetodoPagoCliente>.Exito(metodoPago);
        }
        else
        {
            var idMetodoPago = request.IdMetodosPago!.Value;
            var metodoPago = await _context.MetodosPagoClientes
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodoPago, cancellationToken);

            if (metodoPago == null)
            {
                return Resultado<MetodoPagoCliente>.Fallo($"No se encontró el método de pago con ID {idMetodoPago}");
            }

            if (metodoPago.IdClientes != cliente.IdClientes)
            {
                return Resultado<MetodoPagoCliente>.Fallo("El método de pago no pertenece a este cliente");
            }

            metodoPago.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;
            metodoPago.InformacionMetodoPago = informacionMetodoPagoJson;
            metodoPago.Observaciones = request.Observaciones;
            metodoPago.FechaModificacion = DateTime.UtcNow;
            metodoPago.UsuarioModificacion = usuarioAuditoria;

            return Resultado<MetodoPagoCliente>.Exito(metodoPago);
        }
    }

    private async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al guardar cambios",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message },
                    { "TipoExcepcion", ex.GetType().Name },
                    { "InnerException", ex.InnerException?.Message ?? string.Empty }
                });
            throw;
        }
    }

    private static ClienteDto MapearClienteADto(Cliente cliente)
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

    private static IntervinienteDto MapearIntervinienteADto(Interviniente interviniente)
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
            Activo: interviniente.Activo,
            FechaCreacion: interviniente.FechaCreacion,
            FechaModificacion: interviniente.FechaModificacion,
            UsuarioCreacion: interviniente.UsuarioCreacion,
            UsuarioModificacion: interviniente.UsuarioModificacion);
    }

    private static ContactoDto MapearContactoADto(Contacto contacto)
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

    #region Métodos Privados de Validación

    private static string? ValidarInterviniente(GuardarIntervinienteCompletaRequest request)
    {
        var validacionIdentificacion = ValidarIdentificacionInterviniente(request);
        if (validacionIdentificacion != null)
            return validacionIdentificacion;

        var validacionNombres = ValidarNombresInterviniente(request);
        if (validacionNombres != null)
            return validacionNombres;

        if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
            return "El correo electrónico es requerido";

        return null;
    }

    private static string? ValidarIdentificacionInterviniente(GuardarIntervinienteCompletaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && string.IsNullOrWhiteSpace(request.RazonSocial))
            return "Debe proporcionar al menos el número de identificación o la razón social";

        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && request.NumeroIdentificacion.Length > 50)
            return "El número de identificación no puede exceder 50 caracteres";

        return null;
    }

    private static string? ValidarNombresInterviniente(GuardarIntervinienteCompletaRequest request)
    {
        var esPersonaNatural = string.IsNullOrWhiteSpace(request.RazonSocial);

        if (esPersonaNatural)
        {
            var validacionNombres = ValidarNombresPersonaNatural(request.Nombres);
            if (validacionNombres != null)
                return validacionNombres;

            var validacionApellidos = ValidarApellidosPersonaNatural(request.Apellidos);
            if (validacionApellidos != null)
                return validacionApellidos;
        }
        else
        {
            var validacionNombres = ValidarLongitudCampo(request.Nombres, "nombres", 200);
            if (validacionNombres != null)
                return validacionNombres;

            var validacionApellidos = ValidarLongitudCampo(request.Apellidos, "apellidos", 200);
            if (validacionApellidos != null)
                return validacionApellidos;
        }

        return null;
    }

    private static string? ValidarNombresPersonaNatural(string? nombres)
    {
        if (string.IsNullOrWhiteSpace(nombres))
            return "Los nombres son requeridos para personas naturales";

        return ValidarLongitudCampo(nombres, "nombres", 200);
    }

    private static string? ValidarApellidosPersonaNatural(string? apellidos)
    {
        if (string.IsNullOrWhiteSpace(apellidos))
            return "Los apellidos son requeridos para personas naturales";

        return ValidarLongitudCampo(apellidos, "apellidos", 200);
    }

    private static string? ValidarLongitudCampo(string? valor, string nombreCampo, int longitudMaxima)
    {
        if (!string.IsNullOrWhiteSpace(valor) && valor.Length > longitudMaxima)
            return $"Los {nombreCampo} no pueden exceder {longitudMaxima} caracteres";

        return null;
    }

    private static string? ValidarCliente(ClienteCompletoRequest request)
    {
        if (request.FechaNacimiento > DateTime.UtcNow)
        {
            return "La fecha de nacimiento no puede ser mayor a la fecha actual";
        }

        return null;
    }

    private static string? ValidarContacto(ContactoCompletoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Identificacion))
        {
            return "La identificación es requerida";
        }

        if (string.IsNullOrWhiteSpace(request.Nombres))
        {
            return "Los nombres son requeridos";
        }

        if (string.IsNullOrWhiteSpace(request.Apellidos))
        {
            return "Los apellidos son requeridos";
        }

        if (string.IsNullOrWhiteSpace(request.Correo))
        {
            return "El correo es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.Telefonos))
        {
            return "El teléfono es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
        {
            return "El IdCatTipoContacto es requerido";
        }

        return null;
    }

    private static string? ValidarMetodoPagoCliente(MetodoPagoClienteCompletoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return "El tipo de método de pago es requerido";
        }

        // Debe tener al menos uno de los dos: TarjetaCredito o TransferenciaBancaria
        if (request.TarjetaCredito == null && request.TransferenciaBancaria == null)
        {
            return "Debe proporcionar información de tarjeta de crédito o transferencia bancaria";
        }

        // No puede tener ambos a la vez
        if (request.TarjetaCredito != null && request.TransferenciaBancaria != null)
        {
            return "No se puede proporcionar información de tarjeta de crédito y transferencia bancaria al mismo tiempo";
        }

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

    #endregion
}
