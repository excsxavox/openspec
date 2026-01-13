using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para guardar una persona completa con todas sus relaciones (crear o actualizar)
/// Maneja transacciones atómicas: si falla cualquier operación, se revierte todo
/// </summary>
public class GuardarPersonaCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILogger<GuardarPersonaCompletaCasoDeUso> _logger;

    public GuardarPersonaCompletaCasoDeUso(
        VentasDbContext context,
        ILogger<GuardarPersonaCompletaCasoDeUso> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta el guardado de una persona completa con todas sus relaciones
    /// </summary>
    public async Task<Resultado<GuardarPersonaCompletaResponse>> EjecutarAsync(
        GuardarPersonaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // Validar IdCompania
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarPersonaCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        // Usar ExecutionStrategy para manejar errores transitorios y reintentos
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // Determinar si es creación o actualización
                var esCreacion = request.IdPersonas == null || request.IdPersonas == Guid.Empty;

                // Validaciones de negocio
                var validacionPersona = ValidarPersona(request);
                if (validacionPersona != null)
                {
                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(validacionPersona);
                }

                // 1. Crear/Actualizar Persona (padre)
                Persona persona;
                if (esCreacion)
                {
                    // Validar que no exista otra persona activa con el mismo número de identificación
                    var personaExistente = await _context.Personas
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => 
                            p.NumeroIdentificacion == request.NumeroIdentificacion && 
                            p.IdCompania == idCompania && 
                            p.Activo, 
                            cancellationToken);

                    if (personaExistente != null)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                            $"Ya existe una persona activa con el número de identificación {request.NumeroIdentificacion}");
                    }

                    // Crear nueva persona usando constructor (EntidadAuditable)
                    persona = new Persona(
                        idCompania: idCompania,
                        idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                        numeroIdentificacion: request.NumeroIdentificacion,
                        nombres: request.Nombres,
                        apellidos: request.Apellidos,
                        idCatProvincia: request.IdCatProvincia,
                        idCatCiudad: request.IdCatCiudad,
                        direccion: request.Direccion,
                        telefono: request.Telefono,
                        celular: request.Celular,
                        correoElectronico: request.CorreoElectronico,
                        usuarioAuditoria: usuarioAuditoria);

                    await _context.Personas.AddAsync(persona, cancellationToken);
                }
                else
                {
                    // Actualización: obtener persona existente con tracking
                    persona = await _context.Personas
                        .FirstOrDefaultAsync(p => p.IdPersonas == request.IdPersonas.Value && p.Activo, cancellationToken);

                    if (persona == null)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                            $"No se encontró la persona con ID {request.IdPersonas}");
                    }

                    // Validar que pertenece a la compañía correcta
                    if (persona.IdCompania != idCompania)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                            "La persona no pertenece a la compañía especificada");
                    }

                    // Validar que no exista otra persona activa con el mismo número de identificación
                    if (persona.NumeroIdentificacion != request.NumeroIdentificacion)
                    {
                        var personaConMismoNumero = await _context.Personas
                            .AsNoTracking()
                            .FirstOrDefaultAsync(p => 
                                p.NumeroIdentificacion == request.NumeroIdentificacion && 
                                p.IdCompania == idCompania && 
                                p.IdPersonas != request.IdPersonas.Value &&
                                p.Activo, 
                                cancellationToken);

                        if (personaConMismoNumero != null)
                        {
                            return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                $"Ya existe otra persona activa con el número de identificación {request.NumeroIdentificacion}");
                        }
                    }

                    // Actualizar usando método de dominio (EntidadAuditable)
                    persona.Actualizar(
                        idCompania: idCompania,
                        idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                        numeroIdentificacion: request.NumeroIdentificacion,
                        nombres: request.Nombres,
                        apellidos: request.Apellidos,
                        idCatProvincia: request.IdCatProvincia,
                        idCatCiudad: request.IdCatCiudad,
                        direccion: request.Direccion,
                        telefono: request.Telefono,
                        celular: request.Celular,
                        correoElectronico: request.CorreoElectronico,
                        usuarioAuditoria: usuarioAuditoria);
                }

                // 2. Crear/Actualizar Cliente (hijo opcional)
                ClienteDto? clienteDto = null;
                if (request.Cliente != null)
                {
                    // Validar cliente
                    var validacionCliente = ValidarCliente(request.Cliente);
                    if (validacionCliente != null)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(validacionCliente);
                    }

                    Cliente cliente;
                    if (request.Cliente.IdClientes == null || request.Cliente.IdClientes == Guid.Empty)
                    {
                        // Crear nuevo cliente usando constructor (EntidadAuditable)
                        cliente = new Cliente(
                            idPersonas: persona.IdPersonas,
                            idCatGenero: request.Cliente.IdCatGenero,
                            idCatEstadoCivil: request.Cliente.IdCatEstadoCivil,
                            idCatNacionalidad: request.Cliente.IdCatNacionalidad,
                            idCatProvinciaNacimiento: request.Cliente.IdCatProvinciaNacimiento,
                            fechaNacimiento: request.Cliente.FechaNacimiento,
                            idCatProvinciaResidencia: request.Cliente.IdCatProvinciaResidencia,
                            idCatCiudadResidencia: request.Cliente.IdCatCiudadResidencia,
                            idCatOcupacion: request.Cliente.IdCatOcupacion,
                            nombreEmpresaTrabajo: request.Cliente.NombreEmpresaTrabajo,
                            idCatProvinciaTrabajo: request.Cliente.IdCatProvinciaTrabajo,
                            idCatCiudadTrabajo: request.Cliente.IdCatCiudadTrabajo,
                            telefonoTrabajo: request.Cliente.TelefonoTrabajo,
                            usuarioAuditoria: usuarioAuditoria);

                        await _context.Clientes.AddAsync(cliente, cancellationToken);
                    }
                    else
                    {
                        // Actualizar existente
                        cliente = await _context.Clientes
                            .FirstOrDefaultAsync(c => c.IdClientes == request.Cliente.IdClientes.Value, cancellationToken);

                        if (cliente == null)
                        {
                            return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                $"No se encontró el cliente con ID {request.Cliente.IdClientes}");
                        }

                        // Validar que pertenece a la persona correcta
                        if (cliente.IdPersonas != persona.IdPersonas)
                        {
                            return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                "El cliente no pertenece a esta persona");
                        }

                        // Actualizar usando método de dominio (EntidadAuditable)
                        cliente.Actualizar(
                            idCatGenero: request.Cliente.IdCatGenero,
                            idCatEstadoCivil: request.Cliente.IdCatEstadoCivil,
                            idCatNacionalidad: request.Cliente.IdCatNacionalidad,
                            idCatProvinciaNacimiento: request.Cliente.IdCatProvinciaNacimiento,
                            fechaNacimiento: request.Cliente.FechaNacimiento,
                            idCatProvinciaResidencia: request.Cliente.IdCatProvinciaResidencia,
                            idCatCiudadResidencia: request.Cliente.IdCatCiudadResidencia,
                            idCatOcupacion: request.Cliente.IdCatOcupacion,
                            nombreEmpresaTrabajo: request.Cliente.NombreEmpresaTrabajo,
                            idCatProvinciaTrabajo: request.Cliente.IdCatProvinciaTrabajo,
                            idCatCiudadTrabajo: request.Cliente.IdCatCiudadTrabajo,
                            telefonoTrabajo: request.Cliente.TelefonoTrabajo,
                            usuarioAuditoria: usuarioAuditoria);
                    }

                    // Mapear a DTO para la respuesta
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

                    // 3. Crear/Actualizar Contactos (hijos opcionales)
                    var contactosDto = new List<ContactoDto>();
                    if (request.Cliente.Contactos != null && request.Cliente.Contactos.Any())
                    {
                        foreach (var contactoRequest in request.Cliente.Contactos)
                        {
                            // Validar contacto
                            var validacionContacto = ValidarContacto(contactoRequest);
                            if (validacionContacto != null)
                            {
                                return Resultado<GuardarPersonaCompletaResponse>.Fallo(validacionContacto);
                            }

                            Contacto contacto;
                            if (contactoRequest.IdContactos == null || contactoRequest.IdContactos == Guid.Empty)
                            {
                                // Crear nuevo contacto usando constructor (EntidadAuditable)
                                contacto = new Contacto(
                                    idClientes: cliente.IdClientes,
                                    identificacion: contactoRequest.Identificacion,
                                    nombres: contactoRequest.Nombres,
                                    apellidos: contactoRequest.Apellidos,
                                    correo: contactoRequest.Correo,
                                    telefono1: contactoRequest.Telefono1,
                                    telefono2: contactoRequest.Telefono2,
                                    telefono3: contactoRequest.Telefono3,
                                    usuarioAuditoria: usuarioAuditoria);

                                await _context.Contactos.AddAsync(contacto, cancellationToken);
                            }
                            else
                            {
                                // Actualizar existente
                                contacto = await _context.Contactos
                                    .FirstOrDefaultAsync(c => c.IdContactos == contactoRequest.IdContactos.Value, cancellationToken);

                                if (contacto == null)
                                {
                                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                        $"No se encontró el contacto con ID {contactoRequest.IdContactos}");
                                }

                                // Validar que pertenece al cliente correcto
                                if (contacto.IdClientes != cliente.IdClientes)
                                {
                                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                        "El contacto no pertenece a este cliente");
                                }

                                // Actualizar usando método de dominio (EntidadAuditable)
                                contacto.Actualizar(
                                    identificacion: contactoRequest.Identificacion,
                                    nombres: contactoRequest.Nombres,
                                    apellidos: contactoRequest.Apellidos,
                                    correo: contactoRequest.Correo,
                                    telefono1: contactoRequest.Telefono1,
                                    telefono2: contactoRequest.Telefono2,
                                    telefono3: contactoRequest.Telefono3,
                                    usuarioAuditoria: usuarioAuditoria);
                            }

                            // Mapear a DTO para la respuesta
                            contactosDto.Add(new ContactoDto(
                                IdContactos: contacto.IdContactos,
                                IdClientes: contacto.IdClientes,
                                Identificacion: contacto.Identificacion,
                                Nombres: contacto.Nombres,
                                Apellidos: contacto.Apellidos,
                                Correo: contacto.Correo,
                                Telefono1: contacto.Telefono1,
                                Telefono2: contacto.Telefono2,
                                Telefono3: contacto.Telefono3,
                                Activo: contacto.Activo,
                                FechaCreacion: contacto.FechaCreacion,
                                FechaModificacion: contacto.FechaModificacion,
                                FechaEliminacion: contacto.FechaEliminacion,
                                UsuarioCreacion: contacto.UsuarioCreacion,
                                UsuarioModificacion: contacto.UsuarioModificacion,
                                UsuarioEliminacion: contacto.UsuarioEliminacion));
                        }
                    }

                    // 4. Crear/Actualizar MétodosPago (hijos opcionales)
                    var metodosPagoDto = new List<MetodoPagoClienteDto>();
                    if (request.Cliente.MetodosPago != null && request.Cliente.MetodosPago.Any())
                    {
                        _logger.LogInformation(
                            "Procesando {Cantidad} métodos de pago para cliente {IdClientes}",
                            request.Cliente.MetodosPago.Count,
                            cliente.IdClientes);

                        foreach (var metodoPagoRequest in request.Cliente.MetodosPago)
                        {
                            // Validar método de pago
                            var validacionMetodoPago = ValidarMetodoPagoCliente(metodoPagoRequest);
                            if (validacionMetodoPago != null)
                            {
                                _logger.LogWarning(
                                    "Validación fallida para método de pago: {Error}",
                                    validacionMetodoPago);
                                return Resultado<GuardarPersonaCompletaResponse>.Fallo(validacionMetodoPago);
                            }

                            // Serializar información específica a JSON usando helper compartido
                            string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                                metodoPagoRequest.TarjetaCredito,
                                metodoPagoRequest.TransferenciaBancaria);

                            _logger.LogInformation(
                                "Serializando método de pago. Tipo: {Tipo}, JSON: {Json}",
                                metodoPagoRequest.IdCatTipoMetodoPago,
                                informacionMetodoPagoJson);

                            MetodoPagoCliente metodoPago;
                            if (metodoPagoRequest.IdMetodosPago == null || metodoPagoRequest.IdMetodosPago == Guid.Empty)
                            {
                                // Crear nuevo método de pago
                                var idMetodoPago = Guid.NewGuid();
                                metodoPago = new MetodoPagoCliente
                                {
                                    IdMetodosPago = idMetodoPago,
                                    IdClientes = cliente.IdClientes,
                                    IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                                    InformacionMetodoPago = informacionMetodoPagoJson,
                                    Observaciones = metodoPagoRequest.Observaciones,
                                    Activo = true,
                                    FechaCreacion = DateTime.UtcNow,
                                    UsuarioCreacion = usuarioAuditoria
                                };

                                _logger.LogInformation(
                                    "Agregando método de pago al contexto. IdMetodosPago: {IdMetodosPago}, IdClientes: {IdClientes}",
                                    idMetodoPago,
                                    cliente.IdClientes);

                                await _context.MetodosPagoClientes.AddAsync(metodoPago, cancellationToken);
                                
                                // Verificar que la entidad fue agregada al contexto
                                var entry = _context.Entry(metodoPago);
                                _logger.LogInformation(
                                    "Método de pago agregado al contexto. IdMetodosPago: {IdMetodosPago}, Estado: {Estado}, IdClientes: {IdClientes}",
                                    idMetodoPago,
                                    entry.State,
                                    metodoPago.IdClientes);
                            }
                            else
                            {
                                // Actualizar existente
                                metodoPago = await _context.MetodosPagoClientes
                                    .FirstOrDefaultAsync(mp => mp.IdMetodosPago == metodoPagoRequest.IdMetodosPago.Value, cancellationToken);

                                if (metodoPago == null)
                                {
                                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                        $"No se encontró el método de pago con ID {metodoPagoRequest.IdMetodosPago}");
                                }

                                // Validar que pertenece al cliente correcto
                                if (metodoPago.IdClientes != cliente.IdClientes)
                                {
                                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                                        "El método de pago no pertenece a este cliente");
                                }

                                // Actualizar propiedades
                                metodoPago.IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago;
                                metodoPago.InformacionMetodoPago = informacionMetodoPagoJson;
                                metodoPago.Observaciones = metodoPagoRequest.Observaciones;
                                metodoPago.FechaModificacion = DateTime.UtcNow;
                                metodoPago.UsuarioModificacion = usuarioAuditoria;
                            }

                            // Mapear a DTO para la respuesta
                            var metodoPagoDto = MapearMetodoPagoClienteADto(metodoPago);
                            metodosPagoDto.Add(metodoPagoDto);
                        }
                    }

                    // 5. Guardar TODOS los cambios en una sola operación
                    _logger.LogInformation(
                        "Guardando cambios en la base de datos. Cliente: {IdClientes}, MétodosPago: {CantidadMetodosPago}",
                        cliente.IdClientes,
                        metodosPagoDto.Count);
                    
                    try
                    {
                        // Verificar entidades en el contexto antes de guardar
                        var entidadesMetodosPagoEnContexto = _context.ChangeTracker.Entries<MetodoPagoCliente>()
                            .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added || e.State == Microsoft.EntityFrameworkCore.EntityState.Modified)
                            .Count();
                        
                        _logger.LogInformation(
                            "Entidades MetodoPagoCliente en contexto antes de SaveChanges: {Cantidad}",
                            entidadesMetodosPagoEnContexto);
                        
                        var cambiosGuardados = await _context.SaveChangesAsync(cancellationToken);
                        
                        _logger.LogInformation(
                            "Cambios guardados exitosamente. Entidades afectadas: {CambiosGuardados}",
                            cambiosGuardados);
                        
                        // Verificar que los métodos de pago se guardaron inmediatamente después
                        if (metodosPagoDto.Count > 0)
                        {
                            // Usar una nueva consulta para verificar que se guardaron
                            var metodosPagoGuardados = await _context.MetodosPagoClientes
                                .AsNoTracking()
                                .Where(mp => mp.IdClientes == cliente.IdClientes && mp.Activo)
                                .ToListAsync(cancellationToken);
                            
                            _logger.LogInformation(
                                "Verificación POST-SaveChanges: Se encontraron {Cantidad} métodos de pago guardados para cliente {IdClientes}. IDs: {Ids}",
                                metodosPagoGuardados.Count,
                                cliente.IdClientes,
                                string.Join(", ", metodosPagoGuardados.Select(mp => mp.IdMetodosPago)));
                            
                            if (metodosPagoGuardados.Count != metodosPagoDto.Count)
                            {
                                _logger.LogWarning(
                                    "DISCREPANCIA: Se esperaban {Esperados} métodos de pago pero se encontraron {Encontrados}",
                                    metodosPagoDto.Count,
                                    metodosPagoGuardados.Count);
                            }
                        }
                    }
                    catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
                    {
                        _logger.LogError(dbEx,
                            "Error de base de datos al guardar cambios. Mensaje: {Mensaje}, InnerException: {InnerException}, StackTrace: {StackTrace}",
                            dbEx.Message,
                            dbEx.InnerException?.Message,
                            dbEx.StackTrace);
                        
                        // Log de entidades que causaron el error
                        var entidadesConError = _context.ChangeTracker.Entries()
                            .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added || e.State == Microsoft.EntityFrameworkCore.EntityState.Modified)
                            .Select(e => new { Entity = e.Entity.GetType().Name, State = e.State })
                            .ToList();
                        
                        _logger.LogError(
                            "Entidades en contexto al momento del error: {Entidades}",
                            string.Join(", ", entidadesConError.Select(e => $"{e.Entity} ({e.State})")));
                        
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Error inesperado al guardar cambios. Mensaje: {Mensaje}, StackTrace: {StackTrace}",
                            ex.Message,
                            ex.StackTrace);
                        throw;
                    }

                    // 6. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                    await transaction.CommitAsync(cancellationToken);
                    
                    _logger.LogInformation(
                        "Transacción confirmada exitosamente. Cliente: {IdClientes}",
                        cliente.IdClientes);

                    // 6. Mapear Persona a DTO para la respuesta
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

                    // 7. Retornar respuesta exitosa
                    var response = new GuardarPersonaCompletaResponse(
                        Persona: personaDto,
                        Cliente: clienteDto,
                        Contactos: contactosDto,
                        MetodosPago: metodosPagoDto);

                    _logger.LogInformation(
                        "Persona completa guardada exitosamente. IdPersonas: {IdPersonas}, EsCreacion: {EsCreacion}",
                        persona.IdPersonas,
                        esCreacion);

                    return Resultado<GuardarPersonaCompletaResponse>.Exito(response);
                }
                else
                {
                    // No hay cliente, solo guardar persona
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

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

                    var response = new GuardarPersonaCompletaResponse(
                        Persona: personaDto,
                        Cliente: null,
                        Contactos: new List<ContactoDto>(),
                        MetodosPago: new List<MetodoPagoClienteDto>());

                    _logger.LogInformation(
                        "Persona guardada exitosamente (sin cliente). IdPersonas: {IdPersonas}, EsCreacion: {EsCreacion}",
                        persona.IdPersonas,
                        esCreacion);

                    return Resultado<GuardarPersonaCompletaResponse>.Exito(response);
                }
            }
            catch (Exception ex)
            {
                // Si CUALQUIER operación falla, hacer rollback automático
                await transaction.RollbackAsync(cancellationToken);

                _logger.LogError(ex,
                    "Error en transacción de GuardarPersonaCompleta: {Mensaje}",
                    ex.Message);

                return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                    $"Error al guardar persona completa: {ex.Message}");
            }
            // El 'await using' garantiza que si no se hace commit, se hace rollback automáticamente
        });
    }

    #region Métodos Privados de Validación

    private string? ValidarPersona(GuardarPersonaCompletaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            return "El número de identificación es requerido";
        }

        if (request.NumeroIdentificacion.Length > 50)
        {
            return "El número de identificación no puede exceder 50 caracteres";
        }

        if (string.IsNullOrWhiteSpace(request.Nombres))
        {
            return "Los nombres son requeridos";
        }

        if (request.Nombres.Length > 200)
        {
            return "Los nombres no pueden exceder 200 caracteres";
        }

        if (string.IsNullOrWhiteSpace(request.Apellidos))
        {
            return "Los apellidos son requeridos";
        }

        if (request.Apellidos.Length > 200)
        {
            return "Los apellidos no pueden exceder 200 caracteres";
        }

        if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
        {
            return "El correo electrónico es requerido";
        }

        return null;
    }

    private string? ValidarCliente(ClienteCompletoRequest request)
    {
        if (request.FechaNacimiento > DateTime.UtcNow)
        {
            return "La fecha de nacimiento no puede ser mayor a la fecha actual";
        }

        return null;
    }

    private string? ValidarContacto(ContactoCompletoRequest request)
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

        if (string.IsNullOrWhiteSpace(request.Telefono1))
        {
            return "El teléfono 1 es requerido";
        }

        return null;
    }

    private string? ValidarMetodoPagoCliente(MetodoPagoClienteCompletoRequest request)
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

    private MetodoPagoClienteDto MapearMetodoPagoClienteADto(MetodoPagoCliente metodoPago)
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
                    tarjetaCredito = new TarjetaCreditoClienteDto
                    {
                        NumeroTarjeta = root.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                        TitularTarjeta = root.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                        FechaExpiracion = root.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                        TipoTarjeta = root.GetProperty("TipoTarjeta").GetString() ?? string.Empty
                    };
                }
                // Verificar si es transferencia bancaria
                else if (root.TryGetProperty("NombreBanco", out _))
                {
                    transferenciaBancaria = new TransferenciaBancariaClienteDto
                    {
                        NombreBanco = root.GetProperty("NombreBanco").GetString() ?? string.Empty,
                        NumeroCuenta = root.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                        TipoCuenta = root.GetProperty("TipoCuenta").GetString() ?? string.Empty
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
