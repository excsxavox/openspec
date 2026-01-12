using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using ActualizarClienteRequest = SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.ActualizarClienteRequest;
using ActualizarContactoRequest = SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.ActualizarContactoRequest;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para actualización parcial de una persona completa
/// Solo actualiza los campos que vengan en el request (no null)
/// Los campos que no vengan se mantienen como están en la base de datos
/// </summary>
public class ActualizarPersonaCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILogger<ActualizarPersonaCompletaCasoDeUso> _logger;

    public ActualizarPersonaCompletaCasoDeUso(
        VentasDbContext context,
        ILogger<ActualizarPersonaCompletaCasoDeUso> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización parcial de una persona completa
    /// </summary>
    public async Task<Resultado<GuardarPersonaCompletaResponse>> EjecutarAsync(
        ActualizarPersonaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // Validar IdCompania
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarPersonaCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        // TEMPORALMENTE DESACTIVADO: Validar que IdCompania del request coincida con el del parámetro
        // TODO: Reactivar esta validación en producción
        // if (request.IdCompania != idCompania)
        // {
        //     return Resultado<GuardarPersonaCompletaResponse>.Fallo(
        //         "El IdCompania del request no coincide con el del token");
        // }
        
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
                // 1. Obtener persona existente con tracking
                var persona = await _context.Personas
                    .FirstOrDefaultAsync(p => p.IdPersonas == request.IdPersonas && p.Activo, cancellationToken);

                if (persona == null)
                {
                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                        $"No se encontró la persona con ID {request.IdPersonas}");
                }

                // Validar que pertenece a la compañía correcta
                if (persona.IdCompania != request.IdCompania)
                {
                    return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                        "La persona no pertenece a la compañía especificada");
                }

                // 2. Actualizar campos de Persona (solo los que vengan en el request)
                // Como Persona tiene setters privados, necesitamos combinar valores actuales con los del request
                var idCatTipoIdentificacion = request.IdCatTipoIdentificacion ?? persona.IdCatTipoIdentificacion;
                var numeroIdentificacion = request.NumeroIdentificacion ?? persona.NumeroIdentificacion;
                var nombres = request.Nombres ?? persona.Nombres;
                var apellidos = request.Apellidos ?? persona.Apellidos;
                var idCatProvincia = request.IdCatProvincia ?? persona.IdCatProvincia;
                var idCatCiudad = request.IdCatCiudad ?? persona.IdCatCiudad;
                var direccion = request.Direccion ?? persona.Direccion;
                var telefono = request.Telefono ?? persona.Telefono;
                var celular = request.Celular ?? persona.Celular;
                var correoElectronico = request.CorreoElectronico ?? persona.CorreoElectronico;

                // Validar que no exista otra persona activa con el mismo número de identificación (si cambió)
                if (numeroIdentificacion != persona.NumeroIdentificacion)
                {
                    var personaConMismoNumero = await _context.Personas
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => 
                            p.NumeroIdentificacion == numeroIdentificacion && 
                            p.IdCompania == idCompania && 
                            p.IdPersonas != request.IdPersonas &&
                            p.Activo, 
                            cancellationToken);

                    if (personaConMismoNumero != null)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                            $"Ya existe otra persona activa con el número de identificación {numeroIdentificacion}");
                    }
                }

                // Actualizar usando método de dominio (requiere todos los campos, pero usamos valores combinados)
                persona.Actualizar(
                    idCompania: idCompania,
                    idCatTipoIdentificacion: idCatTipoIdentificacion,
                    numeroIdentificacion: numeroIdentificacion,
                    nombres: nombres,
                    apellidos: apellidos,
                    idCatProvincia: idCatProvincia,
                    idCatCiudad: idCatCiudad,
                    direccion: direccion,
                    telefono: telefono,
                    celular: celular,
                    correoElectronico: correoElectronico,
                    usuarioAuditoria: usuarioAuditoria);

                // 3. Actualizar/Crear Cliente (solo si viene)
                ClienteDto? clienteDto = null;
                List<ContactoDto> contactosDto = new List<ContactoDto>();

                if (request.Cliente != null)
                {
                    var resultadoCliente = await ProcesarClienteAsync(
                        request.Cliente,
                        persona.IdPersonas,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoCliente.EsFallido)
                    {
                        return Resultado<GuardarPersonaCompletaResponse>.Fallo(resultadoCliente.Errores);
                    }

                    clienteDto = resultadoCliente.Valor;

                    // Cargar contactos del cliente procesado
                    if (clienteDto != null)
                    {
                        var contactos = await _context.Contactos
                            .AsNoTracking()
                            .Where(c => c.IdClientes == clienteDto.IdClientes && c.Activo)
                            .ToListAsync(cancellationToken);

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
                }
                else
                {
                    // Si no viene Cliente, cargar el existente para la respuesta
                    var clienteExistente = await _context.Clientes
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c => c.IdPersonas == persona.IdPersonas && c.Activo, cancellationToken);

                    if (clienteExistente != null)
                    {
                        clienteDto = new ClienteDto(
                            IdClientes: clienteExistente.IdClientes,
                            IdPersonas: clienteExistente.IdPersonas,
                            IdCatGenero: clienteExistente.IdCatGenero,
                            IdCatEstadoCivil: clienteExistente.IdCatEstadoCivil,
                            IdCatNacionalidad: clienteExistente.IdCatNacionalidad,
                            IdCatProvinciaNacimiento: clienteExistente.IdCatProvinciaNacimiento,
                            FechaNacimiento: clienteExistente.FechaNacimiento,
                            IdCatProvinciaResidencia: clienteExistente.IdCatProvinciaResidencia,
                            IdCatCiudadResidencia: clienteExistente.IdCatCiudadResidencia,
                            IdCatOcupacion: clienteExistente.IdCatOcupacion,
                            NombreEmpresaTrabajo: clienteExistente.NombreEmpresaTrabajo,
                            IdCatProvinciaTrabajo: clienteExistente.IdCatProvinciaTrabajo,
                            IdCatCiudadTrabajo: clienteExistente.IdCatCiudadTrabajo,
                            TelefonoTrabajo: clienteExistente.TelefonoTrabajo,
                            Activo: clienteExistente.Activo,
                            FechaCreacion: clienteExistente.FechaCreacion,
                            FechaModificacion: clienteExistente.FechaModificacion,
                            FechaEliminacion: clienteExistente.FechaEliminacion,
                            UsuarioCreacion: clienteExistente.UsuarioCreacion,
                            UsuarioModificacion: clienteExistente.UsuarioModificacion,
                            UsuarioEliminacion: clienteExistente.UsuarioEliminacion);

                        // Cargar contactos del cliente existente
                        var contactos = await _context.Contactos
                            .AsNoTracking()
                            .Where(c => c.IdClientes == clienteDto.IdClientes && c.Activo)
                            .ToListAsync(cancellationToken);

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
                }

                // 5. Guardar TODOS los cambios en una sola operación
                await _context.SaveChangesAsync(cancellationToken);

                // 6. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                await transaction.CommitAsync(cancellationToken);

                // 7. Mapear Persona a DTO para la respuesta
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

                // 8. Retornar respuesta exitosa
                var response = new GuardarPersonaCompletaResponse(
                    Persona: personaDto,
                    Cliente: clienteDto,
                    Contactos: contactosDto);

                _logger.LogInformation(
                    "Persona actualizada parcialmente. IdPersonas: {IdPersonas}",
                    persona.IdPersonas);

                return Resultado<GuardarPersonaCompletaResponse>.Exito(response);
            }
            catch (Exception ex)
            {
                // Si CUALQUIER operación falla, hacer rollback automático
                await transaction.RollbackAsync(cancellationToken);

                var mensajeError = ex.Message;
                if (ex.InnerException != null)
                {
                    mensajeError += $" | Inner: {ex.InnerException.Message}";
                }

                _logger.LogError(ex,
                    "Error en transacción de ActualizarPersonaCompleta: {Mensaje} | StackTrace: {StackTrace}",
                    mensajeError,
                    ex.StackTrace);

                return Resultado<GuardarPersonaCompletaResponse>.Fallo(
                    $"Error al actualizar persona: {mensajeError}");
            }
        });
    }

    /// <summary>
    /// Procesa un cliente: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<ClienteDto>> ProcesarClienteAsync(
        ActualizarClienteRequest request,
        Guid idPersonas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        Cliente cliente;

        if (request.IdClientes.HasValue && request.IdClientes.Value != Guid.Empty)
        {
            // Actualizar existente
            cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.IdClientes == request.IdClientes.Value, cancellationToken);

            if (cliente == null)
            {
                return Resultado<ClienteDto>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            // Validar que pertenece a la persona correcta
            if (cliente.IdPersonas != idPersonas)
            {
                return Resultado<ClienteDto>.Fallo(
                    "El cliente no pertenece a esta persona");
            }

            // Obtener valores actuales y combinar con los del request
            string idCatGenero = !string.IsNullOrWhiteSpace(request.IdCatGenero) ? request.IdCatGenero! : cliente.IdCatGenero;
            string idCatEstadoCivil = !string.IsNullOrWhiteSpace(request.IdCatEstadoCivil) ? request.IdCatEstadoCivil! : cliente.IdCatEstadoCivil;
            string idCatNacionalidad = !string.IsNullOrWhiteSpace(request.IdCatNacionalidad) ? request.IdCatNacionalidad! : cliente.IdCatNacionalidad;
            string idCatProvinciaNacimiento = !string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento) ? request.IdCatProvinciaNacimiento! : cliente.IdCatProvinciaNacimiento;
            DateTime fechaNacimiento = request.FechaNacimiento ?? cliente.FechaNacimiento;
            string idCatProvinciaResidencia = !string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia) ? request.IdCatProvinciaResidencia! : cliente.IdCatProvinciaResidencia;
            string idCatCiudadResidencia = !string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia) ? request.IdCatCiudadResidencia! : cliente.IdCatCiudadResidencia;
            string idCatOcupacion = !string.IsNullOrWhiteSpace(request.IdCatOcupacion) ? request.IdCatOcupacion! : cliente.IdCatOcupacion;
            string? nombreEmpresaTrabajo = request.NombreEmpresaTrabajo ?? cliente.NombreEmpresaTrabajo;
            string? idCatProvinciaTrabajo = !string.IsNullOrWhiteSpace(request.IdCatProvinciaTrabajo) ? request.IdCatProvinciaTrabajo : cliente.IdCatProvinciaTrabajo;
            string? idCatCiudadTrabajo = !string.IsNullOrWhiteSpace(request.IdCatCiudadTrabajo) ? request.IdCatCiudadTrabajo : cliente.IdCatCiudadTrabajo;
            string? telefonoTrabajo = request.TelefonoTrabajo ?? cliente.TelefonoTrabajo;

            // Actualizar usando método de dominio
            cliente.Actualizar(
                idCatGenero: idCatGenero,
                idCatEstadoCivil: idCatEstadoCivil,
                idCatNacionalidad: idCatNacionalidad,
                idCatProvinciaNacimiento: idCatProvinciaNacimiento,
                fechaNacimiento: fechaNacimiento,
                idCatProvinciaResidencia: idCatProvinciaResidencia,
                idCatCiudadResidencia: idCatCiudadResidencia,
                idCatOcupacion: idCatOcupacion,
                nombreEmpresaTrabajo: nombreEmpresaTrabajo,
                idCatProvinciaTrabajo: idCatProvinciaTrabajo,
                idCatCiudadTrabajo: idCatCiudadTrabajo,
                telefonoTrabajo: telefonoTrabajo,
                usuarioAuditoria: usuarioAuditoria);

            // Procesar contactos si vienen
            if (request.Contactos != null && request.Contactos.Any())
            {
                foreach (var contactoRequest in request.Contactos)
                {
                    var resultadoContacto = await ProcesarContactoAsync(
                        contactoRequest,
                        cliente.IdClientes,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoContacto.EsFallido)
                    {
                        return Resultado<ClienteDto>.Fallo(resultadoContacto.Errores);
                    }
                }
            }
        }
        else
        {
            // Crear nuevo - requiere campos obligatorios
            if (string.IsNullOrWhiteSpace(request.IdCatGenero))
                return Resultado<ClienteDto>.Fallo("El IdCatGenero es requerido para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatEstadoCivil))
                return Resultado<ClienteDto>.Fallo("El IdCatEstadoCivil es requerido para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatNacionalidad))
                return Resultado<ClienteDto>.Fallo("El IdCatNacionalidad es requerido para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatProvinciaNacimiento))
                return Resultado<ClienteDto>.Fallo("El IdCatProvinciaNacimiento es requerido para crear un nuevo cliente");

            if (!request.FechaNacimiento.HasValue)
                return Resultado<ClienteDto>.Fallo("La FechaNacimiento es requerida para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatProvinciaResidencia))
                return Resultado<ClienteDto>.Fallo("El IdCatProvinciaResidencia es requerido para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatCiudadResidencia))
                return Resultado<ClienteDto>.Fallo("El IdCatCiudadResidencia es requerido para crear un nuevo cliente");

            if (string.IsNullOrWhiteSpace(request.IdCatOcupacion))
                return Resultado<ClienteDto>.Fallo("El IdCatOcupacion es requerido para crear un nuevo cliente");

            cliente = new Cliente(
                idPersonas: idPersonas,
                idCatGenero: request.IdCatGenero!,
                idCatEstadoCivil: request.IdCatEstadoCivil!,
                idCatNacionalidad: request.IdCatNacionalidad!,
                idCatProvinciaNacimiento: request.IdCatProvinciaNacimiento!,
                fechaNacimiento: request.FechaNacimiento.Value,
                idCatProvinciaResidencia: request.IdCatProvinciaResidencia!,
                idCatCiudadResidencia: request.IdCatCiudadResidencia!,
                idCatOcupacion: request.IdCatOcupacion!,
                nombreEmpresaTrabajo: request.NombreEmpresaTrabajo,
                idCatProvinciaTrabajo: request.IdCatProvinciaTrabajo,
                idCatCiudadTrabajo: request.IdCatCiudadTrabajo,
                telefonoTrabajo: request.TelefonoTrabajo,
                usuarioAuditoria: usuarioAuditoria);

            await _context.Clientes.AddAsync(cliente, cancellationToken);

            // Procesar contactos si vienen
            if (request.Contactos != null && request.Contactos.Any())
            {
                foreach (var contactoRequest in request.Contactos)
                {
                    var resultadoContacto = await ProcesarContactoAsync(
                        contactoRequest,
                        cliente.IdClientes,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoContacto.EsFallido)
                    {
                        return Resultado<ClienteDto>.Fallo(resultadoContacto.Errores);
                    }
                }
            }
        }

        // Cargar contactos para la respuesta (después de procesar)
        var contactos = await _context.Contactos
            .AsNoTracking()
            .Where(c => c.IdClientes == cliente.IdClientes && c.Activo)
            .ToListAsync(cancellationToken);

        // Mapear a DTO
        return Resultado<ClienteDto>.Exito(new ClienteDto(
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
        Contacto contacto;

        if (request.IdContactos.HasValue && request.IdContactos.Value != Guid.Empty)
        {
            // Actualizar existente
            contacto = await _context.Contactos
                .FirstOrDefaultAsync(c => c.IdContactos == request.IdContactos.Value, cancellationToken);

            if (contacto == null)
            {
                return Resultado<ContactoDto>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            // Validar que pertenece al cliente correcto
            if (contacto.IdClientes != idClientes)
            {
                return Resultado<ContactoDto>.Fallo(
                    "El contacto no pertenece a este cliente");
            }

            // Obtener valores actuales y combinar con los del request
            var identificacion = request.Identificacion ?? contacto.Identificacion;
            var nombres = request.Nombres ?? contacto.Nombres;
            var apellidos = request.Apellidos ?? contacto.Apellidos;
            var correo = request.Correo ?? contacto.Correo;
            var telefono1 = request.Telefono1 ?? contacto.Telefono1;
            var telefono2 = request.Telefono2 ?? contacto.Telefono2;
            var telefono3 = request.Telefono3 ?? contacto.Telefono3;

            // Actualizar usando método de dominio
            contacto.Actualizar(
                identificacion: identificacion,
                nombres: nombres,
                apellidos: apellidos,
                correo: correo,
                telefono1: telefono1,
                telefono2: telefono2,
                telefono3: telefono3,
                usuarioAuditoria: usuarioAuditoria);
        }
        else
        {
            // Crear nuevo - requiere campos obligatorios
            if (string.IsNullOrWhiteSpace(request.Identificacion))
                return Resultado<ContactoDto>.Fallo("La Identificacion es requerida para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Nombres))
                return Resultado<ContactoDto>.Fallo("Los Nombres son requeridos para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Apellidos))
                return Resultado<ContactoDto>.Fallo("Los Apellidos son requeridos para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Correo))
                return Resultado<ContactoDto>.Fallo("El Correo es requerido para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Telefono1))
                return Resultado<ContactoDto>.Fallo("El Telefono1 es requerido para crear un nuevo contacto");

            contacto = new Contacto(
                idClientes: idClientes,
                identificacion: request.Identificacion,
                nombres: request.Nombres,
                apellidos: request.Apellidos,
                correo: request.Correo,
                telefono1: request.Telefono1,
                telefono2: request.Telefono2,
                telefono3: request.Telefono3,
                usuarioAuditoria: usuarioAuditoria);

            await _context.Contactos.AddAsync(contacto, cancellationToken);
        }

        // Mapear a DTO
        return Resultado<ContactoDto>.Exito(new ContactoDto(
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
