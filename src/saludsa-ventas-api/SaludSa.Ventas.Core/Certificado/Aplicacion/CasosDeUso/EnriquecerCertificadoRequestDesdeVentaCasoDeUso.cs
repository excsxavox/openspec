using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Data;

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
    private readonly IVentasUnidadTrabajo _unidadTrabajo;

    public EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        IVentasUnidadTrabajo unidadTrabajo)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _unidadTrabajo = unidadTrabajo ?? throw new ArgumentNullException(nameof(unidadTrabajo));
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

        // 8. Extraer datos del método de pago usando el servicio refactorizado (desencripta el número de cuenta)
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);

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
        try
        {
            Console.WriteLine($"[DEBUG] ========== INICIO EnriquecerDesdeVentaConRegistroAsync ==========");
            Console.WriteLine($"[DEBUG] IdVentas: {request.IdVentas}, IdUsuario: {idUsuario?.ToString() ?? "null"}, IdCompaniaDelToken: {idCompaniaDelToken?.ToString() ?? "null"}");
            
            // 1. Obtener la venta usando el servicio refactorizado
            Console.WriteLine($"[DEBUG] Paso 1: Obteniendo venta...");
            var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);
            Console.WriteLine($"[DEBUG] Venta obtenida - IdVentas: {venta.IdVentas}, IdCompania: {venta.IdCompania}");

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
            Console.WriteLine($"[DEBUG] Es BIENES - Obteniendo datos de bienes...");
            try
            {
                var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
                Console.WriteLine($"[DEBUG] DatosBienes obtenidos - AseguradoNombresCompletos: {datosBienes.AseguradoNombresCompletos ?? "null"}, SolicitanteDireccion: {datosBienes.SolicitanteDireccion ?? "null"}");
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                Console.WriteLine($"[DEBUG] DatosContratante obtenidos - NombresCompletos: {datosContratante?.NombresCompletos ?? "null"}");
                aseguradoNombresCompletos = datosBienes.AseguradoNombresCompletos;
                aseguradoEmail = datosBienes.AseguradoEmail;
                aseguradoTelefono = datosBienes.AseguradoTelefono;
                aseguradoCiudad = datosBienes.AseguradoCiudad;
                solicitanteDireccion = datosBienes.SolicitanteDireccion;
                solicitanteEmail = datosBienes.SolicitanteEmail;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] ERROR al obtener datos de bienes: {ex.GetType().Name} - {ex.Message}");
                Console.WriteLine($"[DEBUG] StackTrace: {ex.StackTrace}");
                // Continuar sin datos de bienes para no bloquear la generación del certificado
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            }
        }

        // 4-9. Obtener todos los datos necesarios para el registro
        Console.WriteLine($"[DEBUG] Obteniendo datos para registro...");
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);
        Console.WriteLine($"[DEBUG] DatosRegistro obtenidos");

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        Console.WriteLine($"[DEBUG] Registrando en Affinity - EsPersona: {esPersona}");
        (string? numeroCertificado, long? idContratoAffinity) = await _registroAffinityServicio.RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);
        Console.WriteLine($"[DEBUG] Registro en Affinity completado - NumeroCertificado: {numeroCertificado ?? "null"}, IdContratoAffinity: {idContratoAffinity?.ToString() ?? "null"}");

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
        
            Console.WriteLine($"[DEBUG] Construyendo request enriquecido...");
            var requestEnriquecido = _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
            Console.WriteLine($"[DEBUG] Request enriquecido construido - NumeroCertificado: {requestEnriquecido.NumeroCertificado ?? "null"}, NumeroPoliza: {requestEnriquecido.NumeroPoliza ?? "null"}, NombresCompletos: {requestEnriquecido.NombresCompletos ?? "null"}, AseguradoNombresCompletos: {requestEnriquecido.AseguradoNombresCompletos ?? "null"}, SolicitanteDireccion: {requestEnriquecido.SolicitanteDireccion ?? "null"}, SolicitanteEmail: {requestEnriquecido.SolicitanteEmail ?? "null"}");
            Console.WriteLine($"[DEBUG] ========== FIN EnriquecerDesdeVentaConRegistroAsync - EXITOSO ==========");
            
            return requestEnriquecido;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] ========== ERROR en EnriquecerDesdeVentaConRegistroAsync ==========");
            Console.WriteLine($"[DEBUG] Tipo: {ex.GetType().Name}");
            Console.WriteLine($"[DEBUG] Mensaje: {ex.Message}");
            Console.WriteLine($"[DEBUG] StackTrace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[DEBUG] InnerException - Tipo: {ex.InnerException.GetType().Name}, Mensaje: {ex.InnerException.Message}");
            }
            throw;
        }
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
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);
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
    /// Obtiene el GUID del tipo de contacto desde la base de datos directamente.
    /// Consulta directamente las tablas Catalogos y CatalogoDetalles sin usar gRPC.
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
            Console.WriteLine($"[DEBUG] ObtenerGuidTipoContactoDesdeCatalogoAsync - CodigoTipoContacto: {codigoTipoContacto}");
            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            
            // Consultar directamente desde la base de datos usando SQL raw
            // Buscar el detalle del catálogo TIPO_CONTACTO que coincida con el código
            var codigoParam = codigoNormalizado;
            var codigoSinGuion = codigoNormalizado.Replace("_", "");
            var codigoLike = $"%{codigoNormalizado}%";
            Console.WriteLine($"[DEBUG] Parámetros normalizados - codigoParam: {codigoParam}, codigoSinGuion: {codigoSinGuion}");

            // Usar FormattableString para parámetros seguros (previene SQL injection)
            FormattableString sql = $@"
                SELECT TOP 1 cd.IdCatalogoDetalles
                FROM Catalogos.Catalogos c
                INNER JOIN Catalogos.CatalogoDetalles cd ON c.IdCatalogos = cd.IdCatalogos
                WHERE c.Codigo = 'TIPO_CONTACTO'
                    AND c.Activo = 1
                    AND cd.Activo = 1
                    AND (
                        cd.Codigo = {codigoParam}
                        OR REPLACE(cd.Codigo, '_', '') = {codigoSinGuion}
                        OR cd.Valor = {codigoParam}
                        OR cd.Valor LIKE {codigoLike}
                    )
                ORDER BY cd.Orden";

            // Ejecutar consulta SQL directa usando ADO.NET directo (más compatible)
            Console.WriteLine($"[DEBUG] Ejecutando consulta SQL directa...");
            Guid guid = Guid.Empty;
            var connection = _unidadTrabajo.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            Console.WriteLine($"[DEBUG] Estado de conexión: {connection.State}, wasOpen: {wasOpen}");
            if (!wasOpen)
            {
                await connection.OpenAsync(cancellationToken);
            }
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql.Format;
                Console.WriteLine($"[DEBUG] SQL a ejecutar: {sql.Format}");
                var result = await command.ExecuteScalarAsync(cancellationToken);
                Console.WriteLine($"[DEBUG] Resultado de ExecuteScalar: {result?.ToString() ?? "null"}");
                if (result != null && result != DBNull.Value)
                {
                    guid = (Guid)result;
                    Console.WriteLine($"[DEBUG] GUID encontrado: {guid}");
                }
            }
            catch (Exception sqlEx)
            {
                Console.WriteLine($"[DEBUG] ERROR en consulta SQL: {sqlEx.GetType().Name} - {sqlEx.Message}");
                Console.WriteLine($"[DEBUG] StackTrace SQL: {sqlEx.StackTrace}");
                throw;
            }
            finally
            {
                if (!wasOpen)
                {
                    await connection.CloseAsync();
                }
            }

            if (guid != Guid.Empty)
            {
                _loggerEventGrid.Info(
                    "GUID de tipo de contacto encontrado en base de datos",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingCodigoTipoContacto, codigoTipoContacto },
                        { "GuidEncontrado", guid.ToString() }
                    });
                return guid;
            }

            _loggerEventGrid.Warning(
                "No se encontró tipo de contacto en base de datos",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener GUID de tipo de contacto desde base de datos",
                new Dictionary<string, string>
                {
                    { "CodigoTipoContacto", codigoTipoContacto },
                    { ClaveLoggingMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Clase temporal para mapear el resultado del GUID desde SQL
    /// </summary>
    private class GuidResult
    {
        public Guid IdCatalogoDetalles { get; set; }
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
