 using Grpc.Core;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using ContactoHelper = SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers.ContactoHelper;
using MaterialesEstructuraHelper = SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers.MaterialesEstructuraHelper;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using SaludSa.Ventas.Infraestructura.Servicios.Helpers;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using ClavesJsonInfraestructura = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;
using ClavesLoggingInfraestructura = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using DatosClienteCore = SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos.DatosCliente;
using DatosClienteInfraestructura = SaludSa.Ventas.Infraestructura.Servicios.Datos.DatosCliente;
using DatosRegistroAffinityCore = SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos.DatosRegistroAffinity;
using DatosRegistroAffinityInfraestructura = SaludSa.Ventas.Infraestructura.Servicios.Datos.DatosRegistroAffinity;
using DatosRequestRegistrarPersona = SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos.DatosRequestRegistrarPersona;
using DatosRequestRegistrarPropiedad = SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos.DatosRequestRegistrarPropiedad;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string CodigoCatalogoProvincias = "PROVINCIAS";
    private const string CodigoCatalogoCiudades = "CIUDADES";
    
    private static readonly JsonSerializerOptions JsonOptionsCaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
    
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly DependenciasConfiguracionAffinity _configuracionAffinity;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IObtencionDatosClienteServicio _obtencionDatosClienteServicio;
    private readonly ILoggerPort _loggerEventGrid;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        DependenciasRepositoriosVenta repositorios,
        IServicioCatalogos servicioCatalogos,
        DependenciasGrpcClientes grpcClientes,
        DependenciasConfiguracionAffinity configuracionAffinity,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IObtencionDatosClienteServicio obtencionDatosClienteServicio,
        ILoggerPort loggerEventGrid)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _configuracionAffinity = configuracionAffinity ?? throw new ArgumentNullException(nameof(configuracionAffinity));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _obtencionDatosClienteServicio = obtencionDatosClienteServicio ?? throw new ArgumentNullException(nameof(obtencionDatosClienteServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }


    /// <summary>
    /// Enriquece un GenerarCertificadoRequest desde los datos de una venta existente (sin registro en Affinity)
    /// </summary>
    /// <param name="request">Solicitud con el identificador de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Request enriquecido con los datos de la venta</returns>
    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        var venta = await ObtenerVentaAsync(request.IdVentas, cancellationToken);
        var idEmpresa = await ObtenerIdEmpresaOpcionalAsync(venta.IdCompania, cancellationToken);
        var idTipoCliente = CalcularIdTipoCliente(venta);

        var datosBase = await ObtenerDatosBaseSinRegistroAsync(venta, request.IdVentas, cancellationToken);
        var (nombrePlan, isContentCovered, isStructureCovered) = await ObtenerNombrePlanYCoberturasAsync(
            venta.IdPlan, idEmpresa, cancellationToken);

        bool esPersona = await DeterminarSiEsPersonaAsync(idEmpresa, venta, cancellationToken);

        var datosAdicionales = await ObtenerDatosAdicionalesSegunTipoPlanAsync(
            esPersona, idTipoCliente, venta, datosBase.DatosTitular, cancellationToken);

        var datosIdentificacion = ResolverIdentificacionYDatosSolicitante(
            esPersona, idTipoCliente, datosAdicionales, datosBase.DatosTitular,
            datosBase.IntervinienteFacturacion);

        var datosEmpresa = new DatosEmpresaCliente(idEmpresa, idTipoCliente);
        var datosPlan = new DatosPlanCertificado(nombrePlan, isContentCovered, isStructureCovered);

        return ConstruirRequestSinRegistro(
            venta, request, datosEmpresa, datosBase, datosIdentificacion,
            datosAdicionales, datosPlan);
    }

    /// <summary>
    /// Obtiene el idEmpresa (IdAffinity) de forma opcional; retorna null si no se puede obtener
    /// </summary>
    private async Task<int?> ObtenerIdEmpresaOpcionalAsync(
        Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var (idAffinity, encontrado, _, _) = await _grpcClientes.UsuariosGrpcClient
                .ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

            return encontrado && idAffinity.HasValue ? idAffinity.Value : null;
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound
                                   || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Error("Error gRPC al obtener idEmpresa (IdAffinity) por compañía", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene datos base de la venta: titular, interviniente de facturación, documento certificado, método de pago
    /// </summary>
    private async Task<DatosBaseSinRegistro> ObtenerDatosBaseSinRegistroAsync(
        Venta venta, Guid idVentas, CancellationToken cancellationToken)
    {
        var datosClienteCore = await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoTitular, cancellationToken);
        var datosTitular = DatosClienteMapperHelper.MapearAClienteInfraestructura(datosClienteCore);

        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(
            idVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d =>
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);

        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);

        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
            : null;

        return new DatosBaseSinRegistro(
            DatosTitular: datosTitular,
            IntervinienteFacturacion: intervinienteFacturacion,
            DocumentoCertificado: documentoCertificado,
            IdTipoPago: idTipoPago,
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            NumeroPoliza: numeroPoliza);
    }

    /// <summary>
    /// Obtiene nombre del plan y propiedades de cobertura desde el servicio de catálogos
    /// </summary>
    private async Task<(string? NombrePlan, bool? IsContentCovered, bool? IsStructureCovered)> ObtenerNombrePlanYCoberturasAsync(
        int idPlan, int? idEmpresa, CancellationToken cancellationToken)
    {
        var nombrePlan = await ObtenerNombrePlanAsync(idPlan, idEmpresa, cancellationToken);
        if (!idEmpresa.HasValue)
        {
            return (nombrePlan, null, null);
        }

        try
        {
            var planDetalle = await _servicioCatalogos.ObtenerPlanPorIdAsync(
                (long)idPlan, (long)idEmpresa.Value, cancellationToken);
            return (nombrePlan, planDetalle?.IsContentCovered, planDetalle?.IsStructureCovered);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener propiedades de cobertura del plan", ex);
            return (nombrePlan, null, null);
        }
    }

    /// <summary>
    /// Determina si el plan es de tipo persona consultando el catálogo; por defecto asume persona
    /// </summary>
    private async Task<bool> DeterminarSiEsPersonaAsync(
        int? idEmpresa, Venta venta, CancellationToken cancellationToken)
    {
        if (!idEmpresa.HasValue)
        {
            return true;
        }

        var (esPersona, _) = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa.Value, venta.IdGrupoProducto, venta.IdPlan, cancellationToken);
        return esPersona;
    }

    /// <summary>
    /// Obtiene datos adicionales del certificado según el tipo de plan (bienes o persona)
    /// </summary>
    private async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesSegunTipoPlanAsync(
        bool esPersona, long idTipoCliente, Venta venta,
        DatosClienteInfraestructura datosTitular, CancellationToken cancellationToken)
    {
        if (!esPersona)
        {
            return await ObtenerDatosAdicionalesParaBienesAsync(venta, cancellationToken);
        }

        if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            return await ObtenerDatosAdicionalesPersonaContratanteDiferenteAsync(
                venta, datosTitular, cancellationToken);
        }

        return await ObtenerDatosAdicionalesPersonaContratanteIgualAsync(
            venta, datosTitular, cancellationToken);
    }

    /// <summary>
    /// Obtiene datos adicionales cuando el plan es de bienes
    /// </summary>
    private async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesParaBienesAsync(
        Venta venta, CancellationToken cancellationToken)
    {
        var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
        return new DatosAdicionalesCertificado(
            DatosContratante: datosBienes.DatosContratante,
            AseguradoNombresCompletos: datosBienes.AseguradoNombresCompletos,
            AseguradoEmail: datosBienes.AseguradoEmail,
            AseguradoTelefono: datosBienes.AseguradoTelefono,
            AseguradoCiudad: datosBienes.AseguradoCiudad,
            SolicitanteDireccion: datosBienes.SolicitanteDireccion,
            SolicitanteEmail: datosBienes.SolicitanteEmail);
    }

    /// <summary>
    /// Obtiene datos adicionales para persona cuando contratante es diferente del titular
    /// </summary>
    private async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesPersonaContratanteDiferenteAsync(
        Venta venta, DatosClienteInfraestructura datosTitular, CancellationToken cancellationToken)
    {
        try
        {
            var datosContratanteCore = await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(
                venta.IdClienteTipoContratante, cancellationToken);

            var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                venta.IdClienteTipoContratante, cancellationToken);

            var aseguradoNombresCompletos = ObtenerNombresCompletosTitular(datosTitular)
                ?? await ObtenerNombresCompletosDesdeIntervinienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);

            var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);

            return new DatosAdicionalesCertificado(
                DatosContratante: datosContratanteCore,
                AseguradoNombresCompletos: aseguradoNombresCompletos,
                AseguradoEmail: datosContactoTitular.Email,
                AseguradoTelefono: datosContactoTitular.Telefono,
                AseguradoCiudad: datosContactoTitular.Ciudad,
                SolicitanteDireccion: solicitanteDireccion,
                SolicitanteEmail: solicitanteEmail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos del contratante para certificado de persona", ex);
            return DatosAdicionalesCertificado.Vacio;
        }
    }

    /// <summary>
    /// Obtiene datos adicionales para persona cuando contratante es igual al titular
    /// </summary>
    private async Task<DatosAdicionalesCertificado> ObtenerDatosAdicionalesPersonaContratanteIgualAsync(
        Venta venta, DatosClienteInfraestructura datosTitular, CancellationToken cancellationToken)
    {
        var datosContacto = await ObtenerDatosContactoConFallbackAsync(
            venta.IdClienteTipoTitular, cancellationToken);

        return new DatosAdicionalesCertificado(
            DatosContratante: null,
            AseguradoNombresCompletos: !string.IsNullOrWhiteSpace(datosTitular.NombresCompletos)
                ? datosTitular.NombresCompletos : null,
            AseguradoEmail: datosContacto.Email,
            AseguradoTelefono: datosContacto.Telefono,
            AseguradoCiudad: datosContacto.Ciudad,
            SolicitanteDireccion: null,
            SolicitanteEmail: null);
    }

    /// <summary>
    /// Obtiene datos de contacto del interviniente con manejo seguro de errores
    /// </summary>
    private async Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoConFallbackAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            return await ObtenerDatosContactoIntervinientePorClienteAsync(
                idCliente, cancellationToken);
        }
        catch
        {
            return (null, null, null);
        }
    }

    /// <summary>
    /// Construye nombres completos del titular desde sus datos directos (nombres y apellidos)
    /// </summary>
    private static string? ObtenerNombresCompletosTitular(DatosClienteInfraestructura datosTitular)
    {
        if (!string.IsNullOrWhiteSpace(datosTitular.NombresCompletos))
        {
            return datosTitular.NombresCompletos;
        }

        var nombres = datosTitular.Nombres ?? string.Empty;
        var apellidos = datosTitular.Apellidos ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(nombres) || !string.IsNullOrWhiteSpace(apellidos))
        {
            return $"{nombres} {apellidos}".Trim();
        }

        return null;
    }

    /// <summary>
    /// Obtiene nombres completos del titular desde su interviniente como fallback
    /// </summary>
    private async Task<string?> ObtenerNombresCompletosDesdeIntervinienteAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(
                idCliente, cancellationToken);

            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return null;
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
                cliente.IdIntervinientes, cancellationToken);

            if (interviniente == null)
            {
                return null;
            }

            var nombres = interviniente.Nombres ?? string.Empty;
            var apellidos = interviniente.Apellidos ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(nombres) || !string.IsNullOrWhiteSpace(apellidos))
            {
                return $"{nombres} {apellidos}".Trim();
            }

            return !string.IsNullOrWhiteSpace(interviniente.RazonSocial)
                ? interviniente.RazonSocial : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Resuelve los datos de identificación secundaria y del solicitante según el tipo de plan y cliente
    /// </summary>
    private static DatosIdentificacionSolicitante ResolverIdentificacionYDatosSolicitante(
        bool esPersona, long idTipoCliente, DatosAdicionalesCertificado datosAdicionales,
        DatosClienteInfraestructura datosTitular, Interviniente? intervinienteFacturacion)
    {
        DatosClienteInfraestructura datosSolicitante = datosAdicionales.DatosContratante != null
            ? DatosClienteMapperHelper.MapearAClienteInfraestructura(datosAdicionales.DatosContratante)
            : datosTitular;

        bool esContratanteDiferente = idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;

        if (esPersona && esContratanteDiferente && datosAdicionales.DatosContratante != null)
        {
            return new DatosIdentificacionSolicitante(
                DatosSolicitante: datosSolicitante,
                NumeroIdentificacion2: datosTitular.NumeroIdentificacion,
                TipoIdentificacion2: datosTitular.TipoIdentificacion2 ?? datosTitular.TipoIdentificacion,
                SoloNombres: datosTitular.Nombres,
                SoloApellidos: datosTitular.Apellidos,
                FechaNacimiento: datosTitular.FechaNacimiento);
        }

        return new DatosIdentificacionSolicitante(
            DatosSolicitante: datosSolicitante,
            NumeroIdentificacion2: intervinienteFacturacion?.NumeroIdentificacion,
            TipoIdentificacion2: datosSolicitante.TipoIdentificacion2,
            SoloNombres: datosSolicitante.Nombres,
            SoloApellidos: datosSolicitante.Apellidos,
            FechaNacimiento: datosSolicitante.FechaNacimiento);
    }

    /// <summary>
    /// Construye el GenerarCertificadoRequest final para el flujo sin registro
    /// </summary>
    private static GenerarCertificadoRequest ConstruirRequestSinRegistro(
        Venta venta, GenerarCertificadoDesdeVentaRequest request,
        DatosEmpresaCliente datosEmpresa,
        DatosBaseSinRegistro datosBase, DatosIdentificacionSolicitante datosId,
        DatosAdicionalesCertificado datosAdicionales,
        DatosPlanCertificado datosPlan)
    {
        return new GenerarCertificadoRequest(
            idEmpresa: datosEmpresa.IdEmpresa.HasValue ? (long?)datosEmpresa.IdEmpresa.Value : null,
            idTipoCliente: datosEmpresa.IdTipoCliente,
            idPlan: venta.IdPlan,
            idTipoPago: datosBase.IdTipoPago,
            IdGrupoProducto: venta.IdGrupoProducto,
            NombresCompletos: datosId.DatosSolicitante.NombresCompletos,
            SoloNombres: datosId.SoloNombres,
            SoloApellidos: datosId.SoloApellidos,
            NumeroIdentificacion: datosId.DatosSolicitante.NumeroIdentificacion,
            TipoIdentificacion: datosId.DatosSolicitante.TipoIdentificacion,
            TipoIdentificacion2: datosId.TipoIdentificacion2 ?? datosId.DatosSolicitante.TipoIdentificacion2,
            NumeroIdentificacion2: datosId.NumeroIdentificacion2,
            FechaNacimiento: datosId.FechaNacimiento,
            NombrePlan: datosPlan.NombrePlan,
            IsContentCovered: datosPlan.IsContentCovered,
            IsStructureCovered: datosPlan.IsStructureCovered,
            NumeroPoliza: datosBase.NumeroPoliza,
            PrecioMensual: venta.Monto,
            HtmlCoberturas: null,
            TipoCuenta: datosBase.TipoCuenta,
            NumeroCuenta: datosBase.NumeroCuenta,
            DirectorioBase: null,
            EstadoVentaCodigo: venta.IdCatEstado,
            NumeroCertificado: datosBase.DocumentoCertificado?.NumeroCertificado,
            IdVentas: request.IdVentas,
            IdGeneradoPorUsuario: datosBase.DocumentoCertificado?.IdGeneradoPorUsuario,
            AseguradoNombresCompletos: datosAdicionales.AseguradoNombresCompletos,
            AseguradoEmail: datosAdicionales.AseguradoEmail,
            AseguradoTelefono: datosAdicionales.AseguradoTelefono,
            AseguradoCiudad: datosAdicionales.AseguradoCiudad,
            SolicitanteDireccion: datosAdicionales.SolicitanteDireccion,
            SolicitanteEmail: datosAdicionales.SolicitanteEmail);
    }

    /// <summary>
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
        // Si IdClienteTipoContratante == IdClienteTipoTitular → idTipoCliente = 1
        // Si IdClienteTipoContratante != IdClienteTipoTitular → idTipoCliente = 2
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular ? 1 : 2;
    }

    /// <summary>
    /// Obtiene los datos del contratante y representante legal para bienes
    /// </summary>
    private async Task<DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return new DatosBienesResult();
        }

        DatosClienteCore? datosContratante = null;
        string? solicitanteDireccion = null;
        string? solicitanteEmail = null;
        (string? NombresCompletos, string? Email, string? Telefono, string? Identificacion) datosAsegurado = (null, null, null, null);
        string? aseguradoCiudad = null;

        try
        {
            datosContratante = await ObtenerDatosContratanteAsync(venta, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos del contratante",
                ex);
        }

        try
        {
            (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinienteContratanteAsync(venta, cancellationToken);
            
            // Obtener ciudad del interviniente del contratante (solicitante)
            var datosContactoContratante = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoContratante, cancellationToken);
            aseguradoCiudad = datosContactoContratante.Ciudad;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos del interviniente contratante",
                ex);
        }

        try
        {
            datosAsegurado = await ObtenerDatosRepresentanteLegalAsync(venta, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos del representante legal",
                ex);
        }

        var resultado = new DatosBienesResult
        {
            DatosContratante = datosContratante,
            SolicitanteDireccion = solicitanteDireccion,
            SolicitanteEmail = solicitanteEmail,
            AseguradoNombresCompletos = datosAsegurado.NombresCompletos,
            AseguradoEmail = datosAsegurado.Email,
            AseguradoTelefono = datosAsegurado.Telefono,
            AseguradoCiudad = aseguradoCiudad,
            AseguradoIdentificacion = datosAsegurado.Identificacion
        };
        
        return resultado;
    }

    /// <summary>
    /// Obtiene los datos del cliente contratante desde el servicio de datos
    /// </summary>
    private async Task<DatosClienteCore?> ObtenerDatosContratanteAsync(
        Venta venta, CancellationToken cancellationToken)
    {
        return await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante, cancellationToken);
    }

    private async Task<(string? direccion, string? email)> ObtenerDatosIntervinienteContratanteAsync(
        Venta venta, CancellationToken cancellationToken)
    {
        try
        {
            var clienteContratante = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoContratante, cancellationToken);
            
            if (clienteContratante == null || clienteContratante.IdIntervinientes == Guid.Empty)
            {
                return (null, null);
            }

            var intervinienteContratante = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(clienteContratante.IdIntervinientes, cancellationToken);
            
            if (intervinienteContratante == null)
            {
                return (null, null);
            }

            return (intervinienteContratante.Direccion, intervinienteContratante.CorreoElectronico);
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlEx)
        {
            _loggerEventGrid.Error(
                "Error SQL al obtener datos del interviniente contratante",
                sqlEx);
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener datos del interviniente contratante",
                ex);
            throw;
        }
    }

    /// <summary>
    /// Obtiene dirección y email del interviniente de un cliente específico
    /// </summary>
    private async Task<(string? direccion, string? email)> ObtenerDatosIntervinientePorClienteAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return (null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                return (null, null);
            }

            return (interviniente.Direccion, interviniente.CorreoElectronico);
        }
        catch
        {
            return (null, null);
        }
    }

    /// <summary>
    /// Obtiene datos de contacto (Email, Telefono, Ciudad) del interviniente de un cliente específico
    /// </summary>
    private async Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoIntervinientePorClienteAsync(
        Guid idCliente, CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return (null, null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                return (null, null, null);
            }

            // Obtener teléfono: priorizar celular sobre teléfono fijo
            string? telefono = !string.IsNullOrWhiteSpace(interviniente.Celular) 
                ? interviniente.Celular 
                : interviniente.Telefono;

            // Obtener nombre de ciudad desde catálogo si está disponible
            string? nombreCiudad = null;
            if (!string.IsNullOrWhiteSpace(interviniente.IdCatCiudad))
            {
                try
                {
                    nombreCiudad = await ObtenerNombreCiudadDesdeCatalogoAsync(
                        interviniente.IdCatCiudad, cancellationToken);
                }
                catch
                {
                    // Si no se puede obtener la ciudad, continuar sin ella
                }
            }

            return (interviniente.CorreoElectronico, telefono, nombreCiudad);
        }
        catch
        {
            return (null, null, null);
        }
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreCiudadDesdeCatalogoAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            // Usar timeout más largo (30 segundos) para dar tiempo a consultas lentas
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", linkedCts.Token);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout específico - no es crítico, continuar sin el nombre de la ciudad
            return null;
        }
        catch (Exception ex)
        {
            // No es crítico si no se puede obtener la ciudad, solo loguear y continuar
            _loggerEventGrid.Error(
                "Error al obtener nombre de ciudad desde catálogo",
                ex);
            return null;
        }
    }


    /// <summary>
    /// Obtiene los datos del representante legal del contratante para bienes
    /// </summary>
    private async Task<(string? NombresCompletos, string? Email, string? Telefono, string? Identificacion)> ObtenerDatosRepresentanteLegalAsync(
        Venta venta, CancellationToken cancellationToken)
    {
        try
        {
            var guidRepresentanteLegal = await ObtenerGuidTipoContactoDesdeCatalogoAsync(
                "REPRESENTANTE_LEGAL", cancellationToken);

            if (!guidRepresentanteLegal.HasValue)
            {
                return (null, null, null, null);
            }

            var contactosContratante = await ObtenerContactosContratanteAsync(venta, cancellationToken);
            var contactoRepresentanteLegal = BuscarContactoRepresentanteLegal(
                contactosContratante, guidRepresentanteLegal.Value);

            if (contactoRepresentanteLegal == null)
            {
                return (null, null, null, null);
            }

            var nombresCompletos = ContactoHelper.ConstruirNombreCompletoDesdeContacto(
                contactoRepresentanteLegal);

            return (nombresCompletos, contactoRepresentanteLegal.Correo,
                contactoRepresentanteLegal.Telefonos, contactoRepresentanteLegal.Identificacion);
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlEx)
        {
            _loggerEventGrid.Error("Error SQL al obtener datos del representante legal", sqlEx);
            throw;
        }
        catch (System.Text.Json.JsonException jsonEx)
        {
            _loggerEventGrid.Error("Error JSON al obtener datos del representante legal", jsonEx);
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener datos del representante legal", ex);
            throw;
        }
    }

    private async Task<List<Contacto>> ObtenerContactosContratanteAsync(Venta venta, CancellationToken cancellationToken)
    {
        return await _repositorios.ContactoRepositorio.ConsultarTodosAsync(
            venta.IdClienteTipoContratante,
            new ConsultarContactosFiltros(),
            cancellationToken);
    }

    private static Contacto? BuscarContactoRepresentanteLegal(List<Contacto> contactos, Guid guidRepresentanteLegal)
    {
        return contactos.FirstOrDefault(c => c.Activo && 
            Guid.TryParse(c.IdCatTipoContacto, out var guidTipoContacto) && 
            guidTipoContacto == guidRepresentanteLegal);
    }


    private sealed record DatosBienesResult
    {
        public DatosClienteCore? DatosContratante { get; init; }
        public string? AseguradoNombresCompletos { get; init; }
        public string? AseguradoEmail { get; init; }
        public string? AseguradoTelefono { get; init; }
        public string? AseguradoCiudad { get; init; }
        public string? AseguradoIdentificacion { get; init; }
        public string? SolicitanteDireccion { get; init; }
        public string? SolicitanteEmail { get; init; }
    }

    private sealed record DatosBaseSinRegistro(
        DatosClienteInfraestructura DatosTitular,
        Interviniente? IntervinienteFacturacion,
        Documento? DocumentoCertificado,
        long IdTipoPago,
        string? TipoCuenta,
        string? NumeroCuenta,
        string? NumeroPoliza);

    private sealed record DatosAdicionalesCertificado(
        DatosClienteCore? DatosContratante,
        string? AseguradoNombresCompletos,
        string? AseguradoEmail,
        string? AseguradoTelefono,
        string? AseguradoCiudad,
        string? SolicitanteDireccion,
        string? SolicitanteEmail)
    {
        public static readonly DatosAdicionalesCertificado Vacio = new(null, null, null, null, null, null, null);
    }

    private sealed record DatosIdentificacionSolicitante(
        DatosClienteInfraestructura DatosSolicitante,
        string? NumeroIdentificacion2,
        string? TipoIdentificacion2,
        string? SoloNombres,
        string? SoloApellidos,
        DateTime? FechaNacimiento);

    /// <summary>
    /// Obtiene los datos del contratante y representante legal para bienes (versión para registro)
    /// Reutiliza ObtenerDatosBienesAsync para evitar duplicación
    /// </summary>
    private async Task<DatosBienesResult> ObtenerDatosBienesParaRegistroAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        return await ObtenerDatosBienesAsync(venta, cancellationToken);
    }


    // Método ObtenerDatosClienteAsync eliminado - ahora usa IObtencionDatosClienteServicio para eliminar duplicación

    /// <summary>
    /// Obtiene el método de pago desde la tabla MetodosPago usando IdMetodosPago de Ventas
    /// Si IdMetodosPago está presente (JSON array de IDs), busca específicamente esos métodos de pago
    /// Si no está presente o no se encuentra, busca métodos de pago del cliente contratante (o titular)
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        // Si IdMetodosPago está presente (JSON array), buscar específicamente esos métodos de pago
        var idsMetodosPago = VentaMapperHelper.ParsearIdMetodosPago(venta.IdMetodosPago);
        if (idsMetodosPago != null && idsMetodosPago.Count > 0)
        {
            var metodosPagoEncontrados = new List<MetodoPagoCliente>();
            
            foreach (var idMetodoPago in idsMetodosPago)
            {
                var metodoPago = await _repositorios.MetodoPagoClienteRepositorio.ObtenerPorIdAsync(
                    idMetodoPago, cancellationToken);
                
                // Validar que el método de pago pertenezca al cliente contratante o titular
                if (metodoPago != null && 
                    (metodoPago.IdClientes == venta.IdClienteTipoContratante || 
                     metodoPago.IdClientes == venta.IdClienteTipoTitular))
                {
                    metodosPagoEncontrados.Add(metodoPago);
                }
            }
            
            if (metodosPagoEncontrados.Count > 0)
            {
                return metodosPagoEncontrados;
            }
        }

        // Fallback: buscar métodos de pago del cliente
        return await ObtenerMetodosPagoDelClienteAsync(venta, cancellationToken);
    }

    /// <summary>
    /// Obtiene métodos de pago del cliente contratante, o del titular si no hay del contratante
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoDelClienteAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var metodosPago = await BuscarMetodosPagoPorClienteAsync(
            venta.IdClienteTipoContratante, cancellationToken);

        // Si no hay métodos de pago del contratante y es diferente del titular, intentar con el titular
        if (metodosPago.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            metodosPago = await BuscarMetodosPagoPorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);
        }

        return metodosPago;
    }

    /// <summary>
    /// Busca métodos de pago activos de un cliente específico
    /// </summary>
    private async Task<List<MetodoPagoCliente>> BuscarMetodosPagoPorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = idCliente,
            Activo = true
        };

        return (await _repositorios.MetodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
            .ToList();
    }

    /// <summary>
    /// Extrae idTipoPago, TipoCuenta, NumeroCuenta e IdAffinity del JSON de InformacionMetodoPago
    /// Soporta dos formatos:
    /// 1. Tarjeta de crédito: {"NumeroTarjeta":"...","TitularTarjeta":"...","FechaExpiracion":"...","TipoTarjeta":"...","Ultimos4Digitos":"...","IdAffinity":"2"}
    /// 2. Cuenta bancaria: {"NombreBanco":"...","NumeroCuenta":"...","TipoCuenta":"...","Ultimos4Digitos":"...","IdAffinity":"2"}
    /// </summary>
    private static (long idTipoPago, string? tipoCuenta, string? numeroCuenta, int? idAffinity) ExtraerDatosMetodoPago(
        MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (1, null, null, null); // Valor por defecto para idTipoPago
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;

            var idTipoPago = ExtraerIdTipoPago(root);
            var (tipoCuenta, numeroCuenta) = ExtraerDatosCuenta(root);
            var idAffinity = ExtraerIdAffinity(root);

            return (idTipoPago, tipoCuenta, numeroCuenta, idAffinity);
        }
        catch (JsonException)
        {
            // Log del error pero continuar con valores por defecto
            // Si hay error al deserializar, usar valores por defecto
            return (1, null, null, null);
        }
    }

    /// <summary>
    /// Extrae el IdAffinity del elemento JSON raíz
    /// </summary>
    private static int? ExtraerIdAffinity(JsonElement root)
    {
        if (root.TryGetProperty(ClavesLoggingInfraestructura.IdAffinity, out var idAffinityElement))
        {
            // Puede venir como string o como número
            if (idAffinityElement.ValueKind == JsonValueKind.String)
            {
                var idAffinityStr = idAffinityElement.GetString();
                if (int.TryParse(idAffinityStr, out var idAffinity))
                {
                    return idAffinity;
                }
            }
            else if (idAffinityElement.ValueKind == JsonValueKind.Number)
            {
                return idAffinityElement.GetInt32();
            }
        }
        return null;
    }

    /// <summary>
    /// Extrae el idTipoPago del elemento JSON raíz
    /// </summary>
    private static long ExtraerIdTipoPago(JsonElement root)
    {
        if (root.TryGetProperty(ClavesJsonInfraestructura.IdTipoPago, out var idTipoPagoElement) &&
            idTipoPagoElement.ValueKind == JsonValueKind.Number)
        {
            return idTipoPagoElement.GetInt64();
        }
        return 1; // Valor por defecto
    }

    /// <summary>
    /// Extrae tipoCuenta y numeroCuenta del elemento JSON raíz según diferentes formatos
    /// </summary>
    private static (string? tipoCuenta, string? numeroCuenta) ExtraerDatosCuenta(JsonElement root)
    {
        // Formato 1: Tarjeta de crédito
        if (root.TryGetProperty(ClavesJsonInfraestructura.NumeroTarjeta, out var numeroTarjetaElement))
        {
            var numeroCuenta = numeroTarjetaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJsonInfraestructura.TipoTarjeta, out var tipoTarjetaElement)
                ? tipoTarjetaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato 2: Cuenta bancaria
        if (root.TryGetProperty(ClavesJsonInfraestructura.NumeroCuenta, out var numeroCuentaBancariaElement))
        {
            var numeroCuenta = numeroCuentaBancariaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJsonInfraestructura.TipoCuenta, out var tipoCuentaBancariaElement)
                ? tipoCuentaBancariaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato legacy: TransferenciaBancaria wrapper
        if (root.TryGetProperty(ClavesJsonInfraestructura.TransferenciaBancaria, out var transferenciaElement))
        {
            var tipoCuenta = transferenciaElement.TryGetProperty(ClavesJsonInfraestructura.TipoCuenta, out var tipoCuentaTransferenciaElement)
                ? tipoCuentaTransferenciaElement.GetString()
                : null;
            var numeroCuenta = transferenciaElement.TryGetProperty(ClavesJsonInfraestructura.NumeroCuenta, out var numeroCuentaTransferenciaElement)
                ? numeroCuentaTransferenciaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato legacy: TipoCuenta directamente en root
        if (root.TryGetProperty(ClavesJsonInfraestructura.TipoCuenta, out var tipoCuentaDirecto))
        {
            var tipoCuenta = tipoCuentaDirecto.GetString();
            var numeroCuenta = root.TryGetProperty(ClavesJsonInfraestructura.NumeroCuenta, out var numeroCuentaDirecto)
                ? numeroCuentaDirecto.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        return (null, null);
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el servicio de catálogos
    /// </summary>
    private async Task<string?> ObtenerNombrePlanAsync(
        int idPlan,
        int? idEmpresa,
        CancellationToken cancellationToken)
    {
        if (!idEmpresa.HasValue)
        {
            return null;
        }

        try
        {
            // Convertir int a long para compatibilidad con IServicioCatalogos que espera long
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync((long)idPlan, (long)idEmpresa.Value, cancellationToken);
            return plan?.Nombre;
        }
        catch (Exception)
        {
            return null;
        }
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
        var venta = await ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        // Priorizar idCompaniaDelToken si está disponible, sino usar venta.IdCompania
        var idCompaniaParaBuscar = idCompaniaDelToken ?? venta.IdCompania;
        int idEmpresa = await ObtenerIdEmpresaDesdeCompaniaAsync(idCompaniaParaBuscar, venta.IdVentas, cancellationToken);

        // 3. Consultar catálogo de planes-con-precios para determinar si es bien o persona y obtener nombre del plan
        (bool esPersona, string? nombrePlanDesdeCatalogo) = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            cancellationToken);

        // 4-9. Obtener todos los datos necesarios para el registro
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        (string? numeroCertificado, long? idContratoAffinity) = await RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);

        // 10.1. Guardar IdContratoAffinity directamente en la venta cuando se obtiene de Affinity
        if (idContratoAffinity.HasValue)
        {
            await GuardarIdContratoAffinityEnVentaAsync(request.IdVentas, idContratoAffinity.Value, cancellationToken);
        }


        // 11. Obtener nombre del plan y propiedades de cobertura (usar el del catálogo o fallback)
        var nombrePlan = nombrePlanDesdeCatalogo ?? await ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);
        bool? isContentCovered = null;
        bool? isStructureCovered = null;
        
        // Obtener propiedades de cobertura del plan si tenemos idEmpresa
        if (idEmpresa > 0)
        {
            try
            {
                var planDetalle = await _servicioCatalogos.ObtenerPlanPorIdAsync((long)venta.IdPlan, (long)idEmpresa, cancellationToken);
                if (planDetalle != null)
                {
                    isContentCovered = planDetalle.IsContentCovered;
                    isStructureCovered = planDetalle.IsStructureCovered;
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener propiedades de cobertura del plan (con registro)",
                    ex);
            }
        }

        // 12. Obtener datos del contratante solo si es bienes (para usar como solicitante en el certificado)
        var datosBienesRegistro = !esPersona 
            ? await ObtenerDatosBienesParaRegistroAsync(venta, cancellationToken)
            : new DatosBienesResult();

        // 13. Convertir DatosRegistroAffinityInfraestructura a DatosRegistroAffinityCore
        // Nota: Para el registro en Affinity se mantienen los datos del titular
        var datosRegistroCore = new DatosRegistroAffinityCore
        {
            DatosTitular = DatosClienteMapperHelper.MapearAClienteCore(datosRegistro.DatosTitular),
            IntervinienteFacturacion = datosRegistro.IntervinienteFacturacion,
            MetodoPagoActivo = datosRegistro.MetodoPagoActivo,
            IdTipoPago = datosRegistro.IdTipoPago,
            TipoCuentaValor = datosRegistro.TipoCuentaValor,
            NumeroCuentaValor = datosRegistro.NumeroCuentaValor,
            IdTipoCliente = datosRegistro.IdTipoCliente,
            ClienteTitular = datosRegistro.ClienteTitular
        };

        // 14. Construir el request enriquecido usando datos del contratante como solicitante
        var datosRequest = new DatosRequestEnriquecidoConRegistro(
            request, venta, idEmpresa, datosRegistroCore, numeroCertificado, 
            idContratoAffinity, nombrePlan, idUsuario, 
            datosBienesRegistro.DatosContratante,
            datosBienesRegistro.AseguradoNombresCompletos, datosBienesRegistro.AseguradoEmail, 
            datosBienesRegistro.AseguradoTelefono, datosBienesRegistro.AseguradoCiudad,
            datosBienesRegistro.AseguradoIdentificacion,
            datosBienesRegistro.SolicitanteDireccion, datosBienesRegistro.SolicitanteEmail,
            isContentCovered, isStructureCovered);
        
        var requestFinal = ConstruirRequestEnriquecidoConRegistro(datosRequest);

        return requestFinal;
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
            return;
        }
        
        venta.IdContratoAffinity = idContratoAffinity;
        await _repositorios.VentaRepositorio.ActualizarAsync(venta, cancellationToken);
    }

    /// <summary>
    /// Obtiene el tipo de plan (persona/bienes) y el nombre del plan desde el catálogo planes-con-precios
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        try
        {
            var httpClient = CrearHttpClientCatalogos();
            var response = await ConsultarPlanesConPreciosAsync(httpClient, idSponsor, idGrupoProducto, cancellationToken);
            
            if (response == null)
            {
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, cancellationToken);
            }

            var planesResponse = DeserializarRespuestaPlanesConPrecios(response);
            if (planesResponse == null)
            {
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, cancellationToken);
            }

            return await ProcesarRespuestaPlanesConPreciosAsync(planesResponse!.Value, idSponsor, idPlan, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, cancellationToken);
        }
        catch (Exception)
        {
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, cancellationToken);
        }
    }

    /// <summary>
    /// Consulta el endpoint de planes-con-precios
    /// </summary>
    private static async Task<string?> ConsultarPlanesConPreciosAsync(
        HttpClient httpClient,
        long idSponsor,
        int idGrupoProducto,
        CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            idSponsor = idSponsor,
            idGruposProducto = new[] { (long)idGrupoProducto }
        };

        var jsonBody = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);

        var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes-con-precios", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            return null;
        }

        return responseContent;
    }

    /// <summary>
    /// Deserializa la respuesta JSON de planes-con-precios
    /// </summary>
    private static JsonElement? DeserializarRespuestaPlanesConPrecios(
        string responseContent)
    {
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseContent);
            
            return jsonElement;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Procesa la respuesta de planes-con-precios y busca el plan específico
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ProcesarRespuestaPlanesConPreciosAsync(
        JsonElement planesResponse,
        long idSponsor,
        int idPlan,
        CancellationToken cancellationToken)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        var resultado = BuscarPlanEnPlanesConPrecios(planesArray, idPlan);

        if (resultado.encontrado && resultado.esPersona.HasValue)
        {
            bool esPersonaValue = resultado.esPersona.Value;
            return (esPersonaValue, resultado.nombrePlan);
        }
        else if (resultado.encontrado && !resultado.esPersona.HasValue)
        {
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, resultado.nombrePlan, cancellationToken);
        }

        // Si no encontramos el plan, usar fallback
        return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, cancellationToken);
    }

    /// <summary>
    /// Maneja el fallback cuando no se puede determinar el tipo de plan desde planes-con-precios
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ManejarFallbackTipoPlanAsync(
        long idSponsor,
        int idPlan,
        string? nombrePlanDesdeCatalogo,
        CancellationToken cancellationToken)
    {
        var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
        return (esPersona, nombrePlanDesdeCatalogo);
    }

    /// <summary>
    /// Obtiene la venta por ID o lanza excepción si no existe
    /// </summary>
    private async Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {idVentas}");
        }
        return venta;
    }

    /// <summary>
    /// Obtiene el idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
    /// Si no se puede obtener, lanza una excepción ya que es requerido
    /// </summary>
    private async Task<int> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idCompania, Guid idVentas, CancellationToken cancellationToken)
    {
        try
        {
            var (idAffinity, encontrado, _, _) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idCompania, cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                return idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            // Ignorar excepciones cuando el servicio no está disponible o no se encuentra la compañía.
            // Se lanzará una excepción más descriptiva más abajo.
            _loggerEventGrid.Error("Error gRPC al obtener idEmpresa (IdAffinity) por compañía", ex);
        }
        catch (Exception ex)
        {
            // Ignorar otras excepciones para que se lance una excepción más contextual más abajo.
            _loggerEventGrid.Error("Error al obtener idEmpresa (IdAffinity) por compañía", ex);
        }

        throw new InvalidOperationException(
            $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompania}. " +
            "El idSponsor debe obtenerse del token del usuario o de la venta.");
    }


    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity
    /// </summary>
    private async Task<DatosRegistroAffinityInfraestructura> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        var datosClienteCore = await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var datosTitular = DatosClienteMapperHelper.MapearAClienteInfraestructura(datosClienteCore);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);
        var idTipoCliente = CalcularIdTipoCliente(venta);
        var clienteTitular = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular, cancellationToken);

        return new DatosRegistroAffinityInfraestructura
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
    /// Registra en Affinity según el tipo de plan (persona o bienes)
    /// </summary>
    private async Task<(string? numeroCertificado, long? idContratoAffinity)> RegistrarEnAffinitySegunTipoAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinityInfraestructura datosRegistro,
        CancellationToken cancellationToken)
    {
        if (esPersona)
        {
            var resultadoPersona = await RegistrarPersonaEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
            
            return (resultadoPersona.NumeroCertificado, resultadoPersona.ContractId);
        }
        else
        {
            var resultadoBienes = await RegistrarBienesEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
            
            return (resultadoBienes.NumeroCertificado, resultadoBienes.ContractId);
        }
    }


    /// <summary>
    /// Construye el GenerarCertificadoRequest enriquecido con todos los datos
    /// Nota: Para bienes, los datos del contratante se usan como solicitante y los del representante legal (intervinienteFacturacion) como asegurado.
    /// Para personas, se mantienen los datos del titular como estaban originalmente.
    /// </summary>
    private static GenerarCertificadoRequest ConstruirRequestEnriquecidoConRegistro(
        DatosRequestEnriquecidoConRegistro datos)
    {
        var numeroPoliza = datos.IdContratoAffinity?.ToString();

        // Para bienes: usar datos del contratante si están disponibles (solicitante = contratante, asegurado = representante legal)
        // Para personas: usar datos del titular (comportamiento original)
        var datosSolicitante = datos.DatosContratante ?? datos.DatosRegistro.DatosTitular;

        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa,
            idTipoCliente: datos.DatosRegistro.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.DatosRegistro.IdTipoPago,
            IdGrupoProducto: datos.Venta.IdGrupoProducto,
            NombresCompletos: datosSolicitante.NombresCompletos,
            SoloNombres: datosSolicitante.Nombres,
            SoloApellidos: datosSolicitante.Apellidos,
            NumeroIdentificacion: datosSolicitante.NumeroIdentificacion,
            TipoIdentificacion: datosSolicitante.TipoIdentificacion,
            TipoIdentificacion2: datosSolicitante.TipoIdentificacion2,
            NumeroIdentificacion2: datos.DatosRegistro.IntervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datosSolicitante.FechaNacimiento,
            NombrePlan: datos.PlanNombre,
            IsContentCovered: datos.IsContentCovered,
            IsStructureCovered: datos.IsStructureCovered,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: null,
            TipoCuenta: datos.DatosRegistro.TipoCuentaValor,
            NumeroCuenta: datos.DatosRegistro.NumeroCuentaValor,
            DirectorioBase: null,
            EstadoVentaCodigo: datos.Venta.IdCatEstado,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdUsuario,
            IdContratoAffinity: datos.IdContratoAffinity.HasValue && datos.IdContratoAffinity.Value <= int.MaxValue && datos.IdContratoAffinity.Value >= int.MinValue 
                ? (int?)datos.IdContratoAffinity.Value 
                : null,
            AseguradoNombresCompletos: datos.AseguradoNombresCompletos,
            AseguradoEmail: datos.AseguradoEmail,
            AseguradoTelefono: datos.AseguradoTelefono,
            AseguradoCiudad: datos.AseguradoCiudad,
            SolicitanteDireccion: datos.SolicitanteDireccion,
            SolicitanteEmail: datos.SolicitanteEmail
        );
    }

    /// <summary>
    /// Obtiene el GUID del tipo de contacto desde el catálogo TIPO_CONTACTO usando el código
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                "TIPO_CONTACTO",
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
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

            return detalleEncontrado?.IdCatalogoDetalles;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error("Error de deserialización JSON al obtener GUID de tipo de contacto", jsonEx);
            return null;
        }
        catch (RpcException rpcEx)
        {
            _loggerEventGrid.Error("Error gRPC al obtener GUID de tipo de contacto", rpcEx);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener GUID de tipo de contacto desde maestro-detalles", ex);
            return null;
        }
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar el servicio de catálogos
    /// </summary>
    private HttpClient CrearHttpClientCatalogos()
    {
        // Intentar usar el HttpClient con nombre "CatalogosApi" si está configurado
        try
        {
            var httpClient = _configuracionAffinity.HttpClientFactory.CreateClient("CatalogosApi");
            // Si el cliente con nombre existe, ya tiene BaseAddress y Timeout configurados
            return httpClient;
        }
        catch (InvalidOperationException)
        {
            // Si no existe el cliente con nombre, crear uno genérico como fallback
            var catalogosBaseUrl = _configuracionAffinity.Configuration[ValoresConstantes.CatalogosApiBaseUrl];
            if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
            {
                throw new InvalidOperationException($"La configuración '{ValoresConstantes.CatalogosApiBaseUrl}' no está definida");
            }

            var httpClient = _configuracionAffinity.HttpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(180); // Aumentado a 180 segundos (3 minutos) para dar más tiempo a consultas lentas cuando contratante ≠ titular
            return httpClient;
        }
    }

    /// <summary>
    /// Extrae el array de planes/productos de la respuesta JSON del servicio de catálogos
    /// Soporta múltiples estructuras: data.planes, data.productos, data (array), datos.planes, datos.productos, datos (array), raíz (array)
    /// </summary>
    private static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        return JsonPlanesHelper.ExtraerArrayPlanes(planesResponse);
    }

    // Métodos BuscarArrayEnRaiz, ExtraerArrayPlanesDesdeData, ExtraerArrayPlanesDesdeDatos y BuscarArrayEnPropiedad
    // ahora se usan desde JsonPlanesHelper para eliminar duplicación

    /// <summary>
    /// Busca un plan en un array de planes con precios y determina si es de tipo persona
    /// Soporta dos estructuras:
    /// 1. Estructura simple: array de planes con planId directo
    /// 2. Estructura planesAgrupados: array con variantes anidadas (contenido/estructura/contenidoEstructura -> mensual/anual -> planId)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPlanesConPrecios(JsonElement? planesArray, int idPlan)
    {
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return (false, null, null);
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Primero intentar estructura simple (planId directo)
            var resultadoSimple = BuscarPlanEnEstructuraSimple(plan, idPlan);
            if (resultadoSimple.encontrado)
            {
                return resultadoSimple;
            }

            // Si no se encontró en estructura simple, intentar estructura planesAgrupados (variantes anidadas)
            var resultadoAgrupado = BuscarPlanEnEstructuraAgrupada(plan, idPlan);
            if (resultadoAgrupado.encontrado)
            {
                return resultadoAgrupado;
            }
        }
        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en estructura simple (planId directo en el elemento)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraSimple(JsonElement plan, int idPlan)
    {
        // Buscar por "id" o "plan_id" según la estructura
        long? planId = null;
        if (plan.TryGetProperty(ClavesJsonInfraestructura.Id, out var planIdElement))
        {
            planId = planIdElement.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJsonInfraestructura.PlanIdAlt, out var planIdElement2))
        {
            planId = planIdElement2.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJsonInfraestructura.PlanId, out var planIdElement3))
        {
            planId = planIdElement3.GetInt64();
        }

        if (!planId.HasValue || planId.Value != (long)idPlan)
        {
            return (false, null, null);
        }

        string? nombrePlan = null;
        if (plan.TryGetProperty(ClavesJsonInfraestructura.NombrePlanJson, out var nombrePlanElement))
        {
            nombrePlan = nombrePlanElement.GetString();
        }
        else if (plan.TryGetProperty(ClavesJsonInfraestructura.ClaveNombre, out var nombreElement))
        {
            nombrePlan = nombreElement.GetString();
        }

        // Buscar el tipo de plan en diferentes ubicaciones del JSON
        var tipoPlanResultado = TipoPlanHelper.BuscarTipoPlanEnPlan(plan);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo, retornar encontrado pero sin tipo
        return (true, null, nombrePlan);
    }

    /// <summary>
    /// Busca un plan en estructura planesAgrupados (variantes anidadas)
    /// Estructura: variantes -> contenido/estructura/contenidoEstructura -> mensual/anual -> planId
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraAgrupada(JsonElement planAgrupado, int idPlan)
    {
        // Buscar en variantes
        if (!planAgrupado.TryGetProperty(ClavesJsonInfraestructura.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en cada tipo de variante: contenido, estructura, contenidoEstructura
        var tiposVariante = new[] { ClavesJsonInfraestructura.Contenido, ClavesJsonInfraestructura.Estructura, ClavesJsonInfraestructura.ContenidoEstructura };
        foreach (var tipoVariante in tiposVariante)
        {
            var resultado = BuscarPlanEnVariante(variantesElement, tipoVariante, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en una variante específica (contenido, estructura, contenidoEstructura)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariante(
        JsonElement variantesElement, 
        string tipoVariante, 
        JsonElement planAgrupado, 
        int idPlan)
    {
        if (!variantesElement.TryGetProperty(tipoVariante, out var varianteElement) ||
            varianteElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en mensual y anual
        var periodicidades = new[] { ClavesJsonInfraestructura.Mensual, ClavesJsonInfraestructura.Anual };
        foreach (var periodicidad in periodicidades)
        {
            var resultado = BuscarPlanEnPeriodicidad(varianteElement, periodicidad, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en una periodicidad específica (mensual/anual)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPeriodicidad(
        JsonElement varianteElement,
        string periodicidad,
        JsonElement planAgrupado,
        int idPlan)
    {
        if (!varianteElement.TryGetProperty(periodicidad, out var precioElement) ||
            precioElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar planId en el elemento de precio
        if (!precioElement.TryGetProperty(ClavesJsonInfraestructura.PlanId, out var planIdElement) &&
            !precioElement.TryGetProperty(ClavesJsonInfraestructura.PlanIdAlt, out planIdElement))
        {
            return (false, null, null);
        }

        var planId = planIdElement.GetInt64();
        if (planId != (long)idPlan)
        {
            return (false, null, null);
        }

        // Plan encontrado, extraer información
        var nombrePlan = ExtraerNombrePlan(precioElement, planAgrupado);

        // Buscar el tipo de plan en el planAgrupado (no en el precio)
        var tipoPlanResultado = TipoPlanHelper.BuscarTipoPlanEnPlan(planAgrupado);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo
        return (true, null, nombrePlan);
    }

    /// <summary>
    /// Extrae el nombre del plan desde precioElement o planAgrupado
    /// </summary>
    private static string? ExtraerNombrePlan(JsonElement precioElement, JsonElement planAgrupado)
    {
        if (precioElement.TryGetProperty(ClavesJsonInfraestructura.NombrePlanJson, out var nombrePlanElement))
        {
            return nombrePlanElement.GetString();
        }
        
        if (planAgrupado.TryGetProperty(ClavesJsonInfraestructura.NombrePlanJson, out var nombrePlanAgrupado))
        {
            return nombrePlanAgrupado.GetString();
        }

        return null;
    }


    // Métodos BuscarTipoPlanEnPlan, BuscarTipoPlanEnMetadata, BuscarTipoPlanPorPlanProductTypeName,
    // BuscarTipoPlanPorTipoCliente, BuscarTipoPlanPorTipoProducto y ConvertirTipoProductoATipoPlan
    // ahora se usan desde TipoPlanHelper para eliminar duplicación

    /// <summary>
    /// Busca un plan en un array y determina si es de tipo persona
    /// </summary>
    private static bool? BuscarTipoPlanEnArray(JsonElement planesArray, int idPlan)
    {
        foreach (var plan in planesArray.EnumerateArray())
        {
            var planId = ObtenerPlanIdDelElemento(plan);
            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                return TipoPlanHelper.BuscarTipoPlanEnPlan(plan);
            }
        }
        return null;
    }

    /// <summary>
    /// Obtiene el ID del plan desde un elemento JSON (busca en "id" o "plan_id")
    /// </summary>
    private static long? ObtenerPlanIdDelElemento(JsonElement plan)
    {
        if (plan.TryGetProperty(ClavesJsonInfraestructura.Id, out var planIdElement))
        {
            return planIdElement.GetInt64();
        }
        if (plan.TryGetProperty(ClavesJsonInfraestructura.PlanIdAlt, out var planIdElement2))
        {
            return planIdElement2.GetInt64();
        }
        return null;
    }


    // Método ConvertirIdLongAInt ahora se usa desde ConversionCodigosAffinityHelper para eliminar duplicación

    // Método AgregarProvinciaParaLogging ahora se usa desde BusquedaListaAffinityHelper para eliminar duplicación

    // Método BuscarPorCodigo ahora se usa desde ConversionCodigosAffinityHelper para eliminar duplicación




    /// <summary>
    /// Busca una provincia por nombre y retorna su ID si se encuentra
    /// </summary>
    private static int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            nameNormalizado.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            codigoNormalizado.Contains(nameNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }



    // Método AgregarCiudadParaLogging ahora se usa desde BusquedaListaAffinityHelper para eliminar duplicación


    // Método BuscarPorNombre ahora se usa desde ConversionCodigosAffinityHelper para eliminar duplicación


    /// <summary>
    /// Determina si el plan es de tipo "persona" o "bienes" consultando el catálogo de planes (método legacy, usado como fallback)
    /// </summary>
    private async Task<bool> DeterminarTipoPlanAsync(
        long idSponsor,
        int idProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        try
        {
            var httpClient = CrearHttpClientCatalogos();

            // Primero intentar POST con filtro por productos
            var requestBody = new
            {
                idSponsor = idSponsor,
                idProductos = new[] { (long)idProducto }
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes", content, cancellationToken);
            
            var (responseContent, usarGetSinFiltro) = await ProcesarRespuestaPostPlanesAsync(
                response, cancellationToken);

            // Si necesitamos usar GET sin filtro (porque el POST falló con "No se encontraron resultados")
            var contenidoFinal = await ObtenerContenidoConGetSiEsNecesarioAsync(
                httpClient, usarGetSinFiltro, responseContent, idSponsor, cancellationToken);

            // Validar que el contenido no esté vacío antes de deserializar
            if (string.IsNullOrWhiteSpace(contenidoFinal))
            {
                throw new InvalidOperationException(
                    "El servicio de catálogos retornó una respuesta vacía. " +
                    "Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente.");
            }

            var planesResponse = DeserializarRespuestaPlanes(contenidoFinal);
            var esPersonaEncontrado = BuscarTipoPlanEnRespuesta(planesResponse, idPlan);

            // Si el POST fue exitoso pero no encontramos el plan, intentar GET sin filtro
            if (!usarGetSinFiltro && !esPersonaEncontrado.HasValue && response.IsSuccessStatusCode)
            {
                esPersonaEncontrado = await BuscarPlanConGetSinFiltroAsync(
                    httpClient, idSponsor, idPlan, cancellationToken);
            }

            // Si encontramos el plan y determinamos su tipo, retornar el resultado
            if (esPersonaEncontrado.HasValue)
            {
                return esPersonaEncontrado.Value;
            }

            // Por defecto, asumir que es persona si no se puede determinar
            // ADVERTENCIA: Este es un fallback que puede causar que planes de bienes se registren como persona
            return true;
        }
        catch (HttpRequestException)
        {
            // Por defecto, asumir que es persona
            return true;
        }
        catch (TaskCanceledException timeoutEx) when (timeoutEx.InnerException is TimeoutException)
        {
            // Por defecto, asumir que es persona
            return true;
        }
        catch (JsonException)
        {
            // Por defecto, asumir que es persona
            return true;
        }
        catch (Exception)
        {
            // Por defecto, asumir que es persona
            return true;
        }
    }

    /// <summary>
    /// Procesa la respuesta POST del servicio de catálogos para obtener planes
    /// </summary>
    private static async Task<(string responseContent, bool usarGetSinFiltro)> ProcesarRespuestaPostPlanesAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return (responseContent, false);
        }

        var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        // Si el error es 500 con "No se encontraron resultados", marcar para usar GET sin filtro
        if (EsErrorSinResultados(response, errorContent))
        {
            return (string.Empty, true);
        }

        // Para otros errores, lanzar excepción normalmente
        LanzarExcepcionErrorHttp(response, errorContent);
        return (string.Empty, false); // Nunca se alcanza, pero necesario para compilación
    }

    /// <summary>
    /// Verifica si el error es 500 con mensaje de "No se encontraron resultados"
    /// </summary>
    private static bool EsErrorSinResultados(HttpResponseMessage response, string errorContent)
    {
        return response.StatusCode == System.Net.HttpStatusCode.InternalServerError && 
               errorContent.Contains("No se encontraron resultados", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Lanza una excepción para errores HTTP del servicio de catálogos
    /// </summary>
    private static void LanzarExcepcionErrorHttp(
        HttpResponseMessage response, 
        string errorContent)
    {
        var exception = new InvalidOperationException(
            $"Error al consultar catálogo de planes: HTTP {(int)response.StatusCode}. " +
            $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
            $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
            $"Detalles: {errorContent}");
        throw exception;
    }

    /// <summary>
    /// Obtiene el contenido usando GET si es necesario (cuando POST falló)
    /// </summary>
    private static async Task<string> ObtenerContenidoConGetSiEsNecesarioAsync(
        HttpClient httpClient,
        bool usarGetSinFiltro,
        string responseContent,
        long idSponsor,
        CancellationToken cancellationToken)
    {
        if (!usarGetSinFiltro)
        {
            return responseContent;
        }

        var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
        
        if (!getResponse.IsSuccessStatusCode)
        {
            var getErrorContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Error al consultar catálogo de planes: HTTP {(int)getResponse.StatusCode}. " +
                $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
                $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
                $"Detalles: {getErrorContent}");
        }
        
        return await getResponse.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Deserializa la respuesta JSON del servicio de catálogos
    /// </summary>
    private static JsonElement DeserializarRespuestaPlanes(string responseContent)
    {
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            throw new InvalidOperationException(
                "El servicio de catálogos retornó una respuesta vacía. " +
                "Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente.");
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }
        catch (JsonException jsonEx)
        {
            throw new InvalidOperationException(
                $"Error al deserializar respuesta del catálogo de planes. " +
                $"El servicio de catálogos puede estar retornando un formato JSON inválido. " +
                $"Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente. " +
                $"Error: {jsonEx.Message}");
        }
    }

    /// <summary>
    /// Busca el tipo de plan en la respuesta JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnRespuesta(JsonElement planesResponse, int idPlan)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        return planesArray.HasValue ? BuscarTipoPlanEnArray(planesArray.Value, idPlan) : null;
    }

    /// <summary>
    /// Busca el plan usando GET sin filtro cuando POST no lo encontró
    /// </summary>
    private async Task<bool?> BuscarPlanConGetSinFiltroAsync(
        HttpClient httpClient,
        long idSponsor,
        int idPlan,
        CancellationToken cancellationToken)
    {
        var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
        
        if (!getResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var responseContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
        var planesResponse = DeserializarRespuestaPlanes(responseContent);
        return BuscarTipoPlanEnRespuesta(planesResponse, idPlan);
    }

    /// <summary>
    /// Convierte un código de catálogo de provincia a ID de Affinity
    /// Busca en el catálogo de Affinity usando el código (code) o nombre (name) y retorna el id numérico
    /// </summary>
    private async Task<int?> ConvertirCodigoProvinciaAIdAffinityAsync(
        string codigoProvincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoProvincia, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoProvincia, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();

            // Iterar sobre la lista de provincias
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            return BuscarProvinciaEnLista(respuesta.Datos, codigoNormalizado);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Busca una provincia en la lista de provincias del catálogo
    /// </summary>
    private static int? BuscarProvinciaEnLista(
        List<AffinityDtos.ProvinciaDto> provincias,
        string codigoNormalizado)
    {
        var provinciasEncontradas = new List<string>();
        var resultado = BusquedaListaAffinityHelper.BuscarEnLista(provincias, codigoNormalizado, true, provinciasEncontradas);
        
        // Si no se encontró por código/nombre exacto, intentar búsqueda flexible por nombre
        if (!resultado.HasValue)
        {
            foreach (var provincia in provincias)
            {
                var idAffinity = ConversionCodigosAffinityHelper.ConvertirIdLongAInt(provincia.Id);
                if (idAffinity.HasValue)
                {
                    var resultadoPorNombre = BusquedaListaAffinityHelper.BuscarProvinciaPorNombre(provincia.Name, codigoNormalizado, idAffinity.Value);
                    if (resultadoPorNombre.HasValue)
                    {
                        return resultadoPorNombre.Value;
                    }
                }
            }
        }
        
        return resultado;
    }


    /// <summary>
    /// Convierte un código de catálogo de ciudad a ID de Affinity
    /// Busca por código (code) o nombre (name) para mayor flexibilidad
    /// </summary>
    private async Task<int?> ConvertirCodigoCiudadAIdAffinityAsync(
        string codigoCiudad,
        int provinciaIdAffinity,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoCiudad, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoCiudad, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
                return null;

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();

            // Buscar por código o nombre
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            var resultado = BuscarCiudadEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Busca una ciudad en la lista de ciudades del catálogo
    /// </summary>
    private static int? BuscarCiudadEnLista(
        List<AffinityDtos.CiudadDto> ciudades,
        string codigoNormalizado)
    {
        var ciudadesEncontradas = new List<string>();
        return BusquedaListaAffinityHelper.BuscarEnLista(ciudades, codigoNormalizado, true, ciudadesEncontradas);
    }




    /// <summary>
    /// Convierte un código de catálogo de género a ID de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoGeneroAIdAffinityAsync(
        string codigoGenero,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoGenero))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();

            // Iterar sobre la lista de géneros
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long o double, pero Affinity espera int en los requests
            var resultado = BuscarGeneroEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Busca un género en la lista de géneros del catálogo
    /// </summary>
    private static int? BuscarGeneroEnLista(
        List<AffinityDtos.GeneroDto> generos,
        string codigoNormalizado)
    {
        return BusquedaListaAffinityHelper.BuscarEnLista(generos, codigoNormalizado, false, null);
    }






    /// <summary>
    /// Obtiene el IdAffinity del vendedor desde el servicio de usuarios
    /// NOTA: Actualmente no hay método gRPC disponible para obtener usuario por ID con IdAffinity
    /// Se retorna null y se usa un valor por defecto en el request
    /// </summary>
    private static Task<int?> ObtenerIdAffinityVendedorAsync()
    {
        // LIMITACIÓN CONOCIDA: No hay método gRPC disponible para obtener usuario por ID con IdAffinity.
        // El servicio de usuarios no expone este método actualmente. Se retorna null y se usará un valor por defecto (227).
        // Para resolver: Requiere actualización del proto de usuarios para incluir IdAffinity en la respuesta.
        return Task.FromResult<int?>(null);
    }

    /// <summary>
    /// Obtiene el IdAffinity de la zona desde el servicio de usuarios
    /// NOTA: El proto de ZonaRespuestaGrpc no incluye IdAffinity actualmente
    /// Se retorna null y se usa null en el request (campo opcional)
    /// </summary>
    private static Task<int?> ObtenerIdAffinityZonaAsync()
    {
        // LIMITACIÓN CONOCIDA: El proto de ZonaRespuestaGrpc no incluye IdAffinity actualmente.
        // El proto no expone este campo, por lo que se retorna null (el campo zonificacionId es opcional en el request).
        // Para resolver: Requiere actualización del proto de usuarios para incluir IdAffinity en ZonaRespuestaGrpc.
        return Task.FromResult<int?>(null);
    }

    // Método ObtenerDatosTelefono movido a IntervinienteHelper para eliminar duplicación

    /// <summary>
    /// Convierte un código de tipo de cuenta a ID de Affinity
    /// Retorna account_type_category_id (no account_type_id) según la estructura del catálogo de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoTipoCuentaAIdAffinityAsync(
        string? codigoTipoCuenta,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoCuenta))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoTipoCuenta.Trim().ToUpperInvariant();

            // Iterar sobre la lista de tipos de cuenta
            // El campo que debe usarse para Affinity es account_type_category_id (no account_type_id)
            foreach (var tipoCuenta in respuesta.Datos)
            {
                var resultado = TipoCuentaAffinityHelper.BuscarTipoCuentaEnCatalogo(tipoCuenta, codigoNormalizado);
                if (resultado.HasValue)
                {
                    return resultado.Value;
                }
            }

            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Método BuscarTipoCuentaEnCatalogo ahora se usa desde TipoCuentaAffinityHelper para eliminar duplicación



    /// <summary>
    /// Obtiene el código de identificación desde el catálogo de Affinity
    /// Busca el tipo de identificación por código o nombre y retorna el código de Affinity
    /// </summary>
    private async Task<string?> ObtenerCodigoIdentificacionDesdeCatalogoAsync(
        string? codigoTipoIdentificacion,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoIdentificacion))
        {
            return null;
        }

        try
        {
            var tiposIdentificacion = await ObtenerTiposIdentificacionDesdeCatalogoAsync(cancellationToken);
            if (tiposIdentificacion == null)
            {
                return null;
            }

            return CodigoIdentificacionHelper.BuscarCodigoIdentificacionEnLista(tiposIdentificacion, codigoTipoIdentificacion);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Obtiene la lista de tipos de identificación desde el catálogo
    /// </summary>
    private async Task<List<JsonElement>?> ObtenerTiposIdentificacionDesdeCatalogoAsync(CancellationToken cancellationToken)
    {
        var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposIdentificacionAsync<JsonElement>(cancellationToken);
        
        if (!respuesta.Exito || respuesta.Datos == null)
        {
            return null;
        }
        
        return respuesta.Datos;
    }

    /// <summary>
    /// Busca el código de identificación en la lista de tipos de identificación
    /// </summary>
    // Métodos BuscarCodigoIdentificacionEnLista, BuscarCodigoEnJsonElement y BuscarNombreEnJsonElement
    // ahora se usan desde CodigoIdentificacionHelper para eliminar duplicación


    /// <summary>
    /// Registra una persona en Affinity y retorna el número de certificado y el id de contrato
    /// </summary>
    private async Task<(string? NumeroCertificado, long? ContractId)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosClienteInfraestructura datosTitular,
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
            intervinienteFacturacion, clienteTitular, cancellationToken);
        
        var (codigoProvincia, codigoCiudad) = await PrepararDatosUbicacionAsync(
            intervinienteTitular, cancellationToken);
        
        var codigoGenero = NormalizacionCodigosAffinityHelper.PrepararDatosGenero(clienteTitular?.IdCatGenero);
        
        var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await ConvertirCodigosAIdsAffinityAsync(
            codigoProvincia, codigoCiudad, codigoGenero, cancellationToken);
        
        var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
        
        var (telefono, tipoTelefonoAcronimo, email) = await PrepararDatosContactoAsync(
            intervinienteTitular, intervinienteFacturacion, venta, cancellationToken);
        
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);
        var tipoCuentaIdAffinityNullable = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        var tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable ?? 0;
        
        ValidacionesAffinityHelper.ValidarDatosRequeridosPersona(datosTitular.FechaNacimiento);
        
        // Calcular idTipoCliente
        var idTipoCliente = venta.IdClienteTipoContratante == venta.IdClienteTipoTitular 
            ? ValoresAdicionales.IdTipoClienteMismoContratanteTitular 
            : ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
        
        // Obtener detailPlanIdAffinity (simplificado - este método legacy no debería usarse)
        var detailPlanIdAffinity = 0; // Valor por defecto para código legacy
        
        var datosUbicacion = new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity);
        var datosContacto = new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email);
        var datosMetodoPago = new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuenta ?? string.Empty);
        var datosVendedorZona = new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity);
        
        // Convertir DatosClienteInfraestructura a DatosClienteCore
        var datosTitularCore = DatosClienteMapperHelper.MapearAClienteCore(datosTitular);
        
        var datosRequest = new DatosRequestRegistrarPersona(
            datosTitularCore, generoIdAffinity, datosUbicacion, datosVendedorZona,
            intervinienteTitular, datosContacto, venta.IdPlan, datosMetodoPago, 
            detailPlanIdAffinity, idTipoPago, idTipoCliente);
        var registrarPersonaRequest = ConstruirRequestRegistrarPersona(datosRequest);
        
        var (numeroCertificado, contractId) = await EnviarRegistroPersonaAsync(
            registrarPersonaRequest, cancellationToken);
        
        return (numeroCertificado, contractId);
    }

    /// <summary>
    /// Obtiene el interviniente titular desde facturación o cliente titular
    /// </summary>
    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        CancellationToken cancellationToken)
    {
        if (intervinienteFacturacion != null)
        {
            return intervinienteFacturacion;
        }
        
        if (clienteTitular == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            clienteTitular.IdIntervinientes, cancellationToken);
        
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        return interviniente;
    }

    /// <summary>
    /// Prepara y normaliza los datos de ubicación (provincia y ciudad)
    /// </summary>
    private async Task<(string codigoProvincia, string codigoCiudad)> PrepararDatosUbicacionAsync(
        Interviniente intervinienteTitular,
        CancellationToken cancellationToken)
    {
        var codigoProvincia = await ConvertirCodigoProvinciaDesdeOriginalAsync(
            intervinienteTitular.IdCatProvincia, cancellationToken);
        
        var codigoCiudad = await ConvertirCodigoCiudadDesdeOriginalAsync(
            intervinienteTitular.IdCatCiudad, cancellationToken);
        
        NormalizacionCodigosAffinityHelper.AplicarValidacionesYFallbacksUbicacion(ref codigoProvincia, ref codigoCiudad);
        
        return (codigoProvincia, codigoCiudad);
    }

    /// <summary>
    /// Convierte un código de provincia original a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCodigoProvinciaDesdeOriginalAsync(
        string? codigoProvinciaOriginal,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(codigoProvinciaOriginal, out var guidProvincia))
        {
            return await ConvertirProvinciaDesdeGuidAsync(guidProvincia, cancellationToken);
        }
        
        if (int.TryParse(codigoProvinciaOriginal, out var idNumerico))
        {
            return await ConvertirProvinciaDesdeIdNumericoAsync(idNumerico, cancellationToken);
        }
        
        return NormalizacionCodigosAffinityHelper.NormalizarCodigoProvincia(codigoProvinciaOriginal);
    }

    /// <summary>
    /// Convierte un código de ciudad original a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCodigoCiudadDesdeOriginalAsync(
        string? codigoCiudadOriginal,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(codigoCiudadOriginal, out var guidCiudad))
        {
            return await ConvertirCiudadDesdeGuidAsync(guidCiudad, cancellationToken);
        }
        
        if (!string.IsNullOrWhiteSpace(codigoCiudadOriginal) && 
            int.TryParse(codigoCiudadOriginal, out var idNumericoCiudad))
        {
            return await ConvertirCiudadDesdeIdNumericoAsync(idNumericoCiudad, cancellationToken);
        }
        
        return codigoCiudadOriginal ?? string.Empty;
    }

    /// <summary>
    /// Convierte una provincia desde GUID a código de Affinity
    /// </summary>
    private async Task<string> ConvertirProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await _conversionCodigosAffinityServicio.ObtenerCodigoAffinityDesdeGuidAsync(guidProvincia, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return CodigosProvincia.Pic; // Valor por defecto
        }
        
        return NormalizacionCodigosAffinityHelper.ProcesarCodigoAffinity(codigoAffinity, NormalizacionCodigosAffinityHelper.NormalizarCodigoProvincia);
    }

    /// <summary>
    /// Convierte una provincia desde ID numérico a código de Affinity
    /// </summary>
    private async Task<string> ConvertirProvinciaDesdeIdNumericoAsync(
        int idNumerico,
        CancellationToken cancellationToken)
    {
        // Nota: ObtenerCodigoAffinityDesdeIdNumericoAsync no está disponible en IConversionCodigosAffinityServicio
        // Mantener implementación local por ahora
        var codigoAffinity = await ObtenerCodigoAffinityDesdeIdNumericoAsync(idNumerico, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return idNumerico.ToString();
        }
        
        return NormalizacionCodigosAffinityHelper.ProcesarCodigoAffinity(codigoAffinity, NormalizacionCodigosAffinityHelper.NormalizarCodigoProvincia);
    }

    /// <summary>
    /// Convierte una ciudad desde GUID a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken)
    {
        var codigoAffinityCiudad = await ObtenerCodigoAffinityDesdeGuidAsync(guidCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        return string.IsNullOrWhiteSpace(codigoAffinityCiudad) 
            ? string.Empty 
            : codigoAffinityCiudad;
    }

    /// <summary>
    /// Convierte una ciudad desde ID numérico a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCiudadDesdeIdNumericoAsync(
        int idNumericoCiudad,
        CancellationToken cancellationToken)
    {
        // Nota: ObtenerCodigoAffinityDesdeIdNumericoAsync no está disponible en IConversionCodigosAffinityServicio
        // Mantener implementación local por ahora
        var codigoAffinityCiudad = await ObtenerCodigoAffinityDesdeIdNumericoAsync(idNumericoCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        return string.IsNullOrWhiteSpace(codigoAffinityCiudad) 
            ? idNumericoCiudad.ToString() 
            : codigoAffinityCiudad;
    }


    /// <summary>
    /// Aplica validaciones y fallbacks para códigos de ubicación
    /// </summary>

    /// <summary>
    /// Obtiene el CodigoAffinity desde un GUID de IdCatalogoDetalles consultando el catálogo completo
    /// </summary>
    private async Task<string?> ObtenerCodigoAffinityDesdeGuidAsync(
        Guid idCatalogoDetalles,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que coincida con el GUID
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.IdCatalogoDetalles == idCatalogoDetalles && d.Activo);

            if (detalle == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(detalle.CodigoAffinity))
            {
                return null;
            }

            return detalle.CodigoAffinity;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (RpcException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Obtiene el CodigoAffinity desde un ID numérico consultando el catálogo completo
    /// Busca en el catálogo por el código que coincida con el ID numérico
    /// </summary>
    private async Task<string?> ObtenerCodigoAffinityDesdeIdNumericoAsync(
        int idNumerico,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que tenga el código que coincida con el ID numérico
            // El código puede ser el ID numérico como string
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.Activo && (d.Codigo == idNumerico.ToString() || d.Codigo == idNumerico.ToString("D")));

            if (detalle == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(detalle.CodigoAffinity))
            {
                return null;
            }

            return detalle.CodigoAffinity;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (RpcException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Convierte códigos de catálogo a IDs de Affinity desde los catálogos de Affinity
    /// </summary>
    private async Task<(int provinciaId, int ciudadId, int generoId)> ConvertirCodigosAIdsAffinityAsync(
        string codigoProvincia,
        string codigoCiudad,
        string codigoGenero,
        CancellationToken cancellationToken)
    {
        var provinciaId = await ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia, cancellationToken);
        ValidacionesAffinityHelper.ValidarConversionExitosa(provinciaId, codigoProvincia, "provincia");

        var ciudadId = await ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad, provinciaId.Value, cancellationToken);
        ValidacionesAffinityHelper.ValidarConversionExitosa(ciudadId, codigoCiudad, "ciudad");

        var generoId = await ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero, cancellationToken);
        ValidacionesAffinityHelper.ValidarConversionExitosa(generoId, codigoGenero, "género");

        return (provinciaId.Value, ciudadId.Value, generoId.Value);
    }


    /// <summary>
    /// Obtiene los IDs de vendedor y zona de Affinity
    /// </summary>
    private static async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync()
    {
        var vendedorIdNullable = await ObtenerIdAffinityVendedorAsync();
        var vendedorId = vendedorIdNullable ?? ObtenerVendedorIdConFallback();

        var zonificacionId = await ObtenerIdAffinityZonaAsync();
        return (vendedorId, zonificacionId);
    }

    /// <summary>
    /// Obtiene el ID del vendedor con fallback si no se pudo obtener desde el servicio
    /// </summary>
    private static int ObtenerVendedorIdConFallback()
    {
        return ValoresAdicionales.VendedorIdAffinityFallback;
    }

    /// <summary>
    /// Prepara los datos de contacto (teléfono y email)
    /// </summary>
    private async Task<(string telefono, string tipoTelefonoAcronimo, string email)> PrepararDatosContactoAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var (telefono, tipoTelefonoAcronimo, _) = IntervinienteHelper.ObtenerDatosTelefono(intervinienteTitular);
        
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await _configuracionAffinity.ObtencionEmailContactoServicio.ObtenerEmailDesdeContactosAsync(venta.IdClienteTipoTitular, cancellationToken);
        }
        
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {venta.IdClienteTipoTitular}");
        }
        
        return (telefono, tipoTelefonoAcronimo, email);
    }

    /// <summary>
    /// Valida que todos los datos requeridos para registrar persona estén presentes
    /// </summary>


    /// <summary>
    /// Construye el request para registrar persona en Affinity
    /// </summary>
    private static object ConstruirRequestRegistrarPersona(DatosRequestRegistrarPersona datos)
    {
        // Obtener dirección del interviniente, usar string vacío si está vacía
        var direccion = datos.IntervinienteTitular.Direccion ?? string.Empty;

        return new
        {
            codigoIdentificacion = datos.DatosTitular.TipoIdentificacion ?? "CED",
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            generoId = datos.GeneroId,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datos.DatosUbicacion.ProvinciaId,
            vendedorId = datos.DatosVendedorZona.VendedorId,
            zonificacionId = datos.DatosVendedorZona.ZonificacionId,
            ciudadId = datos.DatosUbicacion.CiudadId,
            direccion = direccion,
            telefono = datos.DatosContacto.Telefono,
            tipoTelefonoAcronimo = datos.DatosContacto.TipoTelefonoAcronimo,
            email = datos.DatosContacto.Email,
            detallePlanId = datos.IdPlan,
            tipoCuentaId = datos.DatosMetodoPago.TipoCuentaId,
            numeroCuenta = datos.DatosMetodoPago.NumeroCuenta,
            aceptacionDigital = true,
            titular = (object?)null
        };
    }


    /// <summary>
    /// Envía la petición para registrar persona en Affinity y procesa la respuesta usando gRPC
    /// </summary>
    private async Task<(string? numeroCertificado, long? contractId)> EnviarRegistroPersonaAsync(
        object registrarPersonaRequest,
        CancellationToken cancellationToken)
    {
        var jsonBody = JsonSerializer.Serialize(registrarPersonaRequest, JsonOptionsCaseInsensitive);
        
        var respuestaGrpc = await _grpcClientes.CatalogosGrpcClient.RegistrarPersonaAsync(jsonBody, cancellationToken);

        if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
        {
            throw new InvalidOperationException(
                $"Error al registrar persona en Affinity: {respuestaGrpc.Mensaje}");
        }

        var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson, JsonOptionsCaseInsensitive);

        return RespuestaAffinityHelper.ExtraerDatosRespuesta(respuesta);
    }

    /// <summary>
    /// Registra bienes en Affinity y retorna el número de certificado y el id de contrato
    /// </summary>
    private async Task<(string? NumeroCertificado, long? ContractId)> RegistrarBienesEnAffinityAsync(
        Venta venta,
        DatosClienteInfraestructura datosTitular,
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
            intervinienteFacturacion, clienteTitular, cancellationToken);
        var inmueble = await ObtenerInmuebleDeVentaAsync(venta.IdVentas, cancellationToken);
        
        var (codigoProvincia, codigoCiudad) = await NormalizarCodigosUbicacionAsync(
            inmueble, intervinienteTitular, cancellationToken);
        var (provinciaIdAffinity, ciudadIdAffinity) = await ConvertirCodigosUbicacionAIdsAsync(
            codigoProvincia, codigoCiudad, cancellationToken);
        var vendedorIdAffinity = await _configuracionAffinity.ObtencionVendedorAffinityServicio.ObtenerVendedorIdAffinityConFallbackAsync(cancellationToken);
        var (telefono, tipoTelefonoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(intervinienteTitular);
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await _configuracionAffinity.ObtencionEmailContactoServicio.ObtenerEmailDesdeContactosAsync(venta.IdClienteTipoTitular, cancellationToken);
        }
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {venta.IdClienteTipoTitular}");
        }
        var direccion = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
        var (_, _, tipoCuentaIdAffinity) = await PrepararDatosMetodoPagoParaBienesAsync(
            metodoPagoActivo, cancellationToken);
        var codigoIdentificacion = ValoresAdicionales.Cedula;
        if (!string.IsNullOrWhiteSpace(datosTitular.TipoIdentificacion))
        {
            var codigoObtenido = await ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            if (!string.IsNullOrWhiteSpace(codigoObtenido))
            {
                codigoIdentificacion = codigoObtenido;
            }
        }
        var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
        var tieneCoberturaContenido = true; // Por defecto, los bienes tienen cobertura de contenido


        // Obtener detailPlanIdAffinity (simplificado - este método legacy no debería usarse)
        var detailPlanIdAffinity = 0; // Valor por defecto para código legacy
        
        // Convertir DatosClienteInfraestructura a DatosClienteCore
        var datosTitularCore = DatosClienteMapperHelper.MapearAClienteCore(datosTitular);
        
        var datosRequest = new DatosRequestRegistrarPropiedad(
            datosTitularCore, venta, provinciaIdAffinity, ciudadIdAffinity, vendedorIdAffinity,
            tipoCuentaIdAffinity, tieneCoberturaContenido, tieneCoberturaEstructura,
            estructuraId, nombreNegocio, direccion, email, telefono, tipoTelefonoId,
            inmueble, codigoIdentificacion, detailPlanIdAffinity);
        var registrarPropiedadRequest = await ConstruirRequestRegistrarPropiedadAsync(
            datosRequest, cancellationToken);

        return await EnviarRegistroPropiedadAsync(
            registrarPropiedadRequest, cancellationToken);
    }

    /// <summary>
    /// Valida que la configuración de catálogos esté disponible
    /// </summary>
    private void ValidarConfiguracionCatalogos()
    {
        var catalogosBaseUrl = _configuracionAffinity.Configuration[ValoresConstantes.CatalogosApiBaseUrl];
        if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
        {
            throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
        }
    }

    /// <summary>
    /// Obtiene el inmueble de la venta
    /// </summary>
    private async Task<Inmueble> ObtenerInmuebleDeVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var inmuebles = await _repositorios.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas, cancellationToken);
        
        if (inmuebles == null || inmuebles.Count == 0)
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: no se encontraron inmuebles para la venta {idVentas}. " +
                $"Los datos de dirección del bien deben venir de la tabla Ventas.Inmuebles.");
        }

        return inmuebles.FirstOrDefault(i => i.Activo) ?? inmuebles[0];
    }


    /// <summary>
    /// Normaliza los códigos de provincia y ciudad
    /// </summary>
    private async Task<(string codigoProvincia, string codigoCiudad)> NormalizarCodigosUbicacionAsync(
        Inmueble inmueble,
        Interviniente intervinienteTitular,
        CancellationToken cancellationToken)
    {
        var codigoProvincia = await ConvertirCodigoProvinciaDesdeOriginalAsync(
            inmueble.IdCatProvincia, cancellationToken);
        
        // Para bienes: la ciudad DEBE venir del INMUEBLE, no del interviniente
        var codigoCiudadOriginal = inmueble.IdCatCiudad;
        
        if (string.IsNullOrWhiteSpace(codigoCiudadOriginal))
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: la ciudad es requerida y DEBE venir del INMUEBLE. " +
                $"IdCatCiudad del inmueble: 'null' o vacío. " +
                $"IdCatCiudad del interviniente: '{intervinienteTitular.IdCatCiudad ?? "null"}' (no se usa como fallback para bienes).");
        }
        
        var codigoCiudad = await ConvertirCodigoCiudadDesdeOriginalAsync(
            codigoCiudadOriginal, cancellationToken);
        
        // Validación y fallback para Pichincha
        if (codigoProvincia == CodigosProvincia.Pic && 
            (string.IsNullOrWhiteSpace(codigoCiudad) || 
             codigoCiudad.Equals(ValoresConstantes.NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: la ciudad es requerida y DEBE venir del INMUEBLE. " +
                $"IdCatCiudad del inmueble: '{codigoCiudadOriginal ?? "null"}' (no se pudo obtener un código válido).");
        }

        return (codigoProvincia, codigoCiudad);
    }

    /// <summary>
    /// Convierte códigos de ubicación a IDs de Affinity
    /// </summary>
    private async Task<(int provinciaIdAffinity, int ciudadIdAffinity)> ConvertirCodigosUbicacionAIdsAsync(
        string codigoProvincia,
        string codigoCiudad,
        CancellationToken cancellationToken)
    {
        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoProvincia, out _))
        {
            throw new InvalidOperationException(
                $"No se puede convertir un GUID de provincia directamente a ID de Affinity. " +
                $"El GUID '{codigoProvincia}' debe convertirse primero a CodigoAffinity consultando el catálogo 'PROVINCIAS'. " +
                $"Verifique que el servicio ConversionCodigosAffinityServicio.ObtenerCodigoAffinityDesdeGuidAsync esté funcionando correctamente.");
        }

        var provinciaIdAffinityNullable = await ConvertirCodigoProvinciaAIdAffinityAsync(
            codigoProvincia, cancellationToken);
        
        if (!provinciaIdAffinityNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo. " +
                $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose y accesible.");
        }

        var provinciaIdAffinity = provinciaIdAffinityNullable.Value;

        var ciudadIdAffinityNullable = await ConvertirCodigoCiudadAIdAffinityAsync(
            codigoCiudad, provinciaIdAffinity, cancellationToken);
        
        if (!ciudadIdAffinityNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        return (provinciaIdAffinity, ciudadIdAffinityNullable.Value);
    }



    /// <summary>
    /// Obtiene email con fallback
    /// </summary>


    /// <summary>
    /// Prepara datos de método de pago para bienes
    /// </summary>
    private async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaIdAffinity)> PrepararDatosMetodoPagoParaBienesAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var (_, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido");
        }

        var tipoCuentaIdAffinityNullable = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        int tipoCuentaIdAffinity;
        
        if (!tipoCuentaIdAffinityNullable.HasValue)
        {
            throw new InvalidOperationException($"No se puede convertir el tipo de cuenta '{tipoCuenta}' a ID de Affinity");
        }
        else
        {
            tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable.Value;
        }

        return (tipoCuenta, numeroCuenta, tipoCuentaIdAffinity);
    }

    /// <summary>
    /// Obtiene código de identificación con fallback
    /// </summary>




    /// <summary>
    /// Obtiene los IDs de materiales de estructura desde DetalleEstructura
    /// Mapea los booleanos del DetalleEstructura a los IDs correspondientes del catálogo de Affinity
    /// </summary>
    private async Task<List<int>> ObtenerMaterialesEstructuraDesdeDetalleAsync(
        string? detalleEstructuraJson,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(detalleEstructuraJson))
        {
            return new List<int>();
        }

        var detalleEstructura = DetalleEstructuraHelper.Deserializar(detalleEstructuraJson);
        if (detalleEstructura == null || detalleEstructura.Count == 0)
        {
            return new List<int>();
        }

        try
        {
            var materialesCatalogo = await ObtenerCatalogoMaterialesAsync(cancellationToken);
            if (materialesCatalogo == null || materialesCatalogo.Count == 0)
            {
                return new List<int>();
            }

            var materialesIds = MaterialesEstructuraHelper.MapearMaterialesDesdeDetalleEstructura(
                detalleEstructura, 
                materialesCatalogo, 
                _loggerEventGrid);
            
            if (materialesIds.Count == 0)
            {
                return new List<int>();
            }

            var materialesIdsOrdenados = materialesIds.OrderBy(id => id).ToList();
            return materialesIdsOrdenados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener materiales de estructura desde DetalleEstructura",
                ex);
            return new List<int>();
        }
    }

    /// <summary>
    /// Obtiene el catálogo de materiales desde Affinity vía gRPC
    /// </summary>
    private async Task<List<MaterialCatalogoDto>?> ObtenerCatalogoMaterialesAsync(CancellationToken cancellationToken)
    {
        var respuestaCatalogo = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoAsync<List<MaterialCatalogoDto>>(
            "materialesPyme",
            null,
            cancellationToken);

        if (respuestaCatalogo.Exito && respuestaCatalogo.Datos != null && respuestaCatalogo.Datos.Count > 0)
        {
            return respuestaCatalogo.Datos;
        }

        var materialesCatalogo = await ObtenerCatalogoMaterialesDesdeJsonAsync(cancellationToken);
        
        return materialesCatalogo;
    }

    /// <summary>
    /// Intenta obtener el catálogo de materiales desde JSON raw cuando la respuesta directa falla
    /// </summary>
    private async Task<List<MaterialCatalogoDto>?> ObtenerCatalogoMaterialesDesdeJsonAsync(CancellationToken cancellationToken)
    {
        var respuestaRaw = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoAsync(
            "materialesPyme",
            null,
            cancellationToken);

        if (!respuestaRaw.Exito || string.IsNullOrWhiteSpace(respuestaRaw.DatosJson))
        {
            return null;
        }

        return MaterialesEstructuraHelper.DeserializarCatalogoMaterialesDesdeJson(
            respuestaRaw.DatosJson,
            _loggerEventGrid);
    }

    /// <summary>
    /// Construye el request para registrar propiedad
    /// Todos los datos de dirección, calles y demás campos del inmueble se toman de la tabla Inmuebles
    /// </summary>
    private async Task<object> ConstruirRequestRegistrarPropiedadAsync(
        DatosRequestRegistrarPropiedad datos,
        CancellationToken cancellationToken)
    {
        // Obtener materiales de estructura desde DetalleEstructura
        var materialesEstructura = await ObtenerMaterialesEstructuraDesdeDetalleAsync(
            datos.Inmueble.DetalleEstructura,
            cancellationToken);

        // Construir sucursal con TODOS los datos del INMUEBLE (no del interviniente)
        var sucursal = new
        {
            ciudadId = datos.CiudadIdAffinity,
            direccion = datos.Direccion, // Dirección completa construida desde inmueble
            porcentajeContenido = datos.TieneCoberturaContenido ? (decimal?)100 : null,
            porcentajeEstructura = datos.TieneCoberturaEstructura ? (decimal?)100 : null,
            // Todos los campos de dirección del INMUEBLE
            callePrincipal = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            calleSecundaria = !string.IsNullOrWhiteSpace(datos.Inmueble.CalleSecundaria) ? datos.Inmueble.CalleSecundaria : null,
            sector = !string.IsNullOrWhiteSpace(datos.Inmueble.Sector) ? datos.Inmueble.Sector : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            informacionAdicional = ConstruirInformacionAdicionalInmueble(datos.Inmueble),
            // Materiales de estructura obtenidos desde DetalleEstructura
            materialesEstructura = materialesEstructura
        };

        return new
        {
            codigoIdentificacion = datos.CodigoIdentificacion,
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            vendedorId = datos.VendedorIdAffinity,
            detallePlanId = datos.Venta.IdPlan,
            provinciaId = datos.ProvinciaIdAffinity,
            ciudadId = datos.CiudadIdAffinity,
            tipoCuentaId = datos.TipoCuentaIdAffinity,
            tieneCoberturaContenido = datos.TieneCoberturaContenido,
            tieneCoberturaEstructura = datos.TieneCoberturaEstructura,
            estructuraId = datos.EstructuraIdValor,
            nombreNegocio = datos.NombreNegocioValor,
            direccion = datos.Direccion, // Dirección completa construida desde inmueble
            email = datos.Email,
            cuentaOnlineId = (int?)null,
            anoConstruccion = datos.Inmueble.AnioConstruccion?.ToString(),
            numeroPisos = datos.Inmueble.NumeroPisos,
            telefono = datos.Telefono,
            tipoTelefonoId = datos.TipoTelefonoId,
            // Campos de dirección del INMUEBLE en el request principal
            callesPrincipales = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            facturacion = (object?)null,
            // Sucursal con TODOS los datos del INMUEBLE
            sucursales = new[] { sucursal }
        };
    }

    /// <summary>
    /// Construye la información adicional del inmueble combinando campos adicionales
    /// </summary>
    private static string? ConstruirInformacionAdicionalInmueble(Inmueble inmueble)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partes.Add($"Conjunto: {inmueble.NombreConjunto.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partes.Add($"Manzana: {inmueble.NumeroManzana.Trim()}");
        }

        if (inmueble.DistanciaMarMetros.HasValue)
        {
            partes.Add($"Distancia al mar: {inmueble.DistanciaMarMetros.Value} metros");
        }

        if (inmueble.EsRegionInsular == true)
        {
            partes.Add("Región Insular");
        }

        if (inmueble.EsZonaUrbana.HasValue)
        {
            partes.Add(inmueble.EsZonaUrbana.Value ? "Zona Urbana" : "Zona Rural");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.Observaciones))
        {
            partes.Add($"Observaciones: {inmueble.Observaciones.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.DetalleEstructura))
        {
            partes.Add($"Detalle Estructura: {inmueble.DetalleEstructura.Trim()}");
        }

        return partes.Count > 0 ? string.Join("; ", partes) : null;
    }

    /// <summary>
    /// Envía el request para registrar propiedad y procesa la respuesta
    /// <summary>
    /// Envía la petición para registrar propiedad en Affinity y procesa la respuesta usando gRPC
    /// </summary>
    private async Task<(string? numeroCertificado, long? contractId)> EnviarRegistroPropiedadAsync(
        object registrarPropiedadRequest,
        CancellationToken cancellationToken)
    {
        var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest, JsonOptionsCaseInsensitive);
        
        var respuestaGrpc = await _grpcClientes.CatalogosGrpcClient.RegistrarPropiedadAsync(jsonBody, cancellationToken);

        if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
        {
            throw new InvalidOperationException(
                $"Error al registrar propiedad en Affinity: {respuestaGrpc.Mensaje}");
        }

        var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson, JsonOptionsCaseInsensitive);

        return RespuestaAffinityHelper.ExtraerDatosRespuesta(respuesta);
    }

}

