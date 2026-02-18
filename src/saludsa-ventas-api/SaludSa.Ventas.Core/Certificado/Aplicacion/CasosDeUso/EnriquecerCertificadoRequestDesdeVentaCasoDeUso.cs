using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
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
    
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IRepositorioFactory _repositorioFactory;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;

    public EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IRepositorioFactory repositorioFactory,
        IContactoRepositorio contactoRepositorio,
        IClienteRepositorio clienteRepositorio,
        ICatalogosGrpcClient catalogosGrpcClient)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _repositorioFactory = repositorioFactory ?? throw new ArgumentNullException(nameof(repositorioFactory));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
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
            Console.WriteLine($"[DEBUG] Es bienes, obteniendo datos del contratante y representante legal");
            
            // Obtener datos del contratante (solicitante)
            if (venta.IdClienteTipoContratante != Guid.Empty)
            {
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                
                Console.WriteLine($"[DEBUG] Datos del contratante obtenidos - NombresCompletos: {datosContratante?.NombresCompletos ?? "null"}, NumeroIdentificacion: {datosContratante?.NumeroIdentificacion ?? "null"}, Nombres: {datosContratante?.Nombres ?? "null"}, Apellidos: {datosContratante?.Apellidos ?? "null"}");
                
                // Obtener interviniente del contratante para dirección y email
                var clienteContratante = await _clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoContratante, cancellationToken);
                if (clienteContratante != null && clienteContratante.IdIntervinientes != Guid.Empty)
                {
                    var intervinienteContratante = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(clienteContratante.IdIntervinientes, cancellationToken);
                    if (intervinienteContratante != null)
                    {
                        solicitanteDireccion = intervinienteContratante.Direccion;
                        solicitanteEmail = intervinienteContratante.CorreoElectronico;
                        Console.WriteLine($"[DEBUG] Datos del interviniente contratante - SolicitanteDireccion: {solicitanteDireccion ?? "null"}, SolicitanteEmail: {solicitanteEmail ?? "null"}");
                    }
                }
                else
                {
                    Console.WriteLine($"[DEBUG] Cliente contratante no tiene interviniente - ClienteContratanteEsNull: {clienteContratante == null}, IdIntervinientes: {clienteContratante?.IdIntervinientes.ToString() ?? "null"}");
                }
                
                // Obtener datos del asegurado (representante legal) desde contactos del cliente contratante
                var guidRepresentanteLegal = await ObtenerGuidTipoContactoDesdeCatalogoAsync("REPRESENTANTE_LEGAL", cancellationToken);
                if (guidRepresentanteLegal.HasValue)
                {
                    Console.WriteLine($"[DEBUG] GUID de REPRESENTANTE_LEGAL obtenido: {guidRepresentanteLegal.Value}, buscando contactos");
                    
                    var contactosContratante = await _contactoRepositorio.ConsultarTodosAsync(
                        venta.IdClienteTipoContratante,
                        new ConsultarContactosFiltros(),
                        cancellationToken);
                    
                    Console.WriteLine($"[DEBUG] Contactos del contratante obtenidos - Total: {contactosContratante.Count}, Activos: {contactosContratante.Count(c => c.Activo)}");
                    
                    var contactoRepresentanteLegal = contactosContratante
                        .FirstOrDefault(c => c.Activo && 
                            Guid.TryParse(c.IdCatTipoContacto, out var guidTipoContacto) && 
                            guidTipoContacto == guidRepresentanteLegal.Value);
                    
                    if (contactoRepresentanteLegal != null)
                    {
                        var partesNombre = new List<string>();
                        if (!string.IsNullOrWhiteSpace(contactoRepresentanteLegal.Nombres))
                        {
                            partesNombre.Add(contactoRepresentanteLegal.Nombres);
                        }
                        if (!string.IsNullOrWhiteSpace(contactoRepresentanteLegal.Apellidos))
                        {
                            partesNombre.Add(contactoRepresentanteLegal.Apellidos);
                        }
                        aseguradoNombresCompletos = partesNombre.Count > 0 ? string.Join(" ", partesNombre) : null;
                        aseguradoEmail = contactoRepresentanteLegal.Correo;
                        aseguradoTelefono = contactoRepresentanteLegal.Telefonos;
                        
                        Console.WriteLine($"[DEBUG] Datos del representante legal obtenidos - AseguradoNombresCompletos: {aseguradoNombresCompletos ?? "null"}, AseguradoEmail: {aseguradoEmail ?? "null"}, AseguradoTelefono: {aseguradoTelefono ?? "null"}");
                    }
                    else
                    {
                        Console.WriteLine($"[DEBUG] No se encontró contacto REPRESENTANTE_LEGAL - TotalContactos: {contactosContratante.Count}");
                    }
                }
            }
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
        var intervinienteRepositorio1 = await _repositorioFactory.CrearIntervinienteRepositorioAsync(cancellationToken);
        var clienteRepositorio2 = await _repositorioFactory.CrearClienteRepositorioAsync(cancellationToken);
        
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
    /// Obtiene el GUID del tipo de contacto desde el catálogo maestro-detalles usando gRPC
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
            Console.WriteLine($"[DEBUG] Obteniendo GUID de tipo de contacto desde gRPC maestro-detalles - Codigo: {codigoTipoContacto}");
            
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                "TIPO_CONTACTO",
                idEmpresa: null,
                cancellationToken);
            
            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                Console.WriteLine($"[DEBUG] Error al obtener maestro-detalles por gRPC - Exito: {respuesta.Exito}, Mensaje: {respuesta.Mensaje ?? "null"}");
                
                _loggerEventGrid.Warning(
                    "Error al obtener maestro-detalles de TIPO_CONTACTO por gRPC",
                    new Dictionary<string, string>
                    {
                        { "CodigoTipoContacto", codigoTipoContacto },
                        { "Exito", respuesta.Exito.ToString() },
                        { "Mensaje", respuesta.Mensaje ?? "null" }
                    });
                return null;
            }

            Console.WriteLine($"[DEBUG] Respuesta de maestro-detalles recibida por gRPC - Length: {respuesta.DatosJson.Length}");
            
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);
            
            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                Console.WriteLine($"[DEBUG] Catálogo TIPO_CONTACTO no tiene detalles o está vacío");
                
                _loggerEventGrid.Warning(
                    "Catálogo TIPO_CONTACTO no tiene detalles",
                    new Dictionary<string, string>
                    {
                        { "CodigoTipoContacto", codigoTipoContacto }
                    });
                return null;
            }
            
            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            
            var detalleEncontrado = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.Activo && (
                    d.Codigo?.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true ||
                    d.Codigo?.Replace("_", "").Equals(codigoNormalizado.Replace("_", ""), StringComparison.OrdinalIgnoreCase) == true ||
                    d.Valor?.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true ||
                    d.Valor?.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) == true
                ));
            
            if (detalleEncontrado != null)
            {
                Console.WriteLine($"[DEBUG] GUID de tipo de contacto encontrado - Codigo: {codigoTipoContacto}, GUID: {detalleEncontrado.IdCatalogoDetalles}, Codigo: {detalleEncontrado.Codigo ?? "null"}, Valor: {detalleEncontrado.Valor ?? "null"}");
                
                _loggerEventGrid.Info(
                    "GUID de tipo de contacto encontrado en maestro-detalles por gRPC",
                    new Dictionary<string, string>
                    {
                        { "CodigoTipoContacto", codigoTipoContacto },
                        { "GuidEncontrado", detalleEncontrado.IdCatalogoDetalles.ToString() },
                        { "Codigo", detalleEncontrado.Codigo ?? "null" },
                        { "Valor", detalleEncontrado.Valor ?? "null" }
                    });
                return detalleEncontrado.IdCatalogoDetalles;
            }
            
            Console.WriteLine($"[DEBUG] No se encontró tipo de contacto {codigoTipoContacto} en maestro-detalles - TotalDetalles: {catalogoCompleto.Detalles.Count}");
            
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
            Console.WriteLine($"[DEBUG] Error de deserialización JSON al obtener GUID de tipo de contacto - Codigo: {codigoTipoContacto}, Error: {jsonEx.Message}");
            
            _loggerEventGrid.Warning(
                "Error de deserialización JSON al obtener GUID de tipo de contacto",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { "Mensaje", jsonEx.Message }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            Console.WriteLine($"[DEBUG] Error gRPC al obtener GUID de tipo de contacto - Codigo: {codigoTipoContacto}, StatusCode: {rpcEx.StatusCode}, Error: {rpcEx.Message}");
            
            _loggerEventGrid.Warning(
                "Error gRPC al obtener GUID de tipo de contacto",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { "StatusCode", rpcEx.StatusCode.ToString() },
                    { "Mensaje", rpcEx.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] Error al obtener GUID de tipo de contacto desde maestro-detalles - Codigo: {codigoTipoContacto}, Error: {ex.Message}, StackTrace: {ex.StackTrace}");
            
            _loggerEventGrid.Warning(
                "Error al obtener GUID de tipo de contacto desde maestro-detalles",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
    }
}
