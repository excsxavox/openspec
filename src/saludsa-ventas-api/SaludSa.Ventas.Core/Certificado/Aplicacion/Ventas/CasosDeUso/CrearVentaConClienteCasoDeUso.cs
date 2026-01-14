using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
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
        // 1. Procesar Contratante
        var resultadoContratante = await _procesadorCliente.ProcesarClienteAsync(
            request.Contratante, TipoCliente.Contratante, idCompania, cancellationToken);

        if (resultadoContratante.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoContratante.Errores);

        var contratanteInfo = resultadoContratante.Valor!;

        // Validar que el contratante tenga número de identificación (obligatorio)
        if (request.Contratante.PersonaCompleta != null)
        {
            if (string.IsNullOrWhiteSpace(request.Contratante.PersonaCompleta.NumeroIdentificacion))
            {
                return Resultado<CrearVentaConClienteResponse>.Fallo(
                    "El número de identificación (cédula) es obligatorio para el contratante");
            }
        }
        else if (contratanteInfo.PersonaExistente != null)
        {
            // Si la persona ya existe, verificar que tenga número de identificación
            if (string.IsNullOrWhiteSpace(contratanteInfo.PersonaExistente.NumeroIdentificacion))
            {
                return Resultado<CrearVentaConClienteResponse>.Fallo(
                    "La persona del contratante debe tener un número de identificación (cédula)");
            }
        }

        // 2. Procesar Titular
        var resultadoTitular = await _procesadorCliente.ProcesarClienteAsync(
            request.Titular, TipoCliente.Titular, idCompania, cancellationToken);

        if (resultadoTitular.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoTitular.Errores);

        var titularInfo = resultadoTitular.Valor!;

        // 3. Procesar Facturación
        var resultadoFacturacion = await _procesadorCliente.ProcesarPersonaFacturacionAsync(
            request.Facturacion, idCompania, cancellationToken);

        if (resultadoFacturacion.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoFacturacion.Errores);

        var facturacionInfo = resultadoFacturacion.Valor!;

        // 4. Crear Contratante solo si es nuevo (ClienteCreado = true y PersonaExistente = null)
        // Si PersonaExistente != null, el helper ya detectó que existe y usará la existente
        if (request.Contratante.PersonaCompleta != null && contratanteInfo.ClienteCreado && contratanteInfo.PersonaExistente == null)
        {
            var resultadoGuardarContratante = await GuardarClienteAsync(
                request.Contratante.PersonaCompleta,
                contratanteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarContratante.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarContratante.Errores);

            contratanteInfo = resultadoGuardarContratante.Valor!;
        }

        // 5. Crear Titular solo si es nuevo (ClienteCreado = true y PersonaExistente = null)
        // Si PersonaExistente != null, el helper ya detectó que existe y usará la existente
        if (request.Titular.PersonaCompleta != null && titularInfo.ClienteCreado && titularInfo.PersonaExistente == null)
        {
            var resultadoGuardarTitular = await GuardarClienteAsync(
                request.Titular.PersonaCompleta,
                titularInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarTitular.EsFallido)
                return Resultado<CrearVentaConClienteResponse>.Fallo(resultadoGuardarTitular.Errores);

            titularInfo = resultadoGuardarTitular.Valor!;
        }

        // 6. Crear Facturación solo si es nueva (ClienteCreado = true y PersonaExistente = null)
        // Si PersonaExistente != null, el helper ya detectó que existe y usará la existente
        if (request.Facturacion.PersonaCompleta != null && facturacionInfo.ClienteCreado && facturacionInfo.PersonaExistente == null)
        {
            var resultadoGuardarFacturacion = await GuardarPersonaAsync(
                request.Facturacion.PersonaCompleta,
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
        if (camposFaltantes.Any())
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
            IdPersonaTipoFacturacion: facturacionInfo.IdPersona,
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

        // Nota: La validación de NumeroIdentificacion para contratante se hace en EjecutarAsync

        // Obtener o crear persona (solo crear, no actualizar)
        var persona = clienteInfo.PersonaExistente;
        if (persona == null)
        {
            // Verificación adicional: buscar por número de identificación y compañía antes de crear
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var personaExistente = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion, cancellationToken);
                
                if (personaExistente != null && personaExistente.Activo && personaExistente.IdCompania == idCompania)
                {
                    // La persona ya existe, usar la existente
                    persona = personaExistente;
                }
            }
            
            // Solo crear si realmente no existe
            if (persona == null)
            {
                persona = ConstructorEntidadesHelper.ConstruirPersona(
                    request, idCompania, null, usuarioAuditoria);
                persona = await _personaRepositorio.CrearAsync(persona, cancellationToken);
            }
        }
        // Si persona existe, no actualizar, solo usar la existente

        // Obtener o crear cliente (solo si hay datos de cliente en el request)
        var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
            persona.IdPersonas, cancellationToken);

        if (request.Cliente != null)
        {
            if (cliente == null)
            {
                // Solo crear si no existe
                cliente = ConstructorEntidadesHelper.ConstruirCliente(
                    request, persona.IdPersonas, null, usuarioAuditoria);
                cliente = await _clienteRepositorio.CrearAsync(cliente, cancellationToken);
            }
            // Si cliente existe, no actualizar, solo usar la existente
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente?.IdClientes ?? Guid.Empty,
            IdPersona = persona.IdPersonas,
            ClienteCreado = clienteInfo.ClienteCreado,
            EsActualizacion = false, // Nunca se actualiza, solo se crea o usa existente
            PersonaExistente = persona,
            Tipo = clienteInfo.Tipo
        });
    }

    private async Task<Resultado<ClienteInfo>> GuardarPersonaAsync(
        GuardarPersonaCompletaRequest request,
        ClienteInfo personaInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validar que NO tenga Cliente (facturación solo es persona)
        if (request.Cliente != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "La persona de facturación no debe incluir datos de Cliente");
        }

        // Validar campos obligatorios si es creación (solo persona, sin cliente)
        if (personaInfo.ClienteCreado)
        {
            var camposFaltantes = ValidacionVentaConClienteHelper.ValidarCamposObligatoriosPersona(request);
            if (camposFaltantes.Any())
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"Para crear una nueva persona de facturación, los siguientes campos son obligatorios: {string.Join(", ", camposFaltantes)}");
            }
        }

        // Obtener o crear persona (solo crear, no actualizar)
        var persona = personaInfo.PersonaExistente;
        if (persona == null)
        {
            // Verificación adicional: buscar por número de identificación y compañía antes de crear
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var personaExistente = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion, cancellationToken);
                
                if (personaExistente != null && personaExistente.Activo && personaExistente.IdCompania == idCompania)
                {
                    // La persona ya existe, usar la existente
                    persona = personaExistente;
                }
            }
            
            // Solo crear si realmente no existe
            if (persona == null)
            {
                persona = ConstructorEntidadesHelper.ConstruirPersona(
                    request, idCompania, null, usuarioAuditoria);
                persona = await _personaRepositorio.CrearAsync(persona, cancellationToken);
            }
        }
        // Si persona existe, no actualizar, solo usar la existente

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty, // Facturación no tiene cliente
            IdPersona = persona.IdPersonas,
            ClienteCreado = personaInfo.ClienteCreado,
            EsActualizacion = false, // Nunca se actualiza, solo se crea o usa existente
            PersonaExistente = persona,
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
                IdPersonaFacturacion: facturacionInfo.IdPersona,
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
                IdPersonaFacturacion: facturacionInfo.IdPersona,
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
                IdPersonaFacturacion: facturacionInfo.IdPersona,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes y venta creados exitosamente"));
    }
}