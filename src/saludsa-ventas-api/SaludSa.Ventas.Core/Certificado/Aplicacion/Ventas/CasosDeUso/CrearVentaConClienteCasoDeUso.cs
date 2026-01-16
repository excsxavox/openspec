using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para crear venta con contratante, titular y facturación
/// Si ya existe una persona con el mismo número de identificación, usa la existente
/// </summary>
public class CrearVentaConClienteCasoDeUso
{
    private readonly ILogger<CrearVentaConClienteCasoDeUso> _logger;
    private readonly ProcesadorClienteHelper _procesadorCliente;
    private readonly CreadorVentaCompletaHelper _creadorVentaCompleta;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;

    public CrearVentaConClienteCasoDeUso(
        ILogger<CrearVentaConClienteCasoDeUso> logger,
        ProcesadorClienteHelper procesadorCliente,
        CreadorVentaCompletaHelper creadorVentaCompleta,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _procesadorCliente = procesadorCliente ?? throw new ArgumentNullException(nameof(procesadorCliente));
        _creadorVentaCompleta = creadorVentaCompleta ?? throw new ArgumentNullException(nameof(creadorVentaCompleta));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
    }

    public async Task<Resultado<CrearVentaConClienteResponse>> EjecutarAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // 1. Procesar Contratante
        var resultadoContratante = await _procesadorCliente.ProcesarClienteAsync(
            request.Contratante, TipoCliente.Contratante, idCompania, cancellationToken);

        if (resultadoContratante.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoContratante.Errores);

        var contratanteInfo = resultadoContratante.Valor!;

        // 2. Procesar Titular
        var resultadoTitular = await _procesadorCliente.ProcesarClienteAsync(
            request.Titular, TipoCliente.Titular, idCompania, cancellationToken);

        if (resultadoTitular.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoTitular.Errores);

        var titularInfo = resultadoTitular.Valor!;

        // 3. Procesar Facturación
        var resultadoFacturacion = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
            request.Facturacion, idCompania, cancellationToken);

        if (resultadoFacturacion.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoFacturacion.Errores);

        var facturacionInfo = resultadoFacturacion.Valor!;

        // 4. Crear Contratante solo si es nuevo (ClienteCreado = true y IntervinienteExistente = null)
        // Si IntervinienteExistente != null, el helper ya detectó que existe y usará el existente
        if (request.Contratante.IntervinienteCompleto != null && contratanteInfo.ClienteCreado && contratanteInfo.IntervinienteExistente == null)
        {
            var resultadoGuardarContratante = await GuardarClienteAsync(
                request.Contratante.IntervinienteCompleto,
                contratanteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarContratante.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarContratante.Errores);

            contratanteInfo = resultadoGuardarContratante.Valor!;
        }

        // 5. Crear Titular solo si es nuevo (ClienteCreado = true y IntervinienteExistente = null)
        // Si IntervinienteExistente != null, el helper ya detectó que existe y usará el existente
        if (request.Titular.IntervinienteCompleto != null && titularInfo.ClienteCreado && titularInfo.IntervinienteExistente == null)
        {
            var resultadoGuardarTitular = await GuardarClienteAsync(
                request.Titular.IntervinienteCompleto,
                titularInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarTitular.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarTitular.Errores);

            titularInfo = resultadoGuardarTitular.Valor!;
        }

        // 6. Crear Facturación solo si es nueva (ClienteCreado = true y IntervinienteExistente = null)
        // Si IntervinienteExistente != null, el helper ya detectó que existe y usará el existente
        if (request.Facturacion.IntervinienteCompleto != null && facturacionInfo.ClienteCreado && facturacionInfo.IntervinienteExistente == null)
        {
            var resultadoGuardarFacturacion = await GuardarIntervinienteAsync(
                request.Facturacion.IntervinienteCompleto,
                facturacionInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarFacturacion.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarFacturacion.Errores);

            facturacionInfo = resultadoGuardarFacturacion.Valor!;
        }

        // 7. Determinar si se intenta crear venta
        if (request.Venta == null)
        {
            return CrearRespuestaSoloClientes(contratanteInfo, titularInfo, facturacionInfo);
        }

        // 8. Validar campos de venta (sin validar IDs que se asignan automáticamente)
        var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosVenta(request.Venta);
        if (camposFaltantes.Count > 0)
        {
            return CrearRespuestaConCamposFaltantes(
                contratanteInfo, titularInfo, facturacionInfo, camposFaltantes);
        }

        // 9. Crear venta completa usando helper (con IDs de los clientes procesados)
        var ventaRequestConIds = new GuardarVentaCompletaRequest(
            IdVentas: request.Venta.IdVentas,
            IdCompania: idCompania,
            IdVentasPadre: request.Venta.IdVentasPadre,
            IdClienteTipoContratante: contratanteInfo.IdCliente,
            IdClienteTipoTitular: titularInfo.IdCliente,
            IdIntervinienteTipoFacturacion: facturacionInfo.IdInterviniente,
            IdGrupoProducto: request.Venta.IdGrupoProducto,
            IdProducto: request.Venta.IdProducto,
            IdPlan: request.Venta.IdPlan,
            IdCatPeriodicidadPago: request.Venta.IdCatPeriodicidadPago,
            Monto: request.Venta.Monto,
            IdCatFormaPago: request.Venta.IdCatFormaPago,
            IdCatEtapa: request.Venta.IdCatEtapa,
            IdCatEstado: request.Venta.IdCatEstado,
            IdCatTipoVenta: request.Venta.IdCatTipoVenta,
            IdVendedor: request.Venta.IdVendedor,
            IdJerarquiaZona: request.Venta.IdJerarquiaZona,
            IdLugar: request.Venta.IdLugar,
            MetodosPago: request.Venta.MetodosPago,
            Documentos: request.Venta.Documentos,
            Inmuebles: request.Venta.Inmuebles);

        // Usar contratanteInfo como referencia para el helper (solo necesita los IDs)
        var resultadoVenta = await _creadorVentaCompleta.CrearVentaCompletaAsync(
            ventaRequestConIds, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);

        if (resultadoVenta.EsFallido)
        {
            return Resultado<CrearVentaConClienteResponse>.Fallo(
                $"Clientes procesados exitosamente, pero error al crear venta: {string.Join(", ", resultadoVenta.Errores)}");
        }

        return CrearRespuestaExito(contratanteInfo, titularInfo, facturacionInfo, resultadoVenta.Valor!);
    }

    private async Task<Resultado<ClienteInfo>> GuardarClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validar campos obligatorios si es creación
        if (clienteInfo.ClienteCreado)
        {
            var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosCliente(request);
            if (camposFaltantes.Count > 0)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"Para crear un nuevo cliente, los siguientes campos son obligatorios: {string.Join(", ", camposFaltantes)}");
            }
        }

        // Obtener o crear interviniente (solo crear, no actualizar)
        var interviniente = clienteInfo.IntervinienteExistente;
        if (interviniente == null)
        {
            // Verificación adicional: buscar por número de identificación y compañía antes de crear
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion, cancellationToken);
                
                if (intervinienteExistente != null && intervinienteExistente.Activo && intervinienteExistente.IdCompania == idCompania)
                {
                    // El interviniente ya existe, usar el existente
                    interviniente = intervinienteExistente;
                }
            }
            
            // Solo crear si realmente no existe
            if (interviniente == null)
            {
                interviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
                    request, idCompania, null, usuarioAuditoria);
                interviniente = await _intervinienteRepositorio.CrearAsync(interviniente, cancellationToken);
            }
        }
        // Si interviniente existe, no actualizar, solo usar el existente

        // Obtener o crear cliente (solo si hay datos de cliente en el request)
        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);

        if (request.Cliente != null)
        {
            if (cliente == null)
            {
                // Solo crear si no existe
                cliente = ConstructorEntidadesHelper.ConstruirCliente(
                    request, interviniente.IdIntervinientes, null, usuarioAuditoria);
                cliente = await _clienteRepositorio.CrearAsync(cliente, cancellationToken);
            }
            // Si cliente existe, no actualizar, solo usar el existente

            // Procesar contactos si vienen en el request
            if (request.Cliente.Contactos != null && request.Cliente.Contactos.Count > 0 && cliente != null)
            {
                foreach (var contactoRequest in request.Cliente.Contactos)
                {
                    // Validar contacto
                    var validacionContacto = ValidarContacto(contactoRequest);
                    if (validacionContacto != null)
                    {
                        return Resultado<ClienteInfo>.Fallo(validacionContacto);
                    }

                    Contacto contacto;
                    if (contactoRequest.IdContactos == null || contactoRequest.IdContactos == Guid.Empty)
                    {
                        // Crear nuevo contacto
                        contacto = new Contacto(
                            idClientes: cliente.IdClientes,
                            idCatTipoContacto: contactoRequest.IdCatTipoContacto,
                            identificacion: contactoRequest.Identificacion,
                            nombres: contactoRequest.Nombres,
                            apellidos: contactoRequest.Apellidos,
                            correo: contactoRequest.Correo,
                            telefonos: contactoRequest.Telefonos,
                            usuarioAuditoria: usuarioAuditoria,
                            telefono2: contactoRequest.Telefono2,
                            telefono3: contactoRequest.Telefono3);

                        await _contactoRepositorio.CrearAsync(contacto, cancellationToken);
                    }
                    else
                    {
                        // Actualizar existente
                        contacto = await _contactoRepositorio.ObtenerPorIdConTrackingAsync(
                            contactoRequest.IdContactos.Value, cancellationToken);

                        if (contacto == null)
                        {
                            return Resultado<ClienteInfo>.Fallo(
                                $"No se encontró el contacto con ID {contactoRequest.IdContactos}");
                        }

                        // Validar que pertenece al cliente correcto
                        if (contacto.IdClientes != cliente.IdClientes)
                        {
                            return Resultado<ClienteInfo>.Fallo(
                                "El contacto no pertenece a este cliente");
                        }

                        // Actualizar usando método de dominio
                        contacto.Actualizar(
                            idCatTipoContacto: contactoRequest.IdCatTipoContacto,
                            identificacion: contactoRequest.Identificacion,
                            nombres: contactoRequest.Nombres,
                            apellidos: contactoRequest.Apellidos,
                            correo: contactoRequest.Correo,
                            telefonos: contactoRequest.Telefonos,
                            usuarioAuditoria: usuarioAuditoria,
                            telefono2: contactoRequest.Telefono2,
                            telefono3: contactoRequest.Telefono3);

                        await _contactoRepositorio.ActualizarAsync(contacto, cancellationToken);
                    }
                }
            }
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente?.IdClientes ?? Guid.Empty,
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = clienteInfo.ClienteCreado,
            EsActualizacion = false, // Nunca se actualiza, solo se crea o usa existente
            IntervinienteExistente = interviniente,
            Tipo = clienteInfo.Tipo
        });
    }

    private static string? ValidarContacto(ContactoCompletoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Identificacion))
        {
            return "La identificación del contacto es requerida";
        }

        if (string.IsNullOrWhiteSpace(request.Nombres))
        {
            return "Los nombres del contacto son requeridos";
        }

        if (string.IsNullOrWhiteSpace(request.Apellidos))
        {
            return "Los apellidos del contacto son requeridos";
        }

        if (string.IsNullOrWhiteSpace(request.Correo))
        {
            return "El correo del contacto es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.Telefonos))
        {
            return "El teléfono del contacto es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
        {
            return "El IdCatTipoContacto del contacto es requerido";
        }

        return null;
    }

    private async Task<Resultado<ClienteInfo>> GuardarIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo intervinienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validar que NO tenga Cliente (facturación solo es interviniente)
        if (request.Cliente != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "El interviniente de facturación no debe incluir datos de Cliente");
        }

        // Validar campos obligatorios si es creación (solo interviniente, sin cliente)
        if (intervinienteInfo.ClienteCreado)
        {
            var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosInterviniente(request);
            if (camposFaltantes.Count > 0)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"Para crear un nuevo interviniente de facturación, los siguientes campos son obligatorios: {string.Join(", ", camposFaltantes)}");
            }
        }

        // Obtener o crear interviniente (solo crear, no actualizar)
        var interviniente = intervinienteInfo.IntervinienteExistente;
        if (interviniente == null)
        {
            // Verificación adicional: buscar por número de identificación y compañía antes de crear
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion, cancellationToken);
                
                if (intervinienteExistente != null && intervinienteExistente.Activo && intervinienteExistente.IdCompania == idCompania)
                {
                    // El interviniente ya existe, usar el existente
                    interviniente = intervinienteExistente;
                }
            }
            
            // Solo crear si realmente no existe
            if (interviniente == null)
            {
                interviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
                    request, idCompania, null, usuarioAuditoria);
                interviniente = await _intervinienteRepositorio.CrearAsync(interviniente, cancellationToken);
            }
        }
        // Si interviniente existe, no actualizar, solo usar el existente

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty, // Facturación no tiene cliente
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = intervinienteInfo.ClienteCreado,
            EsActualizacion = false, // Nunca se actualiza, solo se crea o usa existente
            IntervinienteExistente = interviniente,
            Tipo = TipoCliente.Facturacion
        });
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaSoloClientes(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes procesados exitosamente. No se creó venta porque no se proporcionaron los datos necesarios."));
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaConCamposFaltantes(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        List<string> camposFaltantes)
    {
        var mensaje = $"Clientes procesados exitosamente. Para crear la venta, faltan los siguientes campos obligatorios: {string.Join(", ", camposFaltantes)}";

        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: camposFaltantes,
                Mensaje: mensaje));
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaExito(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        VentaDto venta)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: venta,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes y venta creados exitosamente"));
    }
}