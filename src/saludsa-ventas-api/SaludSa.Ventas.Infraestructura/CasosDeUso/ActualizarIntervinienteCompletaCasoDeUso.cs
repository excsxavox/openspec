using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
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

    public ActualizarIntervinienteCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
                // 1. Obtener interviniente existente con tracking
                var interviniente = await _context.Intervinientes
                    .FirstOrDefaultAsync(p => p.IdIntervinientes == request.IdIntervinientes && p.Activo, cancellationToken);

                if (interviniente == null)
                {
                    return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                        $"No se encontró el interviniente con ID {request.IdIntervinientes}");
                }

                // Validar que pertenece a la compañía correcta
                if (interviniente.IdCompania != request.IdCompania)
                {
                    return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                        "El interviniente no pertenece a la compañía especificada");
                }

                // 2. Actualizar campos de Interviniente (solo los que vengan en el request)
                var idCatTipoIdentificacion = request.IdCatTipoIdentificacion ?? interviniente.IdCatTipoIdentificacion;
                var numeroIdentificacion = request.NumeroIdentificacion ?? interviniente.NumeroIdentificacion;
                var nombres = request.Nombres ?? interviniente.Nombres;
                var apellidos = request.Apellidos ?? interviniente.Apellidos;
                var razonSocial = request.RazonSocial ?? interviniente.RazonSocial;
                var nombreComercial = request.NombreComercial ?? interviniente.NombreComercial;
                var giroNegocio = request.GiroNegocio ?? interviniente.GiroNegocio;
                var idCatProvincia = request.IdCatProvincia ?? interviniente.IdCatProvincia;
                var idCatCiudad = request.IdCatCiudad ?? interviniente.IdCatCiudad;
                var direccion = request.Direccion ?? interviniente.Direccion;
                var telefono = request.Telefono ?? interviniente.Telefono;
                var celular = request.Celular ?? interviniente.Celular;
                var correoElectronico = request.CorreoElectronico ?? interviniente.CorreoElectronico;

                // Validar que no exista otro interviniente activo con el mismo número de identificación (si cambió)
                if (numeroIdentificacion != interviniente.NumeroIdentificacion)
                {
                    var intervinienteConMismoNumero = await _context.Intervinientes
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => 
                            p.NumeroIdentificacion == numeroIdentificacion && 
                            p.IdCompania == idCompania && 
                            p.IdIntervinientes != request.IdIntervinientes &&
                            p.Activo, 
                            cancellationToken);

                    if (intervinienteConMismoNumero != null)
                    {
                        return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                            $"Ya existe otro interviniente activo con el número de identificación {numeroIdentificacion}");
                    }
                }

                // Actualizar usando método de dominio
                interviniente.Actualizar(
                    idCompania: idCompania,
                    idCatTipoIdentificacion: idCatTipoIdentificacion,
                    numeroIdentificacion: numeroIdentificacion,
                    nombres: nombres,
                    apellidos: apellidos,
                    idCatProvincia: idCatProvincia,
                    idCatCiudad: idCatCiudad,
                    direccion: direccion,
                    usuarioAuditoria: usuarioAuditoria,
                    razonSocial: razonSocial,
                    nombreComercial: nombreComercial,
                    giroNegocio: giroNegocio,
                    telefono: telefono,
                    correoElectronico: correoElectronico,
                    celular: celular);

                // 3. Actualizar/Crear Cliente (solo si viene)
                ClienteDto? clienteDto = null;
                List<ContactoDto> contactosDto = new List<ContactoDto>();
                List<MetodoPagoClienteDto> metodosPagoDto = new List<MetodoPagoClienteDto>();

                if (request.Cliente != null)
                {
                    var resultadoCliente = await ProcesarClienteAsync(
                        request.Cliente,
                        interviniente.IdIntervinientes,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoCliente.EsFallido)
                    {
                        return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(resultadoCliente.Errores);
                    }

                    clienteDto = resultadoCliente.Valor;

                    // Cargar contactos y métodos de pago del cliente procesado
                    if (clienteDto != null)
                    {
                        var contactos = await _context.Contactos
                            .AsNoTracking()
                            .Where(c => c.IdClientes == clienteDto.IdClientes && c.Activo)
                            .ToListAsync(cancellationToken);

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

                        var metodosPago = await _context.MetodosPagoClientes
                            .AsNoTracking()
                            .Where(mp => mp.IdClientes == clienteDto.IdClientes && mp.Activo)
                            .ToListAsync(cancellationToken);

                        metodosPagoDto = metodosPago.Select(mp => MapearMetodoPagoClienteADto(mp)).ToList();
                    }
                }
                else
                {
                    // Si no viene Cliente, cargar el existente para la respuesta
                    var clienteExistente = await _context.Clientes
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c => c.IdIntervinientes == interviniente.IdIntervinientes && c.Activo, cancellationToken);

                    if (clienteExistente != null)
                    {
                        clienteDto = new ClienteDto(
                            IdClientes: clienteExistente.IdClientes,
                            IdIntervinientes: clienteExistente.IdIntervinientes,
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

                        // Cargar contactos y métodos de pago del cliente existente
                        var contactos = await _context.Contactos
                            .AsNoTracking()
                            .Where(c => c.IdClientes == clienteDto.IdClientes && c.Activo)
                            .ToListAsync(cancellationToken);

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

                        var metodosPago = await _context.MetodosPagoClientes
                            .AsNoTracking()
                            .Where(mp => mp.IdClientes == clienteDto.IdClientes && mp.Activo)
                            .ToListAsync(cancellationToken);

                        metodosPagoDto = metodosPago.Select(mp => MapearMetodoPagoClienteADto(mp)).ToList();
                    }
                }

                // 5. Guardar TODOS los cambios en una sola operación
                await _context.SaveChangesAsync(cancellationToken);

                // 6. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                await transaction.CommitAsync(cancellationToken);

                // 7. Mapear Interviniente a DTO para la respuesta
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

                // 8. Retornar respuesta exitosa
                var response = new GuardarIntervinienteCompletaResponse(
                    Interviniente: intervinienteDto,
                    Cliente: clienteDto,
                    Contactos: contactosDto,
                    MetodosPago: metodosPagoDto);

                return Resultado<GuardarIntervinienteCompletaResponse>.Exito(response);
            }
            catch (Exception ex)
            {
                // Si CUALQUIER operación falla, hacer rollback automático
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

                var mensajeError = ex.Message;
                if (ex.InnerException != null)
                {
                    mensajeError += $" | Inner: {ex.InnerException.Message}";
                }

                return Resultado<GuardarIntervinienteCompletaResponse>.Fallo(
                    $"Error al actualizar interviniente: {mensajeError}");
            }
        });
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
        Cliente cliente;

        if (request.IdClientes.HasValue && request.IdClientes.Value != Guid.Empty)
        {
            // Actualizar existente
            var idCliente = request.IdClientes!.Value;
            cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.IdClientes == idCliente, cancellationToken);

            if (cliente == null)
            {
                return Resultado<ClienteDto>.Fallo(
                    $"No se encontró el cliente con ID {request.IdClientes}");
            }

            // Validar que pertenece al interviniente correcto
            if (cliente.IdIntervinientes != idIntervinientes)
            {
                return Resultado<ClienteDto>.Fallo(
                    "El cliente no pertenece a este interviniente");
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
            if (request.Contactos != null && request.Contactos.Count > 0)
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

            // Procesar métodos de pago si vienen
            if (request.MetodosPago != null && request.MetodosPago.Count > 0)
            {
                foreach (var metodoPagoRequest in request.MetodosPago)
                {
                    var resultadoMetodoPago = await ProcesarMetodoPagoClienteAsync(
                        metodoPagoRequest,
                        cliente.IdClientes,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoMetodoPago.EsFallido)
                    {
                        return Resultado<ClienteDto>.Fallo(resultadoMetodoPago.Errores);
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
                idIntervinientes: idIntervinientes,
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
            if (request.Contactos != null && request.Contactos.Count > 0)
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

            // Procesar métodos de pago si vienen
            if (request.MetodosPago != null && request.MetodosPago.Count > 0)
            {
                foreach (var metodoPagoRequest in request.MetodosPago)
                {
                    var resultadoMetodoPago = await ProcesarMetodoPagoClienteAsync(
                        metodoPagoRequest,
                        cliente.IdClientes,
                        usuarioAuditoria,
                        cancellationToken);

                    if (resultadoMetodoPago.EsFallido)
                    {
                        return Resultado<ClienteDto>.Fallo(resultadoMetodoPago.Errores);
                    }
                }
            }
        }

        // Mapear a DTO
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
            var idCatTipoContacto = !string.IsNullOrWhiteSpace(request.IdCatTipoContacto) ? request.IdCatTipoContacto! : contacto.IdCatTipoContacto;
            var identificacion = request.Identificacion ?? contacto.Identificacion;
            var nombres = request.Nombres ?? contacto.Nombres;
            var apellidos = request.Apellidos ?? contacto.Apellidos;
            var correo = request.Correo ?? contacto.Correo;
            var telefonos = request.Telefonos ?? contacto.Telefonos;
            var telefono2 = request.Telefono2 ?? contacto.Telefono2;
            var telefono3 = request.Telefono3 ?? contacto.Telefono3;

            // Actualizar usando método de dominio
            contacto.Actualizar(
                idCatTipoContacto: idCatTipoContacto,
                identificacion: identificacion,
                nombres: nombres,
                apellidos: apellidos,
                correo: correo,
                telefonos: telefonos,
                usuarioAuditoria: usuarioAuditoria,
                telefono2: telefono2,
                telefono3: telefono3);
        }
        else
        {
            // Crear nuevo - requiere campos obligatorios
            if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
                return Resultado<ContactoDto>.Fallo("El IdCatTipoContacto es requerido para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Identificacion))
                return Resultado<ContactoDto>.Fallo("La Identificacion es requerida para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Nombres))
                return Resultado<ContactoDto>.Fallo("Los Nombres son requeridos para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Apellidos))
                return Resultado<ContactoDto>.Fallo("Los Apellidos son requeridos para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Correo))
                return Resultado<ContactoDto>.Fallo("El Correo es requerido para crear un nuevo contacto");

            if (string.IsNullOrWhiteSpace(request.Telefonos))
                return Resultado<ContactoDto>.Fallo("El Telefonos es requerido para crear un nuevo contacto");

            contacto = new Contacto(
                idClientes: idClientes,
                idCatTipoContacto: request.IdCatTipoContacto!,
                identificacion: request.Identificacion,
                nombres: request.Nombres,
                apellidos: request.Apellidos,
                correo: request.Correo,
                telefonos: request.Telefonos,
                usuarioAuditoria: usuarioAuditoria,
                telefono2: request.Telefono2,
                telefono3: request.Telefono3);

            await _context.Contactos.AddAsync(contacto, cancellationToken);
        }

        // Mapear a DTO
        return Resultado<ContactoDto>.Exito(new ContactoDto(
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
        MetodoPagoCliente metodoPago;

        if (request.IdMetodosPago.HasValue && request.IdMetodosPago.Value != Guid.Empty)
        {
            // Actualizar existente
            var idMetodoPago = request.IdMetodosPago!.Value;
            metodoPago = await _context.MetodosPagoClientes
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodoPago, cancellationToken);

            if (metodoPago == null)
            {
                return Resultado<MetodoPagoClienteDto>.Fallo(
                    $"No se encontró el método de pago con ID {request.IdMetodosPago}");
            }

            // Validar que pertenece al cliente correcto
            if (metodoPago.IdClientes != idClientes)
            {
                return Resultado<MetodoPagoClienteDto>.Fallo(
                    "El método de pago no pertenece a este cliente");
            }

            // Obtener valores actuales y combinar con los del request
            string idCatTipoMetodoPago = !string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago) 
                ? request.IdCatTipoMetodoPago! 
                : metodoPago.IdCatTipoMetodoPago;
            string? observaciones = request.Observaciones ?? metodoPago.Observaciones;

            // Serializar información del método de pago
            string informacionMetodoPagoJson;
            if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
            {
                // Si viene nueva información, serializarla
                informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                    request.TarjetaCredito,
                    request.TransferenciaBancaria);
            }
            else
            {
                // Si no viene, mantener la actual
                informacionMetodoPagoJson = metodoPago.InformacionMetodoPago;
            }

            // Actualizar propiedades
            metodoPago.IdCatTipoMetodoPago = idCatTipoMetodoPago;
            metodoPago.InformacionMetodoPago = informacionMetodoPagoJson;
            metodoPago.Observaciones = observaciones;
            metodoPago.FechaModificacion = DateTime.UtcNow;
            metodoPago.UsuarioModificacion = usuarioAuditoria;
        }
        else
        {
            // Crear nuevo - requiere campos obligatorios
            if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
                return Resultado<MetodoPagoClienteDto>.Fallo("El IdCatTipoMetodoPago es requerido para crear un nuevo método de pago");

            // Validar que tenga información de método de pago
            if (request.TarjetaCredito == null && request.TransferenciaBancaria == null)
                return Resultado<MetodoPagoClienteDto>.Fallo("Debe proporcionar información de tarjeta de crédito o transferencia bancaria para crear un nuevo método de pago");

            // Serializar información del método de pago
            string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
                request.TarjetaCredito,
                request.TransferenciaBancaria);

            metodoPago = new MetodoPagoCliente
            {
                IdMetodosPago = Guid.NewGuid(),
                IdClientes = idClientes,
                IdCatTipoMetodoPago = request.IdCatTipoMetodoPago!,
                InformacionMetodoPago = informacionMetodoPagoJson,
                Observaciones = request.Observaciones,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _context.MetodosPagoClientes.AddAsync(metodoPago, cancellationToken);
        }

        // Mapear a DTO
        return Resultado<MetodoPagoClienteDto>.Exito(MapearMetodoPagoClienteADto(metodoPago));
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
}
