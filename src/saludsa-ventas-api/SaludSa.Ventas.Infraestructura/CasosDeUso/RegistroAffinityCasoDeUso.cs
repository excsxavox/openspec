using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using ClavesJsonCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesJson;
using ClavesLoggingCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesLogging;
using ClavesLoggingInfraestructura = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para registrar en Affinity (personas o bienes)
/// Este caso de uso orquesta la preparación de datos y el registro en el sistema Affinity
/// </summary>
public class RegistroAffinityCasoDeUso : IRegistroAffinityServicio
{
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IPreparacionDatosUbicacionServicio _preparacionDatosUbicacionServicio;
    private readonly IPreparacionDatosContactoServicio _preparacionDatosContactoServicio;
    private readonly IPreparacionDatosMetodoPagoServicio _preparacionDatosMetodoPagoServicio;
    private readonly IPreparacionDatosFacturacionServicio _preparacionDatosFacturacionServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly IObtencionDatosPlanServicio _obtencionDatosPlanServicio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtencionMetodosPagoServicio _obtencionMetodosPagoServicio;
    private readonly IObtencionDatosClienteServicio _obtencionDatosClienteServicio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IDbContextFactory<VentasDbContext> _dbContextFactory;

    public RegistroAffinityCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        IContactoRepositorio contactoRepositorio,
        ILoggerPort loggerEventGrid,
        ICatalogosGrpcClient catalogosGrpcClient,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IPreparacionDatosUbicacionServicio preparacionDatosUbicacionServicio,
        IPreparacionDatosContactoServicio preparacionDatosContactoServicio,
        IPreparacionDatosMetodoPagoServicio preparacionDatosMetodoPagoServicio,
        IPreparacionDatosFacturacionServicio preparacionDatosFacturacionServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        IObtencionDatosPlanServicio obtencionDatosPlanServicio,
        IServicioUsuarios servicioUsuarios,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        IObtencionDatosClienteServicio obtencionDatosClienteServicio,
        IClienteRepositorio clienteRepositorio,
        IDbContextFactory<VentasDbContext> dbContextFactory)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _preparacionDatosUbicacionServicio = preparacionDatosUbicacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosUbicacionServicio));
        _preparacionDatosContactoServicio = preparacionDatosContactoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosContactoServicio));
        _preparacionDatosMetodoPagoServicio = preparacionDatosMetodoPagoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosMetodoPagoServicio));
        _preparacionDatosFacturacionServicio = preparacionDatosFacturacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosFacturacionServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _obtencionDatosPlanServicio = obtencionDatosPlanServicio ?? throw new ArgumentNullException(nameof(obtencionDatosPlanServicio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _obtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        _obtencionDatosClienteServicio = obtencionDatosClienteServicio ?? throw new ArgumentNullException(nameof(obtencionDatosClienteServicio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
    }

    public async Task<(string? numeroCertificado, long? idContratoAffinity)> RegistrarEnAffinitySegunTipoAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        CancellationToken cancellationToken = default)
    {
        if (esPersona)
        {
            return await RegistrarPersonaEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
        }
        else
        {
            return await RegistrarBienesEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
        }
    }

    public async Task<(string? NumeroCertificado, long? VentaId)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                clienteTitular, cancellationToken);
            
            // Obtener IDs de Affinity directamente desde los GUIDs (igual que en bienes)
            Guid? idProvincia = null;
            Guid? idCiudad = null;
            if (Guid.TryParse(intervinienteTitular.IdCatProvincia, out var guidProvincia))
            {
                idProvincia = guidProvincia;
            }
            if (Guid.TryParse(intervinienteTitular.IdCatCiudad, out var guidCiudad))
            {
                idCiudad = guidCiudad;
            }
            
            // Calcular idTipoCliente temprano para determinar si necesitamos datos del contratante
            var idTipoCliente = venta.IdClienteTipoContratante == venta.IdClienteTipoTitular 
                ? ValoresAdicionales.IdTipoClienteMismoContratanteTitular 
                : ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
            
            // Convertir género desde GUID o código (necesario para determinar si es GUID)
            var codigoGenero = PrepararDatosGenero(clienteTitular);
            var esGeneroGuid = Guid.TryParse(codigoGenero, out var guidGenero);
            
            // OPTIMIZACIÓN: Paralelizar consultas independientes de provincia, ciudad y género
            if (!idProvincia.HasValue)
            {
                throw new InvalidOperationException(
                    $"El IdCatProvincia del titular no es un GUID válido: 'null'. " +
                    "Se espera un GUID para buscar en CatalogoDetalles.");
            }
            
            if (!idCiudad.HasValue)
            {
                throw new InvalidOperationException(
                    $"El IdCatCiudad del titular no es un GUID válido: 'null'. " +
                    "Se espera un GUID para buscar en CatalogoDetalles.");
            }
            
            var provinciaTask = _conversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(
                idProvincia.Value, cancellationToken);
            var ciudadTask = _conversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(
                idCiudad.Value, cancellationToken);
            
            var generoTask = esGeneroGuid
                ? _conversionCodigosAffinityServicio.ObtenerIdAffinityGeneroDesdeGuidAsync(
                    guidGenero, cancellationToken)
                : _conversionCodigosAffinityServicio.ConvertirCodigoGeneroAIdAffinityAsync(
                    codigoGenero, cancellationToken);
            
            // OPTIMIZACIÓN: Ejecutar consultas de ubicación y género en paralelo
            await Task.WhenAll(provinciaTask, ciudadTask, generoTask);
            
            var provinciaIdAffinityNullable = await provinciaTask;
            var ciudadIdAffinityNullable = await ciudadTask;
            var generoIdAffinityNullable = await generoTask;
            
            if (!provinciaIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la provincia del titular. " +
                    $"IdCatProvincia: {idProvincia.Value}. " +
                    $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            
            if (!ciudadIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la ciudad del titular. " +
                    $"IdCatCiudad: {idCiudad.Value}. " +
                    $"Verifique que el catálogo 'CIUDADES' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            
            if (!generoIdAffinityNullable.HasValue)
            {
                var mensajeGenero = esGeneroGuid
                    ? $"No se pudo obtener ID de Affinity para el género del titular. IdCatGenero: {guidGenero}. Verifique que el catálogo 'GENEROS' tenga un registro con este GUID y que tenga CodigoAffinity configurado."
                    : $"No se pudo convertir el código de género '{codigoGenero}' a ID de Affinity. El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.";
                throw new InvalidOperationException(mensajeGenero);
            }
            
            var provinciaIdAffinity = provinciaIdAffinityNullable.Value;
            var ciudadIdAffinity = ciudadIdAffinityNullable.Value;
            var generoIdAffinity = generoIdAffinityNullable.Value;
            
            // NOTA: Las consultas deben ejecutarse secuencialmente porque los servicios usan repositorios que comparten la misma instancia de DbContext
            // Entity Framework no permite operaciones concurrentes en la misma instancia de DbContext
            var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
            var (telefono, tipoTelefonoAcronimo, email) = await _preparacionDatosContactoServicio.PrepararDatosContactoAsync(
                intervinienteTitular, intervinienteFacturacion, venta.IdClienteTipoTitular, cancellationToken);
            var (_, numeroCuentaFinal, tipoCuentaIdAffinity) = await _preparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoAsync(
                metodoPagoActivo, cancellationToken);
            
            // Procesar datos del contratante si idTipoCliente es diferente
            DatosCliente? datosContratante = null;
            Interviniente? intervinienteContratante = null;
            int? generoIdContratante = null;
            DatosUbicacionAffinity? datosUbicacionContratante = null;
            DatosContactoAffinity? datosContactoContratante = null;
            
            if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
            {
                var datosContratantePreparados = await PrepararDatosContratanteParaHolderAsync(
                    venta.IdClienteTipoContratante, intervinienteFacturacion, cancellationToken);
                if (datosContratantePreparados != null)
                {
                    datosContratante = datosContratantePreparados.Value.DatosCliente;
                    intervinienteContratante = datosContratantePreparados.Value.Interviniente;
                    generoIdContratante = datosContratantePreparados.Value.GeneroId;
                    datosUbicacionContratante = datosContratantePreparados.Value.DatosUbicacion;
                    datosContactoContratante = datosContratantePreparados.Value.DatosContacto;
                }
            }
            
            ValidarDatosRequeridosPersona(datosTitular);
            
            var datosUbicacion = new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity);
            var datosContacto = new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email);
            var datosMetodoPago = new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuentaFinal);
            var datosVendedorZona = new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity);
            
            // Obtener idTipoPago desde el método de pago
            var (idTipoPago, _, _, _) = _obtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
            
            // Obtener idSponsor y detail_plan_id del catálogo de Affinity (secuencial porque detailPlan depende de idSponsor)
            var (idSponsor, encontradoSponsor) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(venta.IdCompania, cancellationToken);
            
            if (!encontradoSponsor || !idSponsor.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {venta.IdCompania}. " +
                    "No se puede obtener el detail_plan_id del catálogo de Affinity sin el idSponsor.");
            }

            var detailPlanIdAffinityNullable = await _obtencionDatosPlanServicio.ObtenerDetailPlanIdDesdeCatalogoAsync(
                idSponsor.Value, venta.IdGrupoProducto, venta.IdPlan, cancellationToken);

            if (!detailPlanIdAffinityNullable.HasValue)
            {
                var mensajeError = $"No se pudo obtener el detail_plan_id del catálogo de Affinity para el plan {venta.IdPlan} " +
                    $"del grupo de producto {venta.IdGrupoProducto} con idSponsor {idSponsor.Value}. " +
                    "El campo detail_plan_id es requerido para registrar la persona en Affinity. " +
                    $"Verifique en la consola los logs detallados de la respuesta gRPC de planes-con-precios para diagnosticar el problema.";
                
                _loggerEventGrid.Error(
                    mensajeError,
                    null,
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                        { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() },
                        { ClavesLoggingInfraestructura.IdSponsor, idSponsor.Value.ToString() },
                        { ClavesLoggingInfraestructura.IdGrupoProducto, venta.IdGrupoProducto.ToString() }
                    });
                
                throw new InvalidOperationException(mensajeError);
            }

            var detailPlanIdAffinity = detailPlanIdAffinityNullable.Value;
            
            // OPTIMIZACIÓN: Paralelizar obtención de códigos de identificación para titular y contratante
            var codigoIdentificacionTitularTask = ObtenerCodigoIdentificacionConFallbackAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            Task<string?>? codigoIdentificacionContratanteTask = null;
            
            if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes && datosContratante != null)
            {
                codigoIdentificacionContratanteTask = ObtenerCodigoIdentificacionConFallbackAsync(
                    datosContratante.TipoIdentificacion, cancellationToken);
            }
            
            var tareasCodigosIdentificacion = codigoIdentificacionContratanteTask != null
                ? new List<Task<string?>> { codigoIdentificacionTitularTask, codigoIdentificacionContratanteTask }
                : new List<Task<string?>> { codigoIdentificacionTitularTask };
            
            await Task.WhenAll(tareasCodigosIdentificacion);
            
            var codigoIdentificacionTitular = await codigoIdentificacionTitularTask;
            var codigoIdentificacionContratante = codigoIdentificacionContratanteTask != null 
                ? await codigoIdentificacionContratanteTask 
                : null;
            
            var datosRequest = new DatosRequestRegistrarPersona(
                datosTitular, generoIdAffinity, datosUbicacion, datosVendedorZona,
                intervinienteTitular, datosContacto, venta.IdPlan, datosMetodoPago, detailPlanIdAffinity,
                idTipoPago, idTipoCliente,
                datosContratante, intervinienteContratante, generoIdContratante,
                datosUbicacionContratante, datosContactoContratante,
                codigoIdentificacionTitular, codigoIdentificacionContratante);
            var registrarPersonaRequest = _construccionRequestServicio.ConstruirRequestRegistrarPersona(datosRequest);
            
            var (numeroCertificado, ventaId) = await EnviarRegistroPersonaAsync(
                registrarPersonaRequest, cancellationToken);
            
            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    public async Task<(string? NumeroCertificado, long? ContratoId)> RegistrarBienesEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                clienteTitular, cancellationToken);
            var inmueble = await ObtenerInmuebleDeVentaAsync(venta.IdVentas, cancellationToken);
            
            // Obtener IDs de Affinity directamente desde los GUIDs del inmueble usando CodigoAffinity
            Guid? idProvincia = null;
            Guid? idCiudad = null;
            if (Guid.TryParse(inmueble.IdCatProvincia, out var guidProvincia))
            {
                idProvincia = guidProvincia;
            }
            if (Guid.TryParse(inmueble.IdCatCiudad, out var guidCiudad))
            {
                idCiudad = guidCiudad;
            }
            
            // NOTA: Las consultas que usan repositorios deben ejecutarse secuencialmente porque comparten la misma instancia de DbContext
            // Entity Framework no permite operaciones concurrentes en la misma instancia de DbContext
            // Las consultas a servicios externos (gRPC) pueden ejecutarse en paralelo si no usan DbContext
            var ubicacionTask = _preparacionDatosUbicacionServicio.ObtenerIdsAffinityDesdeInmuebleAsync(
                idProvincia, idCiudad, cancellationToken);
            var vendedorTask = ObtenerVendedorIdAffinityConFallbackAsync();
            var metodoPagoTask = _preparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoParaBienesAsync(
                metodoPagoActivo, cancellationToken);
            var codigoIdentificacionTask = ObtenerCodigoIdentificacionConFallbackAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            
            // Ejecutar consultas a servicios externos en paralelo (no usan DbContext)
            await Task.WhenAll(ubicacionTask, vendedorTask, metodoPagoTask, codigoIdentificacionTask);
            
            var (provinciaIdAffinity, ciudadIdAffinity) = await ubicacionTask;
            var vendedorIdAffinity = await vendedorTask;
            var (_, numeroCuenta, tipoCuentaIdAffinity) = await metodoPagoTask;
            var codigoIdentificacion = await codigoIdentificacionTask;
            
            // Ejecutar consultas que usan repositorios secuencialmente (comparten DbContext)
            var email = await ObtenerEmailConFallbackAsync(
                intervinienteTitular, intervinienteFacturacion, venta.IdClienteTipoTitular, cancellationToken);
            var datosFacturacion = intervinienteFacturacion != null
                ? await _preparacionDatosFacturacionServicio.PrepararDatosFacturacionAsync(intervinienteFacturacion, cancellationToken)
                : null;
            
            var (telefono, tipoTelefonoId) = ObtenerDatosTelefonoParaBienes(intervinienteTitular);
            var direccion = ConstruirDireccionDesdeInmueble(inmueble);
            var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
            var tieneCoberturaContenido = true; // Por defecto, los bienes tienen cobertura de contenido

            // Obtener idSponsor y detail_plan_id del catálogo de Affinity (secuencial porque detailPlan depende de idSponsor)
            var (idSponsor, encontradoSponsor) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(venta.IdCompania, cancellationToken);
            
            if (!encontradoSponsor || !idSponsor.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {venta.IdCompania}. " +
                    "No se puede obtener el detail_plan_id del catálogo de Affinity sin el idSponsor.");
            }

            var detailPlanIdAffinityNullable = await _obtencionDatosPlanServicio.ObtenerDetailPlanIdDesdeCatalogoAsync(
                idSponsor.Value, venta.IdGrupoProducto, venta.IdPlan, cancellationToken);

            if (!detailPlanIdAffinityNullable.HasValue)
            {
                var mensajeError = $"No se pudo obtener el detail_plan_id del catálogo de Affinity para el plan {venta.IdPlan} " +
                    $"del grupo de producto {venta.IdGrupoProducto} con idSponsor {idSponsor.Value}. " +
                    "El campo detail_plan_id es requerido para registrar la propiedad en Affinity. " +
                    $"Verifique en la consola los logs detallados de la respuesta gRPC de planes-con-precios para diagnosticar el problema.";
                
                _loggerEventGrid.Error(
                    mensajeError,
                    null,
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                        { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() },
                        { ClavesLoggingInfraestructura.IdSponsor, idSponsor.Value.ToString() },
                        { ClavesLoggingInfraestructura.IdGrupoProducto, venta.IdGrupoProducto.ToString() }
                    });
                
                throw new InvalidOperationException(mensajeError);
            }

            var detailPlanIdAffinity = detailPlanIdAffinityNullable.Value;

            var datosRequest = new DatosRequestRegistrarPropiedad(
                datosTitular, venta, provinciaIdAffinity, ciudadIdAffinity, vendedorIdAffinity,
                tipoCuentaIdAffinity, tieneCoberturaContenido, tieneCoberturaEstructura,
                estructuraId, nombreNegocio, direccion, email, telefono, tipoTelefonoId,
                inmueble, codigoIdentificacion, detailPlanIdAffinity, datosFacturacion, numeroCuenta);
            var registrarPropiedadRequest = _construccionRequestServicio.ConstruirRequestRegistrarPropiedad(datosRequest);

            return await EnviarRegistroPropiedadAsync(
                registrarPropiedadRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }


    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        ClienteEntity? clienteTitular,
        CancellationToken cancellationToken)
    {
        return await ObtenerIntervinienteTitularAsyncConRepositorio(clienteTitular, _intervinienteRepositorio, cancellationToken);
    }

    private static async Task<Interviniente> ObtenerIntervinienteTitularAsyncConRepositorio(
        ClienteEntity? clienteTitular,
        IIntervinienteRepositorio intervinienteRepositorio,
        CancellationToken cancellationToken)
    {
        // Siempre obtener el interviniente del cliente titular para business_name (RazonSocial)
        if (clienteTitular == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        var interviniente = await intervinienteRepositorio.ObtenerPorIdAsync(
            clienteTitular.IdIntervinientes, cancellationToken);
        
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        return interviniente;
    }

    private static string PrepararDatosGenero(ClienteEntity? clienteTitular)
    {
        var codigoGeneroOriginal = clienteTitular?.IdCatGenero;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity desde CatalogoDetalles
        if (!string.IsNullOrWhiteSpace(codigoGeneroOriginal) &&
            Guid.TryParse(codigoGeneroOriginal, out _))
        {
            return codigoGeneroOriginal; // Retornar GUID para que se maneje en ConvertirCodigosAIdsAffinityAsync
        }
        
        // Si no es GUID, normalizar normalmente
        return NormalizarCodigoGenero(codigoGeneroOriginal);
    }

    private static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            throw new InvalidOperationException(
                $"No se puede normalizar código de género: el valor está vacío o es null. " +
                $"IdCatGenero debe tener un valor válido (M, F, MASCULINO, FEMENINO, o GUID). " +
                $"NO se puede usar 'MASCULINO' como fallback.");
        }

        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

        // Si es un GUID, NO debería llegar aquí - lanzar excepción
        if (Guid.TryParse(codigoNormalizado, out var guidGenero))
        {
            throw new InvalidOperationException(
                $"NormalizarCodigoGenero NO debe recibir un GUID. " +
                $"GUID recibido: {guidGenero}. " +
                $"El GUID debe manejarse directamente usando ObtenerIdAffinityGeneroDesdeGuidAsync. " +
                $"Verifique que PrepararDatosGenero detecte GUIDs correctamente.");
        }

        // Si es un código de una letra, convertir a nombre completo
        if (codigoNormalizado == "M")
        {
            return ValoresGenero.Masculino;
        }
        
        if (codigoNormalizado == "F")
        {
            return "FEMENINO";
        }

        // Si ya viene como "MASCULINO" o "FEMENINO", retornar tal cual
        if (codigoNormalizado == ValoresGenero.Masculino || codigoNormalizado == ValoresGenero.Femenino)
        {
            return codigoNormalizado;
        }

        // Si no coincide con ningún patrón conocido, lanzar excepción
        throw new InvalidOperationException(
            $"No se puede normalizar código de género: '{idCatGenero}' no es un código válido. " +
            $"Valores esperados: 'M', 'F', 'MASCULINO', 'FEMENINO', o un GUID válido. " +
            $"NO se puede usar 'MASCULINO' como fallback.");
    }

    private static async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync()
    {
        var vendedorIdNullable = await ObtenerIdAffinityVendedorAsync();
        var vendedorId = vendedorIdNullable ?? ObtenerVendedorIdConFallback();

        var zonificacionId = await ObtenerIdAffinityZonaAsync();
        return (vendedorId, zonificacionId);
    }

    private static Task<int?> ObtenerIdAffinityVendedorAsync()
    {
        return Task.FromResult<int?>(null);
    }

    private static Task<int?> ObtenerIdAffinityZonaAsync()
    {
        return Task.FromResult<int?>(null);
    }

    private static int ObtenerVendedorIdConFallback()
    {
        return ValoresAdicionales.VendedorIdAffinityFallback;
    }

    private static void ValidarDatosRequeridosPersona(DatosCliente datosTitular)
    {
        if (!datosTitular.FechaNacimiento.HasValue)
        {
            throw new InvalidOperationException("No se puede registrar persona: la fecha de nacimiento es requerida");
        }
    }

    private async Task<(string? numeroCertificado, long? ventaId)> EnviarRegistroPersonaAsync(
        object registrarPersonaRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            var jsonBody = JsonSerializer.Serialize(registrarPersonaRequest);
            
            var respuestaGrpc = await _catalogosGrpcClient.RegistrarPersonaAsync(jsonBody, cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar persona en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);

            string? numeroCertificado = null;
            long? ventaId = null;

            // Buscar número de certificado en diferentes formatos (Affinity devuelve certificate_number)
            if (respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificadoIngles, out var certElement) ||
                respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificado, out certElement) ||
                respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificadoSnakeCase, out certElement))
            {
                numeroCertificado = certElement.GetString();
            }

            if (respuesta.TryGetProperty(ClavesJsonCore.VentaId, out var ventaIdElement) &&
                ventaIdElement.ValueKind == JsonValueKind.Number)
            {
                ventaId = ventaIdElement.GetInt64();
            }

            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity mediante gRPC",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    private async Task<Inmueble> ObtenerInmuebleDeVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var inmuebles = await _inmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas, cancellationToken);
        
        if (inmuebles == null || inmuebles.Count == 0)
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: no se encontraron inmuebles para la venta {idVentas}. " +
                $"Los datos de dirección del bien deben venir de la tabla Ventas.Inmuebles.");
        }

        return inmuebles.FirstOrDefault(i => i.Activo) ?? inmuebles[0];
    }

    private static async Task<int> ObtenerVendedorIdAffinityConFallbackAsync()
    {
        var vendedorIdAffinityNullable = await ObtenerIdAffinityVendedorAsync();
        
        if (!vendedorIdAffinityNullable.HasValue)
        {
            return ValoresAdicionales.VendedorIdAffinityFallback;
        }

        return vendedorIdAffinityNullable.Value;
    }

    private static (string telefono, int tipoTelefonoId) ObtenerDatosTelefonoParaBienes(Interviniente intervinienteTitular)
    {
        var (telefono, _, tipoTelefonoId) = ObtenerDatosTelefono(intervinienteTitular);
        return (telefono, tipoTelefonoId);
    }

    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono fijo
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }

    private async Task<string> ObtenerEmailConFallbackAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        CancellationToken cancellationToken)
    {
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await ObtenerEmailDesdeContactosAsync(idClienteTipoTitular, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {idClienteTipoTitular}");
        }

        return email;
    }

    private async Task<string?> ObtenerEmailDesdeContactosAsync(
        Guid idClientes,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtros = new ConsultarContactosFiltros();
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                idClientes,
                filtros,
                cancellationToken);

            // Buscar el primer contacto activo con email válido
            return contactos
                .FirstOrDefault(c => c.Activo && !string.IsNullOrWhiteSpace(c.Correo))?.Correo;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener email desde Contactos",
                ex,
                new Dictionary<string, string> { { ClavesLoggingInfraestructura.IdClientes, idClientes.ToString() } });
            return null;
        }
    }

    /// <summary>
    /// Prepara los datos del contratante para construir el objeto holder cuando idTipoCliente = 2
    /// Reutiliza la misma lógica que se usa para preparar datos de facturación en bienes
    /// </summary>
    private async Task<(DatosCliente DatosCliente, Interviniente Interviniente, int GeneroId, DatosUbicacionAffinity DatosUbicacion, DatosContactoAffinity DatosContacto)?> PrepararDatosContratanteParaHolderAsync(
        Guid idClienteContratante,
        Interviniente? intervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        try
        {
            // OPTIMIZACIÓN: Usar instancias separadas de DbContext para paralelizar consultas independientes
            await using var contexto1 = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await using var contexto2 = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            
            // Crear repositorios temporales con contextos separados para paralelización
            var clienteRepositorio1 = new ClienteRepositorio(contexto1, _loggerEventGrid);
            var intervinienteRepositorio2 = new IntervinienteRepositorio(contexto2, _loggerEventGrid);
            
            // Paralelizar consultas independientes usando instancias separadas de DbContext
            var clienteContratanteTask = clienteRepositorio1.ObtenerPorIdAsync(idClienteContratante, cancellationToken);
            var datosContratanteTask = _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(idClienteContratante, cancellationToken);
            
            await Task.WhenAll(clienteContratanteTask, datosContratanteTask);
            
            var clienteContratante = await clienteContratanteTask;
            if (clienteContratante == null)
            {
                return null;
            }

            var datosContratante = await datosContratanteTask;
            var intervinienteContratante = await ObtenerIntervinienteTitularAsyncConRepositorio(clienteContratante, intervinienteRepositorio2, cancellationToken);
            
            // Preparar datos de ubicación (reutilizando la misma lógica que para el titular)
            if (!Guid.TryParse(intervinienteContratante.IdCatProvincia, out var guidProvinciaContratante))
            {
                throw new InvalidOperationException(
                    $"El IdCatProvincia del contratante no es un GUID válido: 'null'. " +
                    "Se espera un GUID para buscar en CatalogoDetalles.");
            }
            
            if (!Guid.TryParse(intervinienteContratante.IdCatCiudad, out var guidCiudadContratante))
            {
                throw new InvalidOperationException(
                    $"El IdCatCiudad del contratante no es un GUID válido: 'null'. " +
                    "Se espera un GUID para buscar en CatalogoDetalles.");
            }
            
            // Convertir género desde GUID o código (necesario para determinar si es GUID)
            var codigoGeneroContratante = PrepararDatosGenero(clienteContratante);
            var esGeneroGuidContratante = Guid.TryParse(codigoGeneroContratante, out var guidGeneroContratante);
            
            // OPTIMIZACIÓN: Paralelizar consultas de provincia, ciudad y género
            var provinciaTaskContratante = _conversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(
                guidProvinciaContratante, cancellationToken);
            var ciudadTaskContratante = _conversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(
                guidCiudadContratante, cancellationToken);
            
            var generoTaskContratante = esGeneroGuidContratante
                ? _conversionCodigosAffinityServicio.ObtenerIdAffinityGeneroDesdeGuidAsync(
                    guidGeneroContratante, cancellationToken)
                : _conversionCodigosAffinityServicio.ConvertirCodigoGeneroAIdAffinityAsync(
                    codigoGeneroContratante, cancellationToken);
            
            // OPTIMIZACIÓN: Ejecutar consultas de ubicación y género en paralelo
            await Task.WhenAll(provinciaTaskContratante, ciudadTaskContratante, generoTaskContratante);
            
            var provinciaIdAffinityNullableContratante = await provinciaTaskContratante;
            var ciudadIdAffinityNullableContratante = await ciudadTaskContratante;
            var generoIdAffinityNullableContratante = await generoTaskContratante;
            
            if (!provinciaIdAffinityNullableContratante.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la provincia del contratante. " +
                    $"IdCatProvincia: {guidProvinciaContratante}. " +
                    $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            
            if (!ciudadIdAffinityNullableContratante.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la ciudad del contratante. " +
                    $"IdCatCiudad: {guidCiudadContratante}. " +
                    $"Verifique que el catálogo 'CIUDADES' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            
            if (!generoIdAffinityNullableContratante.HasValue)
            {
                var mensajeGeneroContratante = esGeneroGuidContratante
                    ? $"No se pudo obtener ID de Affinity para el género del contratante. IdCatGenero: {guidGeneroContratante}. Verifique que el catálogo 'GENEROS' tenga un registro con este GUID y que tenga CodigoAffinity configurado."
                    : $"No se pudo convertir el código de género '{codigoGeneroContratante}' a ID de Affinity para el contratante. El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.";
                throw new InvalidOperationException(mensajeGeneroContratante);
            }
            
            var provinciaIdAffinityContratante = provinciaIdAffinityNullableContratante.Value;
            var ciudadIdAffinityContratante = ciudadIdAffinityNullableContratante.Value;
            var generoIdAffinityContratante = generoIdAffinityNullableContratante.Value;
            
            // Preparar datos de contacto (reutilizando servicio existente)
            var (telefonoContratante, tipoTelefonoAcronimoContratante, emailContratante) = await _preparacionDatosContactoServicio.PrepararDatosContactoAsync(
                intervinienteContratante, intervinienteFacturacion, idClienteContratante, cancellationToken);
            
            return (
                datosContratante,
                intervinienteContratante,
                generoIdAffinityContratante,
                new DatosUbicacionAffinity(provinciaIdAffinityContratante, ciudadIdAffinityContratante),
                new DatosContactoAffinity(telefonoContratante, tipoTelefonoAcronimoContratante, emailContratante)
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al preparar datos del contratante para holder",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfraestructura.IdClientes, idClienteContratante.ToString() }
                });
            return null;
        }
    }

    private static string ConstruirDireccionDesdeInmueble(Inmueble inmueble)
    {
        var partesDireccion = new List<string>();

        // Calle Principal
        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
        {
            partesDireccion.Add(inmueble.CallePrincipal.Trim());
        }

        // Calle Secundaria (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
        {
            partesDireccion.Add(inmueble.CalleSecundaria.Trim());
        }

        // Sector
        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
        {
            partesDireccion.Add(inmueble.Sector.Trim());
        }

        // Nombre Conjunto (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partesDireccion.Add(inmueble.NombreConjunto.Trim());
        }

        // Número Manzana (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partesDireccion.Add($"Mzna. {inmueble.NumeroManzana.Trim()}");
        }

        // Número Casa
        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
        {
            partesDireccion.Add($"Casa {inmueble.NumeroCasa.Trim()}");
        }

        // Si no hay ninguna parte, usar dirección por defecto
        if (partesDireccion.Count == 0)
        {
            return "Dirección no especificada"; // Hardcodeado: dirección por defecto cuando no hay datos
        }

        return string.Join(", ", partesDireccion);
    }

    private static (bool tieneCoberturaEstructura, int? estructuraId, string? nombreNegocio) DeterminarCoberturasYBienes(
        Inmueble inmueble,
        Interviniente intervinienteTitular)
    {
        var tieneCoberturaEstructura = !string.IsNullOrWhiteSpace(inmueble.DetalleEstructura) || 
                                      inmueble.IdCatTipoBien?.Contains("ESTRUCTURA", StringComparison.OrdinalIgnoreCase) == true ||
                                      inmueble.IdCatTipoBien?.Contains("EDIFICACION", StringComparison.OrdinalIgnoreCase) == true;
        
        var estructuraId = tieneCoberturaEstructura ? (int?)1 : null;
        var nombreNegocio = !string.IsNullOrWhiteSpace(intervinienteTitular.RazonSocial) 
            ? intervinienteTitular.RazonSocial 
            : null;

        return (tieneCoberturaEstructura, estructuraId, nombreNegocio);
    }

    private async Task<string> ObtenerCodigoIdentificacionConFallbackAsync(
        string? tipoIdentificacion,
        CancellationToken cancellationToken)
    {
        var codigoIdentificacion = ValoresAdicionales.Cedula;
        
        if (!string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            var codigoIdentificacionObtenido = await _conversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                tipoIdentificacion, cancellationToken);
            
            if (!string.IsNullOrWhiteSpace(codigoIdentificacionObtenido))
            {
                codigoIdentificacion = codigoIdentificacionObtenido;
            }
        }

        return codigoIdentificacion;
    }

    private async Task<(string? numeroCertificado, long? contratoId)> EnviarRegistroPropiedadAsync(
        object registrarPropiedadRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest);
            
            // Log para verificar que detallePlanId esté presente en el JSON
            _loggerEventGrid.Info(
                "Enviando request de registrar propiedad a catálogos",
                new Dictionary<string, string>
                {
                    { "JsonBody", jsonBody.Length > 1000 ? string.Concat(jsonBody.AsSpan(0, 1000), "...") : jsonBody }
                });
            
            var respuestaGrpc = await _catalogosGrpcClient.RegistrarPropiedadAsync(jsonBody, cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar propiedad en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);

            string? numeroCertificado = null;
            long? contratoId = null;

            // Buscar número de certificado en diferentes formatos (Affinity devuelve certificate_number)
            if (respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificadoIngles, out var certElement) ||
                respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificado, out certElement) ||
                respuesta.TryGetProperty(ClavesJsonCore.NumeroCertificadoSnakeCase, out certElement))
            {
                numeroCertificado = certElement.GetString();
            }

            if ((respuesta.TryGetProperty(ClavesJsonCore.ContratoId, out var contratoIdElement) ||
                 respuesta.TryGetProperty(ClavesJsonCore.ContratoIdSnakeCase, out contratoIdElement) ||
                 respuesta.TryGetProperty(ClavesJsonCore.ContratoIdPascalCase, out contratoIdElement)) &&
                contratoIdElement.ValueKind == JsonValueKind.Number)
            {
                contratoId = contratoIdElement.GetInt64();
            }

            return (numeroCertificado, contratoId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity mediante gRPC",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

}
