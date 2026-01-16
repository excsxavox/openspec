using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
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
        var clientesInfo = await ProcesarClientesAsync(request, idCompania, usuarioAuditoria, cancellationToken);
        if (clientesInfo.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(clientesInfo.Errores);

        var info = clientesInfo.Valor!;
        return await ProcesarVentaSiExisteAsync(request, info, idCompania, usuarioAuditoria, cancellationToken);
    }

    private async Task<Resultado<(ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion)>> ProcesarClientesAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contratante = await ProcesarYGuardarClienteAsync(
            request.Contratante, TipoCliente.Contratante, idCompania, usuarioAuditoria, cancellationToken);
        if (contratante.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(contratante.Errores);

        var titular = await ProcesarYGuardarClienteAsync(
            request.Titular, TipoCliente.Titular, idCompania, usuarioAuditoria, cancellationToken);
        if (titular.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(titular.Errores);

        var facturacion = await ProcesarYGuardarFacturacionAsync(
            request.Facturacion, idCompania, usuarioAuditoria, cancellationToken);
        if (facturacion.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(facturacion.Errores);

        return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Exito(
            (contratante.Valor!, titular.Valor!, facturacion.Valor!));
    }

    private async Task<Resultado<ClienteInfo>> ProcesarYGuardarClienteAsync(
        ClienteIntervinienteRequest clienteRequest,
        TipoCliente tipoCliente,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultado = await _procesadorCliente.ProcesarClienteAsync(
            clienteRequest, tipoCliente, idCompania, cancellationToken);

        if (resultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultado.Errores);

        var clienteInfo = resultado.Valor!;

        if (clienteRequest.IntervinienteCompleto != null && clienteInfo.ClienteCreado && clienteInfo.IntervinienteExistente == null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                clienteRequest.IntervinienteCompleto,
                clienteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            clienteInfo = resultadoGuardar.Valor!;
        }

        return Resultado<ClienteInfo>.Exito(clienteInfo);
    }

    private async Task<Resultado<ClienteInfo>> ProcesarYGuardarFacturacionAsync(
        IntervinienteFacturacionRequest facturacionRequest,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultado = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
            facturacionRequest, idCompania, cancellationToken);

        if (resultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultado.Errores);

        var facturacionInfo = resultado.Valor!;

        if (facturacionRequest.IntervinienteCompleto != null && facturacionInfo.ClienteCreado && facturacionInfo.IntervinienteExistente == null)
        {
            var resultadoGuardar = await GuardarIntervinienteAsync(
                facturacionRequest.IntervinienteCompleto,
                facturacionInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            facturacionInfo = resultadoGuardar.Valor!;
        }

        return Resultado<ClienteInfo>.Exito(facturacionInfo);
    }

    private async Task<Resultado<CrearVentaConClienteResponse>> ProcesarVentaSiExisteAsync(
        CrearVentaConClienteRequest request,
        (ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion) clientesInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Venta == null)
        {
            return CrearRespuestaSoloClientes(
                clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion);
        }

        var validacion = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosVenta(request.Venta);
        if (validacion.Count > 0)
        {
            return CrearRespuestaConCamposFaltantes(
                clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion, validacion);
        }

        var ventaRequest = CrearVentaRequestConIds(request.Venta, clientesInfo, idCompania);
        var resultadoVenta = await _creadorVentaCompleta.CrearVentaCompletaAsync(
            ventaRequest, clientesInfo.Contratante, idCompania, usuarioAuditoria, cancellationToken);

        if (resultadoVenta.EsFallido)
        {
            return Resultado<CrearVentaConClienteResponse>.Fallo(
                $"Clientes procesados exitosamente, pero error al crear venta: {string.Join(", ", resultadoVenta.Errores)}");
        }

        return CrearRespuestaExito(
            clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion, resultadoVenta.Valor!);
    }

    private static GuardarVentaCompletaRequest CrearVentaRequestConIds(
        GuardarVentaCompletaRequest ventaRequest,
        (ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion) clientesInfo,
        Guid idCompania)
    {
        return new GuardarVentaCompletaRequest(
            IdVentas: ventaRequest.IdVentas,
            IdCompania: idCompania,
            IdVentasPadre: ventaRequest.IdVentasPadre,
            IdClienteTipoContratante: clientesInfo.Contratante.IdCliente,
            IdClienteTipoTitular: clientesInfo.Titular.IdCliente,
            IdIntervinienteTipoFacturacion: clientesInfo.Facturacion.IdInterviniente,
            IdGrupoProducto: ventaRequest.IdGrupoProducto,
            IdProducto: ventaRequest.IdProducto,
            IdPlan: ventaRequest.IdPlan,
            IdCatPeriodicidadPago: ventaRequest.IdCatPeriodicidadPago,
            Monto: ventaRequest.Monto,
            IdCatFormaPago: ventaRequest.IdCatFormaPago,
            IdCatEtapa: ventaRequest.IdCatEtapa,
            IdCatEstado: ventaRequest.IdCatEstado,
            IdCatTipoVenta: ventaRequest.IdCatTipoVenta,
            IdVendedor: ventaRequest.IdVendedor,
            IdJerarquiaZona: ventaRequest.IdJerarquiaZona,
            IdLugar: ventaRequest.IdLugar,
            MetodosPago: ventaRequest.MetodosPago,
            Documentos: ventaRequest.Documentos,
            Inmuebles: ventaRequest.Inmuebles);
    }

    private async Task<Resultado<ClienteInfo>> GuardarClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacionResultado = ValidarCamposObligatoriosSiEsCreacion(clienteInfo, request);
        if (validacionResultado.EsFallido)
            return validacionResultado;

        var intervinienteResultado = await ObtenerOCrearIntervinienteAsync(
            request, clienteInfo, idCompania, usuarioAuditoria, cancellationToken);
        if (intervinienteResultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(intervinienteResultado.Errores);

        var interviniente = intervinienteResultado.Valor!;
        var cliente = await ObtenerOCrearClienteAsync(
            request, interviniente, usuarioAuditoria, cancellationToken);
        if (cliente.EsFallido)
            return Resultado<ClienteInfo>.Fallo(cliente.Errores);

        var clienteEntidad = cliente.Valor;
        if (request.Cliente != null && clienteEntidad != null)
        {
            var contactosResultado = await ProcesarContactosAsync(
                request.Cliente.Contactos, clienteEntidad, usuarioAuditoria, cancellationToken);
            if (contactosResultado.EsFallido)
                return Resultado<ClienteInfo>.Fallo(contactosResultado.Errores);
        }

        return CrearClienteInfoExito(clienteEntidad, interviniente, clienteInfo);
    }

    private static Resultado<ClienteInfo> ValidarCamposObligatoriosSiEsCreacion(
        ClienteInfo clienteInfo,
        GuardarIntervinienteCompletaRequest request)
    {
        if (!clienteInfo.ClienteCreado)
            return Resultado<ClienteInfo>.Exito(null!);

        var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosCliente(request);
        if (camposFaltantes.Count > 0)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"Para crear un nuevo cliente, los siguientes campos son obligatorios: {string.Join(", ", camposFaltantes)}");
        }

        return Resultado<ClienteInfo>.Exito(null!);
    }

    private async Task<Resultado<Interviniente>> ObtenerOCrearIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var interviniente = clienteInfo.IntervinienteExistente;
        if (interviniente != null)
            return Resultado<Interviniente>.Exito(interviniente);

        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                request.NumeroIdentificacion, cancellationToken);
            
            if (intervinienteExistente != null && intervinienteExistente.Activo && intervinienteExistente.IdCompania == idCompania)
            {
                return Resultado<Interviniente>.Exito(intervinienteExistente);
            }
        }
        
        interviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
            request, idCompania, null, usuarioAuditoria);
        interviniente = await _intervinienteRepositorio.CrearAsync(interviniente, cancellationToken);
        
        return Resultado<Interviniente>.Exito(interviniente);
    }

    private async Task<Resultado<ClienteEntidad?>> ObtenerOCrearClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Interviniente interviniente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);

        if (request.Cliente != null && cliente == null)
        {
            cliente = ConstructorEntidadesHelper.ConstruirCliente(
                request, interviniente.IdIntervinientes, null, usuarioAuditoria);
            cliente = await _clienteRepositorio.CrearAsync(cliente, cancellationToken);
        }

        return Resultado<ClienteEntidad?>.Exito(cliente);
    }

    private async Task<Resultado> ProcesarContactosAsync(
        List<ContactoCompletoRequest>? contactosRequest,
        ClienteEntidad cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (contactosRequest == null || contactosRequest.Count == 0)
            return Resultado.Exito();

        foreach (var contactoRequest in contactosRequest)
        {
            var validacionContacto = ValidarContacto(contactoRequest);
            if (validacionContacto != null)
            {
                return Resultado.Fallo(validacionContacto);
            }

            var contactoResultado = await ProcesarContactoAsync(
                contactoRequest, cliente, usuarioAuditoria, cancellationToken);
            if (contactoResultado.EsFallido)
                return contactoResultado;
        }

        return Resultado.Exito();
    }

    private async Task<Resultado> ProcesarContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntidad cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esCreacion = contactoRequest.IdContactos == null || contactoRequest.IdContactos == Guid.Empty;

        if (esCreacion)
        {
            return await CrearContactoAsync(contactoRequest, cliente, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await ActualizarContactoAsync(contactoRequest, cliente, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado> CrearContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntidad cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contacto = new Contacto(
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
        return Resultado.Exito();
    }

    private async Task<Resultado> ActualizarContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntidad cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contacto = await _contactoRepositorio.ObtenerPorIdConTrackingAsync(
            contactoRequest.IdContactos!.Value, cancellationToken);

        if (contacto == null)
        {
            return Resultado.Fallo($"No se encontró el contacto con ID {contactoRequest.IdContactos}");
        }

        if (contacto.IdClientes != cliente.IdClientes)
        {
            return Resultado.Fallo("El contacto no pertenece a este cliente");
        }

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
        return Resultado.Exito();
    }

    private static Resultado<ClienteInfo> CrearClienteInfoExito(
        ClienteEntidad? cliente,
        Interviniente interviniente,
        ClienteInfo clienteInfoOriginal)
    {
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente?.IdClientes ?? Guid.Empty,
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = clienteInfoOriginal.ClienteCreado,
            EsActualizacion = false,
            IntervinienteExistente = interviniente,
            Tipo = clienteInfoOriginal.Tipo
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