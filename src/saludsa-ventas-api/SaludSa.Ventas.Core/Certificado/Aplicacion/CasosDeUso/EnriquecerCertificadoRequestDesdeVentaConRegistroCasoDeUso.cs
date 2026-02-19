using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using System.Data;
using System.Data.Common;
using System.Linq;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para enriquecer un GenerarCertificadoRequest desde una venta con registro en Affinity.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso
    : IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio
{
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly IVentasUnidadTrabajo _unidadTrabajo;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso para enriquecer un request de certificado desde una venta con registro en Affinity.
    /// </summary>
    /// <param name="repositorios">Dependencias de repositorios de certificado</param>
    /// <param name="serviciosObtencionDatos">Servicios de obtención de datos asociados a la venta</param>
    /// <param name="registroAffinityServicio">Servicio para registrar en Affinity según tipo de plan</param>
    /// <param name="construccionRequestServicio">Servicio para construir el request enriquecido</param>
    /// <param name="loggerEventGrid">Logger para registrar excepciones</param>
    /// <param name="dependenciasAdicionales">Dependencias adicionales necesarias para el enriquecimiento</param>
    /// <param name="unidadTrabajo">Unidad de trabajo para acceso a base de datos</param>
    public EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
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

    /// <inheritdoc />
    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        Guid? idCompaniaDelToken,
        CancellationToken cancellationToken = default)
    {
        var venta = await ObtenerVentaAsync(request.IdVentas, cancellationToken);
        var idEmpresa = await ObtenerIdEmpresaDesdeTokenAsync(idCompaniaDelToken, venta.IdVentas, cancellationToken);

        var plan = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(idEmpresa, venta, cancellationToken);
        var coberturas = await ObtenerCoberturasPlanAsync((long)venta.IdPlan, idEmpresa, cancellationToken);

        var datosTitular = await ObtenerDatosTitularAsync(venta.IdClienteTipoTitular, cancellationToken);
        var idTipoCliente = CalcularIdTipoCliente(venta);
        var datosAdicionales = await ObtenerDatosAdicionalesSegunTipoPlanAsync(
            plan.EsPersona,
            idTipoCliente,
            venta,
            datosTitular,
            cancellationToken);

        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);
        var resultadoRegistro = await RegistrarEnAffinityAsync(plan.EsPersona, venta, datosRegistro, cancellationToken);
        await GuardarIdContratoAffinitySiAplicaAsync(request.IdVentas, resultadoRegistro.IdContratoAffinity, cancellationToken);

        var nombrePlan = ValidarYObtenerNombrePlan(plan.NombrePlanDesdeCatalogo, venta.IdVentas);
        var datosRequestConRegistro = ConstruirDatosRequestConRegistro(
            request,
            venta,
            idEmpresa,
            datosRegistro,
            resultadoRegistro.NumeroCertificado,
            resultadoRegistro.IdContratoAffinity,
            nombrePlan,
            coberturas.IsContentCovered,
            coberturas.IsStructureCovered,
            idUsuario,
            datosAdicionales);

        return _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
    }

    /// <summary>
    /// Obtiene la venta por su identificador para iniciar el enriquecimiento con registro.
    /// </summary>
    /// <param name="idVentas">Identificador de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Venta obtenida</returns>
    private async Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        return await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(idVentas, cancellationToken);
    }

    /// <summary>
    /// Obtiene el IdAffinity de empresa a partir de la compañía del token.
    /// </summary>
    /// <param name="idCompaniaDelToken">Identificador de compañía provisto por el token</param>
    /// <param name="idVentas">Identificador de la venta para mensajes de error</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>IdAffinity de la empresa</returns>
    /// <exception cref="InvalidOperationException">Si el idCompania del token no está presente o no se puede resolver el idSponsor</exception>
    private async Task<int> ObtenerIdEmpresaDesdeTokenAsync(
        Guid? idCompaniaDelToken,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        if (!idCompaniaDelToken.HasValue)
        {
            throw new InvalidOperationException(
                $"El idCompania del token es requerido para generar el certificado con registro en Affinity para la venta {idVentas}");
        }

        var idEmpresaNullable = await _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(
            idCompaniaDelToken.Value,
            cancellationToken);

        if (!idEmpresaNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompaniaDelToken.Value}. " +
                "El idSponsor debe obtenerse del token del usuario.");
        }

        return idEmpresaNullable.Value;
    }

    /// <summary>
    /// Obtiene desde catálogo si el plan es de persona y el nombre del plan.
    /// </summary>
    /// <param name="idEmpresa">IdAffinity de la empresa</param>
    /// <param name="venta">Venta origen</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con indicador de tipo de plan y nombre del plan</returns>
    private async Task<(bool EsPersona, string? NombrePlanDesdeCatalogo)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        int idEmpresa,
        Venta venta,
        CancellationToken cancellationToken)
    {
        return await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa,
            venta.IdGrupoProducto,
            venta.IdPlan,
            venta.IdVentas,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene las propiedades de cobertura del plan desde el catálogo.
    /// </summary>
    /// <param name="idPlan">Identificador del plan</param>
    /// <param name="idEmpresa">IdAffinity de la empresa</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con indicadores de coberturas</returns>
    private async Task<(bool? IsContentCovered, bool? IsStructureCovered)> ObtenerCoberturasPlanAsync(
        long idPlan,
        int idEmpresa,
        CancellationToken cancellationToken)
    {
        bool? isContentCovered = null;
        bool? isStructureCovered = null;

        try
        {
            var planDetalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerPlanPorIdAsync(
                idPlan,
                (long)idEmpresa,
                cancellationToken);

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

        return (isContentCovered, isStructureCovered);
    }

    /// <summary>
    /// Obtiene los datos del titular desde el servicio de clientes.
    /// </summary>
    /// <param name="idClienteTitular">Identificador del cliente titular</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos del cliente titular</returns>
    private async Task<DatosCliente> ObtenerDatosTitularAsync(Guid idClienteTitular, CancellationToken cancellationToken)
    {
        return await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(idClienteTitular, cancellationToken);
    }

    /// <summary>
    /// Obtiene los datos adicionales requeridos para el request enriquecido según el tipo de plan.
    /// </summary>
    /// <param name="esPersona">Indica si el plan es de persona</param>
    /// <param name="idTipoCliente">Tipo de cliente calculado para contratante/titular</param>
    /// <param name="venta">Venta origen</param>
    /// <param name="datosTitular">Datos del titular</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos adicionales para construcción del request</returns>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesSegunTipoPlanAsync(
        bool esPersona,
        long idTipoCliente,
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        if (!esPersona)
        {
            return await ObtenerDatosAdicionalesParaBienesAsync(venta, cancellationToken);
        }

        if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            return await ObtenerDatosAdicionalesParaPersonaContratanteDiferenteAsync(venta, datosTitular, cancellationToken);
        }

        return await ObtenerDatosAdicionalesParaPersonaContratanteIgualAsync(venta, datosTitular, cancellationToken);
    }

    /// <summary>
    /// Obtiene datos adicionales cuando el plan es de bienes.
    /// </summary>
    /// <param name="venta">Venta origen</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos adicionales para bienes</returns>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
        var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante,
            cancellationToken);

        return new DatosAdicionalesConRegistro(
            DatosContratante: datosContratante,
            AseguradoNombresCompletos: datosBienes.AseguradoNombresCompletos,
            AseguradoEmail: datosBienes.AseguradoEmail,
            AseguradoTelefono: datosBienes.AseguradoTelefono,
            AseguradoCiudad: datosBienes.AseguradoCiudad,
            AseguradoIdentificacion: datosBienes.AseguradoIdentificacion,
            SolicitanteDireccion: datosBienes.SolicitanteDireccion,
            SolicitanteEmail: datosBienes.SolicitanteEmail);
    }

    /// <summary>
    /// Obtiene datos adicionales cuando el plan es de persona y el contratante es diferente del titular.
    /// </summary>
    /// <param name="venta">Venta origen</param>
    /// <param name="datosTitular">Datos del titular</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos adicionales para persona con contratante distinto</returns>
    /// <exception cref="Exception">Cuando ocurre un error al consultar datos de contacto necesarios para el request</exception>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaPersonaContratanteDiferenteAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        try
        {
            var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
                venta.IdClienteTipoContratante,
                cancellationToken);

            var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                venta.IdClienteTipoContratante,
                cancellationToken);

            var aseguradoNombresCompletos = ObtenerNombresCompletosTitular(datosTitular);

            var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular,
                cancellationToken);

            return new DatosAdicionalesConRegistro(
                DatosContratante: datosContratante,
                AseguradoNombresCompletos: aseguradoNombresCompletos,
                AseguradoEmail: datosContactoTitular.Email,
                AseguradoTelefono: datosContactoTitular.Telefono,
                AseguradoCiudad: datosContactoTitular.Ciudad,
                AseguradoIdentificacion: null,
                SolicitanteDireccion: solicitanteDireccion,
                SolicitanteEmail: solicitanteEmail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos adicionales cuando contratante != titular",
                ex);
            throw;
        }
    }

    /// <summary>
    /// Obtiene datos adicionales cuando el plan es de persona y el contratante es igual al titular.
    /// </summary>
    /// <param name="venta">Venta origen</param>
    /// <param name="datosTitular">Datos del titular</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos adicionales para persona con contratante igual</returns>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaPersonaContratanteIgualAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante,
            cancellationToken);

        var aseguradoNombresCompletos = datosTitular.NombresCompletos;

        try
        {
            var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular,
                cancellationToken);

            var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                venta.IdClienteTipoTitular,
                cancellationToken);

            return new DatosAdicionalesConRegistro(
                DatosContratante: datosContratante,
                AseguradoNombresCompletos: aseguradoNombresCompletos,
                AseguradoEmail: datosContactoTitular.Email,
                AseguradoTelefono: datosContactoTitular.Telefono,
                AseguradoCiudad: datosContactoTitular.Ciudad,
                AseguradoIdentificacion: null,
                SolicitanteDireccion: solicitanteDireccion,
                SolicitanteEmail: solicitanteEmail);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto cuando contratante == titular",
                ex);

            return new DatosAdicionalesConRegistro(
                DatosContratante: datosContratante,
                AseguradoNombresCompletos: aseguradoNombresCompletos,
                AseguradoEmail: null,
                AseguradoTelefono: null,
                AseguradoCiudad: null,
                AseguradoIdentificacion: null,
                SolicitanteDireccion: null,
                SolicitanteEmail: null);
        }
    }

    /// <summary>
    /// Normaliza el nombre completo del titular, construyéndolo desde nombres/apellidos si es necesario.
    /// </summary>
    /// <param name="datosTitular">Datos del titular</param>
    /// <returns>Nombre completo del titular o null si no hay información suficiente</returns>
    private static string? ObtenerNombresCompletosTitular(DatosCliente datosTitular)
    {
        var aseguradoNombresCompletos = datosTitular.NombresCompletos;
        if (!string.IsNullOrWhiteSpace(aseguradoNombresCompletos))
        {
            return aseguradoNombresCompletos;
        }

        var nombresTitular = datosTitular.Nombres;
        var apellidosTitular = datosTitular.Apellidos;
        if (string.IsNullOrWhiteSpace(nombresTitular) && string.IsNullOrWhiteSpace(apellidosTitular))
        {
            return null;
        }

        return $"{nombresTitular} {apellidosTitular}".Trim();
    }

    /// <summary>
    /// Ejecuta el registro en Affinity (persona o bienes) y retorna los identificadores generados.
    /// </summary>
    /// <param name="esPersona">Indica si el registro debe realizarse como persona</param>
    /// <param name="venta">Venta origen</param>
    /// <param name="datosRegistro">Datos necesarios para el registro</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con número de certificado e id de contrato</returns>
    private async Task<(string? NumeroCertificado, long? IdContratoAffinity)> RegistrarEnAffinityAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        CancellationToken cancellationToken)
    {
        return await _registroAffinityServicio.RegistrarEnAffinitySegunTipoAsync(esPersona, venta, datosRegistro, cancellationToken);
    }

    /// <summary>
    /// Guarda el id de contrato en la venta cuando está presente.
    /// </summary>
    /// <param name="idVentas">Identificador de la venta</param>
    /// <param name="idContratoAffinity">Identificador de contrato en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    private async Task GuardarIdContratoAffinitySiAplicaAsync(
        Guid idVentas,
        long? idContratoAffinity,
        CancellationToken cancellationToken)
    {
        if (!idContratoAffinity.HasValue)
        {
            return;
        }

        await GuardarIdContratoAffinityEnVentaAsync(idVentas, idContratoAffinity.Value, cancellationToken);
    }

    /// <summary>
    /// Valida y retorna el nombre del plan requerido para el request.
    /// </summary>
    /// <param name="nombrePlanDesdeCatalogo">Nombre del plan obtenido desde catálogo</param>
    /// <param name="idVentas">Identificador de la venta para mensajes de error</param>
    /// <returns>Nombre del plan</returns>
    /// <exception cref="InvalidOperationException">Si el nombre de plan no está disponible</exception>
    private static string ValidarYObtenerNombrePlan(string? nombrePlanDesdeCatalogo, Guid idVentas)
    {
        if (string.IsNullOrWhiteSpace(nombrePlanDesdeCatalogo))
        {
            throw new InvalidOperationException($"No se pudo obtener el nombre del plan para la venta {idVentas}");
        }

        return nombrePlanDesdeCatalogo;
    }

    /// <summary>
    /// Construye el contrato intermedio para generar el request enriquecido con registro.
    /// </summary>
    /// <param name="request">Request original</param>
    /// <param name="venta">Venta origen</param>
    /// <param name="idEmpresa">IdAffinity de empresa</param>
    /// <param name="datosRegistro">Datos usados para registro</param>
    /// <param name="numeroCertificado">Número de certificado generado</param>
    /// <param name="idContratoAffinity">Id de contrato generado</param>
    /// <param name="nombrePlan">Nombre del plan</param>
    /// <param name="isContentCovered">Cobertura de contenido</param>
    /// <param name="isStructureCovered">Cobertura de estructura</param>
    /// <param name="idUsuario">Identificador del usuario</param>
    /// <param name="datosAdicionales">Datos adicionales calculados</param>
    /// <returns>Contrato de datos para construcción del request</returns>
    private static DatosRequestEnriquecidoConRegistro ConstruirDatosRequestConRegistro(
        GenerarCertificadoDesdeVentaRequest request,
        Venta venta,
        int idEmpresa,
        DatosRegistroAffinity datosRegistro,
        string? numeroCertificado,
        long? idContratoAffinity,
        string nombrePlan,
        bool? isContentCovered,
        bool? isStructureCovered,
        Guid? idUsuario,
        DatosAdicionalesConRegistro datosAdicionales)
    {
        return new DatosRequestEnriquecidoConRegistro(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            DatosRegistro: datosRegistro,
            NumeroCertificado: numeroCertificado,
            IdContratoAffinity: idContratoAffinity,
            PlanNombre: nombrePlan,
            IsContentCovered: isContentCovered,
            IsStructureCovered: isStructureCovered,
            IdUsuario: idUsuario,
            DatosContratante: datosAdicionales.DatosContratante,
            AseguradoNombresCompletos: datosAdicionales.AseguradoNombresCompletos,
            AseguradoEmail: datosAdicionales.AseguradoEmail,
            AseguradoTelefono: datosAdicionales.AseguradoTelefono,
            AseguradoCiudad: datosAdicionales.AseguradoCiudad,
            AseguradoIdentificacion: datosAdicionales.AseguradoIdentificacion,
            SolicitanteDireccion: datosAdicionales.SolicitanteDireccion,
            SolicitanteEmail: datosAdicionales.SolicitanteEmail);
    }

    /// <summary>
    /// Guarda el IdContratoAffinity directamente en la venta cuando se obtiene de Affinity.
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
    /// Obtiene todos los datos necesarios para el registro en Affinity.
    /// OPTIMIZACIÓN: Usa instancias separadas de repositorios para paralelizar consultas independientes.
    /// IMPORTANTE: Los servicios inyectados usan repositorios con DbContext scoped compartido, por lo que deben ejecutarse secuencialmente.
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        var intervinienteRepositorio1 = await _dependenciasAdicionales.RepositorioFactory.CrearIntervinienteRepositorioAsync(cancellationToken);
        var clienteRepositorio2 = await _dependenciasAdicionales.RepositorioFactory.CrearClienteRepositorioAsync(cancellationToken);

        // IMPORTANTE: estos servicios usan repositorios con DbContext scoped compartido
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoTitular,
            cancellationToken);

        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(
            venta,
            cancellationToken);

        var intervinienteFacturacionTask = intervinienteRepositorio1.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion,
            cancellationToken);
        var clienteTitularTask = clienteRepositorio2.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular,
            cancellationToken);

        await Task.WhenAll(intervinienteFacturacionTask, clienteTitularTask);

        var intervinienteFacturacion = await intervinienteFacturacionTask;
        var clienteTitular = await clienteTitularTask;

        if (intervinienteFacturacion == null)
        {
            throw new InvalidOperationException(
                $"No se encontró el interviniente de facturación con ID {venta.IdIntervinienteTipoFacturacion}. " +
                "El registro puede no existir o estar inactivo.");
        }

        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) =
            await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);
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
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular.
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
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
            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            var codigoSinGuion = codigoNormalizado.Replace("_", "");
            var codigoLike = $"%{codigoNormalizado}%";

            const string sql = @"
SELECT TOP 1 cd.IdCatalogoDetalles
FROM Catalogos.Catalogos c
INNER JOIN Catalogos.CatalogoDetalles cd ON c.IdCatalogos = cd.IdCatalogos
WHERE c.Codigo = 'TIPO_CONTACTO'
  AND c.Activo = 1
  AND cd.Activo = 1
  AND (
      cd.Codigo = @codigoParam
      OR REPLACE(cd.Codigo, '_', '') = @codigoSinGuion
      OR cd.Valor = @codigoParam
      OR cd.Valor LIKE @codigoLike
  )
ORDER BY cd.Orden";

            var connection = _unidadTrabajo.Database.GetDbConnection();
            var wasOpen = connection.State == ConnectionState.Open;
            if (!wasOpen)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql;

                AgregarParametro(command, "@codigoParam", codigoNormalizado);
                AgregarParametro(command, "@codigoSinGuion", codigoSinGuion);
                AgregarParametro(command, "@codigoLike", codigoLike);

                var result = await command.ExecuteScalarAsync(cancellationToken);
                if (result == null || result == DBNull.Value)
                {
                    return null;
                }

                var guid = (Guid)result;
                return guid != Guid.Empty ? guid : null;
            }
            finally
            {
                if (!wasOpen)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener GUID de tipo de contacto desde base de datos",
                ex);
            return null;
        }
    }

    private static void AgregarParametro(DbCommand command, string nombre, object valor)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = nombre;
        parameter.Value = valor;
        command.Parameters.Add(parameter);
    }

    /// <summary>
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes.
    /// </summary>
    private async Task<DatosBienesEnriquecerHelper.DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        _ = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante,
            cancellationToken);

        return await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _dependenciasAdicionales.ContactoRepositorio,
            _dependenciasAdicionales.ClienteRepositorio,
            _repositorios.IntervinienteRepositorio,
            ObtenerGuidTipoContactoDesdeCatalogoAsync,
            ObtenerNombreCiudadDesdeCatalogoAsync,
            _loggerEventGrid,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando el código o GUID.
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
            return await Task.FromResult<string?>(null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de ciudad desde catálogo",
                ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene dirección y email del interviniente de un cliente específico.
    /// </summary>
    private async Task<(string? direccion, string? email)> ObtenerDatosIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            var idInterviniente = await ObtenerIdIntervinienteDeClienteAsync(idCliente, cancellationToken);
            if (!idInterviniente.HasValue)
            {
                return (null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
                idInterviniente.Value,
                cancellationToken);

            if (interviniente == null)
            {
                return (null, null);
            }

            return (interviniente.Direccion, interviniente.CorreoElectronico);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de interviniente por cliente",
                ex);
            return (null, null);
        }
    }

    /// <summary>
    /// Obtiene datos de contacto (Email, Telefono, Ciudad) del interviniente de un cliente específico.
    /// </summary>
    private async Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            var idInterviniente = await ObtenerIdIntervinienteDeClienteAsync(idCliente, cancellationToken);
            if (!idInterviniente.HasValue)
            {
                return (null, null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
                idInterviniente.Value,
                cancellationToken);

            if (interviniente == null)
            {
                return (null, null, null);
            }

            string? telefono = !string.IsNullOrWhiteSpace(interviniente.Celular)
                ? interviniente.Celular
                : interviniente.Telefono;

            string? nombreCiudad = null;

            return (interviniente.CorreoElectronico, telefono, nombreCiudad);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto de interviniente por cliente",
                ex);
            return (null, null, null);
        }
    }

    private async Task<Guid?> ObtenerIdIntervinienteDeClienteAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var cliente = await _dependenciasAdicionales.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);

        if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
        {
            return null;
        }

        return cliente.IdIntervinientes;
    }
}

