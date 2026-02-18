using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Grpc.Core;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente.
/// Este caso de uso orquesta las llamadas a servicios especializados para obtener y preparar los datos necesarios.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaCasoDeUso : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string ClaveLoggingIdVentas = "IdVentas";
    private const string ClaveLoggingCodigoTipoContacto = "CodigoTipoContacto";
    private const string ClaveLoggingMensaje = "Mensaje";
    
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;

    public EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta usando el servicio refactorizado
        var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        var idEmpresa = await _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, cancellationToken);

        // 3. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);
        
        _loggerEventGrid.Info(
            "Cálculo de idTipoCliente para consulta de plantillas",
            new Dictionary<string, string>
            {
                { "IdClienteTipoContratante", venta.IdClienteTipoContratante.ToString() },
                { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() },
                { "SonIguales", (venta.IdClienteTipoContratante == venta.IdClienteTipoTitular).ToString() },
                { "IdTipoClienteCalculado", idTipoCliente.ToString() },
                { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
            });

        // 4. Obtener datos del cliente titular usando el servicio refactorizado
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener documentos (buscar certificado)
        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(request.IdVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago usando el servicio refactorizado
        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago usando el servicio refactorizado
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza desde IdContratoAffinity (contract_id de Affinity)
        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
            : null;

        // 10. Obtener nombre del plan usando el servicio refactorizado
        var nombrePlan = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

        // 11. Construir el request enriquecido usando el servicio refactorizado
        var datosRequest = new DatosRequestEnriquecidoDesdeVenta(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            IdTipoCliente: idTipoCliente,
            DatosTitular: datosTitular,
            IntervinienteFacturacion: intervinienteFacturacion,
            IdTipoPago: idTipoPago,
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            NombrePlan: nombrePlan,
            NumeroPoliza: numeroPoliza,
            NumeroCertificado: documentoCertificado?.NumeroCertificado,
            IdGeneradoPorUsuario: documentoCertificado?.IdGeneradoPorUsuario);
        
        return _construccionRequestServicio.ConstruirRequestDesdeVenta(datosRequest);
    }

    /// <summary>
    /// Enriquece un GenerarCertificadoRequest desde una venta con registro en Affinity.
    /// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// Obtiene el número de certificado y el id de contrato desde Affinity.
    /// </summary>
    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        Guid? idCompaniaDelToken,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta usando el servicio refactorizado
        var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        // Priorizar idCompaniaDelToken si está disponible, sino usar venta.IdCompania
        var idCompaniaParaBuscar = idCompaniaDelToken ?? venta.IdCompania;
        var idEmpresaNullable = await _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(idCompaniaParaBuscar, cancellationToken);
        
        if (!idEmpresaNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompaniaParaBuscar}. " +
                "El idSponsor debe obtenerse del token del usuario o de la venta.");
        }
        
        int idEmpresa = idEmpresaNullable.Value;

        (bool esPersona, string? nombrePlanDesdeCatalogo) = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            venta.IdVentas,
            cancellationToken);

        Console.WriteLine($"[DEBUG] ========== ENRIQUECER DESDE VENTA CON REGISTRO ==========");
        Console.WriteLine($"[DEBUG] IdVentas: {venta.IdVentas}, IdEmpresa: {idEmpresa}, EsPersona: {esPersona}");
        Console.WriteLine($"[DEBUG] IdClienteTipoContratante: {venta.IdClienteTipoContratante}, IdClienteTipoTitular: {venta.IdClienteTipoTitular}");

        // 3.1. Si es bienes, obtener datos del contratante (solicitante) y representante legal (asegurado)
        DatosCliente? datosContratante = null;
        string? aseguradoNombresCompletos = null;
        string? aseguradoEmail = null;
        string? aseguradoTelefono = null;
        string? aseguradoCiudad = null;
        string? solicitanteDireccion = null;
        string? solicitanteEmail = null;

        if (!esPersona)
        {
            var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
            datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            aseguradoNombresCompletos = datosBienes.AseguradoNombresCompletos;
            aseguradoEmail = datosBienes.AseguradoEmail;
            aseguradoTelefono = datosBienes.AseguradoTelefono;
            aseguradoCiudad = datosBienes.AseguradoCiudad;
            solicitanteDireccion = datosBienes.SolicitanteDireccion;
            solicitanteEmail = datosBienes.SolicitanteEmail;
        }

        // 4-9. Obtener todos los datos necesarios para el registro
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        (string? numeroCertificado, long? idContratoAffinity) = await _registroAffinityServicio.RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);

        // 10.1. Guardar IdContratoAffinity directamente en la venta cuando se obtiene de Affinity
        if (idContratoAffinity.HasValue)
        {
            await GuardarIdContratoAffinityEnVentaAsync(request.IdVentas, idContratoAffinity.Value, cancellationToken);
        }

        // 11. Obtener nombre del plan (usar el del catálogo o fallback)
        var nombrePlan = nombrePlanDesdeCatalogo ?? await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido usando el servicio refactorizado
        Console.WriteLine($"[DEBUG] Construyendo DatosRequestEnriquecidoConRegistro - DatosContratanteEsNull: {datosContratante == null}, AseguradoNombresCompletos: {aseguradoNombresCompletos ?? "null"}, SolicitanteDireccion: {solicitanteDireccion ?? "null"}, SolicitanteEmail: {solicitanteEmail ?? "null"}");
        
        var datosRequestConRegistro = new DatosRequestEnriquecidoConRegistro(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            DatosRegistro: datosRegistro,
            NumeroCertificado: numeroCertificado,
            IdContratoAffinity: idContratoAffinity,
            PlanNombre: nombrePlan,
            IdUsuario: idUsuario,
            DatosContratante: datosContratante,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            SolicitanteDireccion: solicitanteDireccion,
            SolicitanteEmail: solicitanteEmail);
        
        var requestEnriquecido = _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
        
        Console.WriteLine($"[DEBUG] Request enriquecido construido - NombresCompletos: {requestEnriquecido.NombresCompletos ?? "null"}, NumeroIdentificacion: {requestEnriquecido.NumeroIdentificacion ?? "null"}, AseguradoNombresCompletos: {requestEnriquecido.AseguradoNombresCompletos ?? "null"}, SolicitanteDireccion: {requestEnriquecido.SolicitanteDireccion ?? "null"}, SolicitanteEmail: {requestEnriquecido.SolicitanteEmail ?? "null"}");
        
        return requestEnriquecido;
    }

    /// <summary>
    /// Guarda el IdContratoAffinity directamente en la venta cuando se obtiene de Affinity
    /// </summary>
    private async Task GuardarIdContratoAffinityEnVentaAsync(
        Guid idVentas,
        long idContratoAffinity,
        CancellationToken cancellationToken)
    {
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdConTrackingAsync(idVentas, cancellationToken);
        if (venta == null || !venta.Activo)
        {
            _loggerEventGrid.Warning(
                "No se pudo guardar IdContratoAffinity: la venta no existe o está inactiva",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, idVentas.ToString() },
                    { "IdContratoAffinity", idContratoAffinity.ToString() },
                    { "VentaExiste", (venta != null).ToString() },
                    { "VentaActiva", venta?.Activo.ToString() ?? "N/A" }
                });
            return;
        }
        
        venta.IdContratoAffinity = idContratoAffinity;
        await _repositorios.VentaRepositorio.ActualizarAsync(venta, cancellationToken);
        
        _loggerEventGrid.Info(
            "IdContratoAffinity guardado exitosamente en la tabla Ventas",
            new Dictionary<string, string>
            {
                { ClaveLoggingIdVentas, idVentas.ToString() },
                { "IdContratoAffinity", idContratoAffinity.ToString() }
            });
    }

    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity
    /// OPTIMIZACIÓN: Usa instancias separadas de repositorios para paralelizar consultas independientes
    /// IMPORTANTE: Los servicios inyectados (ObtencionDatosClienteServicio, ObtencionMetodosPagoServicio) 
    /// usan repositorios con DbContext scoped compartido, por lo que deben ejecutarse secuencialmente
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        // Crear instancias separadas de repositorios para paralelizar consultas independientes
        var intervinienteRepositorio1 = await _dependenciasAdicionales.RepositorioFactory.CrearIntervinienteRepositorioAsync(cancellationToken);
        var clienteRepositorio2 = await _dependenciasAdicionales.RepositorioFactory.CrearClienteRepositorioAsync(cancellationToken);
        
        // IMPORTANTE: Los servicios inyectados usan repositorios con DbContext scoped compartido,
        // por lo que deben ejecutarse secuencialmente para evitar errores de concurrencia
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        
        // Paralelizar solo las consultas que usan repositorios separados
        var intervinienteFacturacionTask = intervinienteRepositorio1.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);
        var clienteTitularTask = clienteRepositorio2.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular, cancellationToken);
        
        // Esperar las consultas paralelas que usan repositorios separados
        await Task.WhenAll(intervinienteFacturacionTask, clienteTitularTask);
        
        var intervinienteFacturacion = await intervinienteFacturacionTask;
        var clienteTitular = await clienteTitularTask;
        
        // Validar que el interviniente de facturación existe y está activo
        if (intervinienteFacturacion == null)
        {
            _loggerEventGrid.Error(
                "Interviniente de facturación no encontrado o inactivo",
                null,
                new Dictionary<string, string>
                {
                    { "IdIntervinienteTipoFacturacion", venta.IdIntervinienteTipoFacturacion.ToString() },
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
                });
            throw new InvalidOperationException(
                $"No se encontró el interviniente de facturación con ID {venta.IdIntervinienteTipoFacturacion}. " +
                "El registro puede no existir o estar inactivo.");
        }
        
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
        var idTipoCliente = CalcularIdTipoCliente(venta);

        return new DatosRegistroAffinity
        {
            DatosTitular = datosTitular,
            IntervinienteFacturacion = intervinienteFacturacion,
            MetodoPagoActivo = metodoPagoActivo,
            IdTipoPago = idTipoPago,
            TipoCuentaValor = tipoCuenta,
            NumeroCuentaValor = numeroCuenta,
            IdTipoCliente = (int)idTipoCliente,
            ClienteTitular = clienteTitular
        };
    }

    /// <summary>
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
        // Si IdClienteTipoContratante == IdClienteTipoTitular → idTipoCliente = 1
        // Si IdClienteTipoContratante != IdClienteTipoTitular → idTipoCliente = 2
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular 
            ? ValoresAdicionales.IdTipoClienteMismoContratanteTitular 
            : ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
    }

    /// <summary>
    /// Obtiene el GUID del tipo de contacto desde el catálogo maestro-detalles usando gRPC.
    /// Usa gRPC: ObtenerCatalogoPorCodigoAsync con codigo="TIPO_CONTACTO"
    /// </summary>
    private async Task<Guid?> ObtenerGuidTipoContactoDesdeCatalogoAsync(
        string codigoTipoContacto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoContacto))
        {
            return null;
        }

        try
        {
            // Usar gRPC para obtener el catálogo maestro con detalles por código
            // Envolver en try-catch adicional para asegurar que cualquier RpcException sea capturada
            CatalogoRespuestaDto? respuesta = null;
            try
            {
                respuesta = await _dependenciasAdicionales.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                    "TIPO_CONTACTO",
                    idEmpresa: null,
                    cancellationToken);
            }
            catch (RpcException rpcExInner)
            {
                // Capturar RpcException específicamente aquí para evitar propagación
                _loggerEventGrid.Warning(
                    "Error gRPC al obtener catálogo TIPO_CONTACTO (capturado en nivel interno)",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingCodigoTipoContacto, codigoTipoContacto },
                        { "StatusCode", rpcExInner.StatusCode.ToString() },
                        { ClaveLoggingMensaje, rpcExInner.Message }
                    });
                return null;
            }
            
            if (respuesta == null || !respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                
                _loggerEventGrid.Warning(
                    "Error al obtener maestro-detalles de TIPO_CONTACTO por gRPC",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingCodigoTipoContacto, codigoTipoContacto },
                        { "Exito", respuesta.Exito.ToString() },
                        { ClaveLoggingMensaje, respuesta.Mensaje ?? "null" }
                    });
                return null;
            }

            
            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);
            
            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                
                _loggerEventGrid.Warning(
                    "Catálogo TIPO_CONTACTO no tiene detalles",
                    new Dictionary<string, string>
                    {
                        { "CodigoTipoContacto", codigoTipoContacto }
                    });
                return null;
            }
            
            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            
            // Buscar el detalle que coincida con el código
            // CatalogoDetalleDto tiene: Codigo, Valor, Activo, IdCatalogoDetalles
            var detalleEncontrado = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.Activo && (
                    d.Codigo?.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true ||
                    d.Codigo?.Replace("_", "").Equals(codigoNormalizado.Replace("_", ""), StringComparison.OrdinalIgnoreCase) == true ||
                    d.Valor?.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true ||
                    d.Valor?.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true
                ));
            
            if (detalleEncontrado != null)
            {
                
                _loggerEventGrid.Info(
                    "GUID de tipo de contacto encontrado en maestro-detalles por gRPC",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingCodigoTipoContacto, codigoTipoContacto },
                        { "GuidEncontrado", detalleEncontrado.IdCatalogoDetalles.ToString() },
                        { "Codigo", detalleEncontrado.Codigo ?? "null" },
                        { "Valor", detalleEncontrado.Valor ?? "null" }
                    });
                return detalleEncontrado.IdCatalogoDetalles;
            }
            
            
            _loggerEventGrid.Warning(
                "No se encontró tipo de contacto en maestro-detalles",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { "TotalDetalles", catalogoCompleto.Detalles.Count.ToString() }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            
            _loggerEventGrid.Warning(
                "Error de deserialización JSON al obtener GUID de tipo de contacto",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { ClaveLoggingMensaje, jsonEx.Message }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            
            _loggerEventGrid.Warning(
                "Error gRPC al obtener GUID de tipo de contacto",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { "StatusCode", rpcEx.StatusCode.ToString() },
                    { ClaveLoggingMensaje, rpcEx.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            
            _loggerEventGrid.Warning(
                "Error al obtener GUID de tipo de contacto desde maestro-detalles",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { ClaveLoggingMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes
    /// </summary>
    private async Task<DatosBienesEnriquecerHelper.DatosBienesResult> ObtenerDatosBienesAsync(Venta venta, CancellationToken cancellationToken)
    {
        var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
        
        return await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _dependenciasAdicionales.ContactoRepositorio,
            _dependenciasAdicionales.ClienteRepositorio,
            _repositorios.IntervinienteRepositorio,
            ObtenerGuidTipoContactoDesdeCatalogoAsync,
            _loggerEventGrid,
            cancellationToken);
    }
}
