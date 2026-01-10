using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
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

        // Validar que IdCompania del request coincida con el parámetro
        if (request.IdCompania != idCompania)
        {
            return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                "El IdCompania del request no coincide con el del token");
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

                    // 4. Guardar TODOS los cambios en una sola operación
                    await _context.SaveChangesAsync(cancellationToken);

                    // 5. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                    await transaction.CommitAsync(cancellationToken);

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
                        Contactos: contactosDto);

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
                        Contactos: new List<ContactoDto>());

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

    #endregion
}
