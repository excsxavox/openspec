using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para crear cliente y opcionalmente una venta
/// Si el cliente existe por cédula, se actualiza con los datos enviados
/// Reutiliza GuardarPersonaCompletaRequest y GuardarVentaCompletaRequest para mantener consistencia
/// </summary>
public class CrearVentaConClienteCasoDeUso
{
    private readonly ILogger<CrearVentaConClienteCasoDeUso> _logger;
    private readonly ProcesadorClienteHelper _procesadorCliente;
    private readonly CreadorVentaCompletaHelper _creadorVentaCompleta;
    private readonly IPersonaRepositorio _personaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;

    public CrearVentaConClienteCasoDeUso(
        ILogger<CrearVentaConClienteCasoDeUso> logger,
        ProcesadorClienteHelper procesadorCliente,
        CreadorVentaCompletaHelper creadorVentaCompleta,
        IPersonaRepositorio personaRepositorio,
        IClienteRepositorio clienteRepositorio)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _procesadorCliente = procesadorCliente ?? throw new ArgumentNullException(nameof(procesadorCliente));
        _creadorVentaCompleta = creadorVentaCompleta ?? throw new ArgumentNullException(nameof(creadorVentaCompleta));
        _personaRepositorio = personaRepositorio ?? throw new ArgumentNullException(nameof(personaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
    }

    public async Task<Resultado<CrearVentaConClienteResponse>> EjecutarAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // 1. Procesar cliente
        var resultadoCliente = await _procesadorCliente.ProcesarClienteAsync(
            request, idCompania, cancellationToken);

        if (resultadoCliente.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoCliente.Errores);

        var clienteInfo = resultadoCliente.Valor!;

        // 2. Si es cliente nuevo, crearlo/actualizarlo
        if (request.ClienteNuevo != null)
        {
            var resultadoGuardarCliente = await GuardarClienteAsync(
                request.ClienteNuevo,
                clienteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarCliente.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarCliente.Errores);

            clienteInfo = resultadoGuardarCliente.Valor!;
        }

        // 3. Determinar si se intenta crear venta
        if (!ValidacionVentaConClienteHelper.IntentarCrearVenta(request))
        {
            return CrearRespuestaSoloCliente(clienteInfo);
        }

        // 4. Validar campos de venta
        var ventaRequest = request.Venta!;
        var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosVenta(ventaRequest);
        if (camposFaltantes.Any())
        {
            return CrearRespuestaConCamposFaltantes(clienteInfo, camposFaltantes);
        }

        // 5. Crear venta completa usando helper (con IDs del cliente procesado)
        var ventaRequestConIds = new GuardarVentaCompletaRequest(
            IdVentas: ventaRequest.IdVentas,
            IdCompania: idCompania,
            IdVentasPadre: ventaRequest.IdVentasPadre,
            IdClienteTipoContratante: clienteInfo.IdCliente,
            IdClienteTipoTitular: clienteInfo.IdCliente,
            IdPersonaTipoFacturacion: clienteInfo.IdPersona,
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

        var resultadoVenta = await _creadorVentaCompleta.CrearVentaCompletaAsync(
            ventaRequestConIds, clienteInfo, idCompania, usuarioAuditoria, cancellationToken);

        if (resultadoVenta.EsFallido)
        {
            return Resultado<CrearVentaConClienteResponse>.Fallo(
                $"Cliente procesado exitosamente, pero error al crear venta: {string.Join(", ", resultadoVenta.Errores)}");
        }

        return CrearRespuestaExito(clienteInfo, resultadoVenta.Valor);
    }

    private async Task<Resultado<ClienteInfo>> GuardarClienteAsync(
        GuardarPersonaCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validar campos obligatorios si es creación
        if (clienteInfo.ClienteCreado)
        {
            var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosCliente(request);
            if (camposFaltantes.Any())
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"Para crear un nuevo cliente, los siguientes campos son obligatorios: {string.Join(", ", camposFaltantes)}");
            }
        }

        // Obtener o crear persona
        var persona = clienteInfo.PersonaExistente;
        if (persona == null)
        {
            persona = ConstructorEntidadesHelper.ConstruirPersona(
                request, idCompania, null, usuarioAuditoria);
            persona = await _personaRepositorio.CrearAsync(persona, cancellationToken);
        }
        else
        {
            persona = ConstructorEntidadesHelper.ConstruirPersona(
                request, idCompania, persona, usuarioAuditoria);
            persona = await _personaRepositorio.ActualizarAsync(persona, cancellationToken);
        }

        // Obtener o crear cliente (solo si hay datos de cliente en el request)
        var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
            persona.IdPersonas, cancellationToken);

        if (request.Cliente != null)
        {
            if (cliente == null)
            {
                cliente = ConstructorEntidadesHelper.ConstruirCliente(
                    request, persona.IdPersonas, null, usuarioAuditoria);
                cliente = await _clienteRepositorio.CrearAsync(cliente, cancellationToken);
            }
            else
            {
                cliente = ConstructorEntidadesHelper.ConstruirCliente(
                    request, persona.IdPersonas, cliente, usuarioAuditoria);
                cliente = await _clienteRepositorio.ActualizarAsync(cliente, cancellationToken);
            }
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente?.IdClientes ?? Guid.Empty,
            IdPersona = persona.IdPersonas,
            ClienteCreado = clienteInfo.ClienteCreado,
            EsActualizacion = clienteInfo.EsActualizacion,
            PersonaExistente = persona
        });
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaSoloCliente(ClienteInfo clienteInfo)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: clienteInfo.ClienteCreado,
                ClienteActualizado: clienteInfo.EsActualizacion,
                IdClienteContratante: clienteInfo.IdCliente,
                IdClienteTitular: clienteInfo.IdCliente,
                IdPersonaFacturacion: clienteInfo.IdPersona,
                CamposFaltantesParaVenta: null,
                Mensaje: clienteInfo.EsActualizacion
                    ? "Cliente actualizado exitosamente. No se creó venta porque no se proporcionaron los datos necesarios."
                    : "Cliente guardado exitosamente. No se creó venta porque no se proporcionaron los datos necesarios."));
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaConCamposFaltantes(
        ClienteInfo clienteInfo,
        List<string> camposFaltantes)
    {
        var mensaje = $"Cliente procesado exitosamente. Para crear la venta, faltan los siguientes campos obligatorios: {string.Join(", ", camposFaltantes)}";

        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: clienteInfo.ClienteCreado,
                ClienteActualizado: clienteInfo.EsActualizacion,
                IdClienteContratante: clienteInfo.IdCliente,
                IdClienteTitular: clienteInfo.IdCliente,
                IdPersonaFacturacion: clienteInfo.IdPersona,
                CamposFaltantesParaVenta: camposFaltantes,
                Mensaje: mensaje));
    }

    private Resultado<CrearVentaConClienteResponse> CrearRespuestaExito(
        ClienteInfo clienteInfo,
        VentaDto venta)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: venta,
                ClienteCreado: clienteInfo.ClienteCreado,
                ClienteActualizado: clienteInfo.EsActualizacion,
                IdClienteContratante: clienteInfo.IdCliente,
                IdClienteTitular: clienteInfo.IdCliente,
                IdPersonaFacturacion: clienteInfo.IdPersona,
                CamposFaltantesParaVenta: null,
                Mensaje: clienteInfo.EsActualizacion
                    ? "Cliente actualizado y venta creada exitosamente"
                    : "Cliente y venta creados exitosamente"));
    }
}