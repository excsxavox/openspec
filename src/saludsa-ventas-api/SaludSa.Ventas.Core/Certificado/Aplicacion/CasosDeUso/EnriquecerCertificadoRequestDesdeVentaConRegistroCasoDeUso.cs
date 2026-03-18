using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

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
    private readonly IDependenciasServiciosEnriquecimientoCertificado _serviciosEnriquecimiento;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso para enriquecer un request de certificado desde una venta con registro en Affinity
    /// </summary>
    /// <param name="repositorios">Dependencias de repositorios de certificado</param>
    /// <param name="serviciosObtencionDatos">Servicios de obtención de datos asociados a la venta</param>
    /// <param name="registroAffinityServicio">Servicio para registrar en Affinity según tipo de plan</param>
    /// <param name="construccionRequestServicio">Servicio para construir el request enriquecido</param>
    /// <param name="loggerEventGrid">Logger para registrar excepciones</param>
    /// <param name="dependenciasAdicionales">Dependencias adicionales necesarias para el enriquecimiento (incluye ServicioCatalogos para resolver contract_status_id de Affinity)</param>
    /// <param name="serviciosEnriquecimiento">Servicios agrupados de obtención de datos para el enriquecimiento (agencia, catálogo, intervinientes)</param>
    public EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        IDependenciasServiciosEnriquecimientoCertificado serviciosEnriquecimiento)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _serviciosEnriquecimiento = serviciosEnriquecimiento ?? throw new ArgumentNullException(nameof(serviciosEnriquecimiento));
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

        // Fase 1: secuencial para evitar uso concurrente del DbContext (plan fallback usa InmuebleRepositorio)
        var datosTitular = await ObtenerDatosTitularAsync(venta.IdClienteTipoTitular, cancellationToken);
        var plan = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(idEmpresa, venta, cancellationToken);

        var coberturas = await ObtenerCoberturasPlanAsync((long)venta.IdPlan, idEmpresa, venta.IdProducto, venta.IdGrupoProducto, cancellationToken);

        // Fase 2: secuencial porque ambos usan DbContext scoped compartido
        var idTipoCliente = ValoresAdicionales.CalcularIdTipoCliente(venta);
        var datosAdicionales = await ObtenerDatosAdicionalesSegunTipoPlanAsync(
            plan.EsPersona, idTipoCliente, venta, datosTitular, cancellationToken);
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, datosTitular, cancellationToken);

        // Fase 3: registro en Affinity + datos agencia/asesor/inmueble (secuencial: ambos pueden usar DbContext scoped compartido)
        var resultadoRegistro = await RegistrarEnAffinityAsync(plan.EsPersona, venta, datosRegistro, request.HasDigitalAcceptance, cancellationToken);
        var datosAgenciaAsesor = await _serviciosEnriquecimiento.ObtencionDatosAgenciaAsesor.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, cancellationToken);

        var direccionPartes = !plan.EsPersona
            ? await ObtenerDireccionAseguradaConPartesAsync(venta.IdVentas, cancellationToken)
            : null;

        await GuardarIdContratoAffinitySiAplicaAsync(request.IdVentas, resultadoRegistro.IdContratoAffinity, resultadoRegistro.IdEstadoAffinity, cancellationToken);

        var nombrePlan = ValidarYObtenerNombrePlan(plan.NombrePlanDesdeCatalogo, venta.IdVentas);
        var datosRegistroPlan = new DatosRegistroPlanCertificado(
            resultadoRegistro.NumeroCertificado,
            resultadoRegistro.IdContratoAffinity,
            nombrePlan,
            coberturas.IsContentCovered,
            coberturas.IsStructureCovered,
            coberturas.HtmlCoberturas);

        var ctx = new ConstruirDatosRequestContext(
            request, venta, idEmpresa, datosRegistro,
            datosRegistroPlan, idUsuario, datosAdicionales,
            datosAgenciaAsesor,
            direccionPartes?.Full,
            direccionPartes?.CallePrincipal,
            direccionPartes?.CalleSecundaria,
            direccionPartes?.Sector,
            direccionPartes?.NombreConjunto,
            direccionPartes?.NumeroManzana,
            direccionPartes?.NumeroCasa,
            direccionPartes?.Numeracion);
        var datosRequestConRegistro = ConstruirDatosRequestConRegistro(ctx);

        return _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
    }

    /// <inheritdoc />
    public async Task RegistrarPersonaAffinityYPersistirEnVentaAsync(
        Guid idVentas,
        bool hasDigitalAcceptance,
        CancellationToken cancellationToken = default,
        bool usarCuentaPorDefectoSiSinMetodoPagoNomina = false)
    {
        var venta = await ObtenerVentaAsync(idVentas, cancellationToken);
        var datosTitular = await ObtenerDatosTitularAsync(venta.IdClienteTipoTitular, cancellationToken);
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, datosTitular, cancellationToken);
        var (_, contractId, idEstadoAffinity) = await _registroAffinityServicio.RegistrarPersonaEnAffinityAsync(
            venta,
            datosRegistro.DatosTitular,
            datosRegistro.IntervinienteFacturacion,
            datosRegistro.ClienteTitular,
            datosRegistro.MetodoPagoActivo,
            hasDigitalAcceptance,
            usarCuentaPorDefectoSiSinMetodoPagoNomina,
            cancellationToken);
        await GuardarIdContratoAffinitySiAplicaAsync(idVentas, contractId, idEstadoAffinity, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RegistrarVentaEnAffinityComoPersonaAsync(Guid idVentas, CancellationToken cancellationToken = default)
    {
        try
        {
            var venta = await ObtenerVentaAsync(idVentas, cancellationToken);
            var datosTitular = await ObtenerDatosTitularAsync(venta.IdClienteTipoTitular, cancellationToken);
            var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, datosTitular, cancellationToken);

            var resultadoRegistro = await RegistrarEnAffinityAsync(
                esPersona: true,
                venta,
                datosRegistro,
                hasDigitalAcceptance: null,
                cancellationToken);

            await GuardarIdContratoAffinitySiAplicaAsync(idVentas, resultadoRegistro.IdContratoAffinity, resultadoRegistro.IdEstadoAffinity, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar venta en Affinity como persona (registro asíncrono); no se actualiza EstadoAffinity",
                ex,
                new Dictionary<string, string> { { "IdVentas", idVentas.ToString() } });
        }
    }

    /// <summary>
    /// Obtiene la venta por su identificador para iniciar el enriquecimiento con registro
    /// </summary>
    private async Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        return await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(idVentas, cancellationToken);
    }

    /// <summary>
    /// Obtiene el IdAffinity de empresa a partir de la compañía del token
    /// </summary>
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
    /// Obtiene desde catálogo si el plan es de persona y el nombre del plan
    /// </summary>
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
    /// Obtiene las propiedades de cobertura del plan desde el catálogo (valida por IdPlan, IdProducto, IdGrupoProducto).
    /// </summary>
    private async Task<(bool? IsContentCovered, bool? IsStructureCovered, string? HtmlCoberturas)> ObtenerCoberturasPlanAsync(
        long idPlan,
        int idEmpresa,
        int idProducto,
        int idGrupoProducto,
        CancellationToken cancellationToken)
    {
        bool? isContentCovered = null;
        bool? isStructureCovered = null;
        string? htmlCoberturas = null;

        try
        {
            var planDetalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerPlanPorIdAsync(
                idPlan,
                (long)idEmpresa,
                idProducto,
                idGrupoProducto,
                cancellationToken);

            if (planDetalle != null)
            {
                isContentCovered = planDetalle.IsContentCovered;
                isStructureCovered = planDetalle.IsStructureCovered;
                htmlCoberturas = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener propiedades de cobertura del plan (con registro)",
                ex);
        }

        return (isContentCovered, isStructureCovered, htmlCoberturas);
    }

    /// <summary>
    /// Obtiene los datos del titular desde el servicio de clientes
    /// </summary>
    private async Task<DatosCliente> ObtenerDatosTitularAsync(Guid idClienteTitular, CancellationToken cancellationToken)
    {
        return await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(idClienteTitular, cancellationToken);
    }

    /// <summary>
    /// Obtiene los datos adicionales requeridos para el request enriquecido según el tipo de plan
    /// </summary>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesSegunTipoPlanAsync(
        bool esPersona,
        long idTipoCliente,
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        if (!esPersona)
            return await ObtenerDatosAdicionalesParaBienesAsync(venta, cancellationToken);

        if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
            return await ObtenerDatosAdicionalesParaPersonaContratanteDiferenteAsync(venta, datosTitular, cancellationToken);

        return await ObtenerDatosAdicionalesParaPersonaContratanteIgualAsync(venta, datosTitular, cancellationToken);
    }

    /// <summary>
    /// Obtiene datos adicionales cuando el plan es de bienes
    /// </summary>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
        var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante, cancellationToken);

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
    /// Obtiene datos adicionales cuando el plan es de persona y el contratante es diferente del titular
    /// </summary>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaPersonaContratanteDiferenteAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        try
        {
            var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
                venta.IdClienteTipoContratante, cancellationToken);
            var (solicitanteDireccion, solicitanteEmail) = await _serviciosEnriquecimiento.ObtencionDatosIntervinientes
                .ObtenerDatosIntervinientePorClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            var datosContactoTitular = await _serviciosEnriquecimiento.ObtencionDatosIntervinientes
                .ObtenerDatosContactoIntervinientePorClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
            var aseguradoNombresCompletos = ObtenerNombresCompletosTitular(datosTitular);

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
    /// Obtiene datos adicionales cuando el plan es de persona y el contratante es igual al titular
    /// </summary>
    private async Task<DatosAdicionalesConRegistro> ObtenerDatosAdicionalesParaPersonaContratanteIgualAsync(
        Venta venta,
        DatosCliente datosTitular,
        CancellationToken cancellationToken)
    {
        var aseguradoNombresCompletos = datosTitular.NombresCompletos;

        var datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante, cancellationToken);

        try
        {
            var datosContactoTitular = await _serviciosEnriquecimiento.ObtencionDatosIntervinientes
                .ObtenerDatosContactoIntervinientePorClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
            var (solicitanteDireccion, solicitanteEmail) = await _serviciosEnriquecimiento.ObtencionDatosIntervinientes
                .ObtenerDatosIntervinientePorClienteAsync(venta.IdClienteTipoTitular, cancellationToken);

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
    /// Normaliza el nombre completo del titular, construyéndolo desde nombres/apellidos si es necesario
    /// </summary>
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
    /// <param name="hasDigitalAcceptance">true = venta digital (has_digital_acceptance en Affinity), false = venta en oficina.</param>
    private async Task<(string? NumeroCertificado, long? IdContratoAffinity, int? IdEstadoAffinity)> RegistrarEnAffinityAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        bool? hasDigitalAcceptance,
        CancellationToken cancellationToken)
    {
        return await _registroAffinityServicio.RegistrarEnAffinitySegunTipoAsync(esPersona, venta, datosRegistro, hasDigitalAcceptance, cancellationToken);
    }

    /// <summary>
    /// Guarda el id de contrato y el estado (como GUID de CatalogoDetalle) en la venta cuando están presentes.
    /// Resuelve el contract_status_id de Affinity en el catálogo ESTADOS_CONTRATO (IdCatalogo 57C3F2FB-3749-4A30-AA5E-DF03709C9164 / código 'ESTADOS_CONTRATO')
    /// y persiste el IdCatalogoDetalles (GUID) en EstadoAffinity.
    /// </summary>
    private async Task GuardarIdContratoAffinitySiAplicaAsync(
        Guid idVentas,
        long? idContratoAffinity,
        int? idEstadoAffinity,
        CancellationToken cancellationToken)
    {
        if (!idContratoAffinity.HasValue && !idEstadoAffinity.HasValue)
            return;

        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdConTrackingAsync(idVentas, cancellationToken);
        if (venta == null || !venta.Activo)
            return;

        if (idContratoAffinity.HasValue)
            venta.IdContratoAffinity = idContratoAffinity.Value;

        if (idEstadoAffinity.HasValue)
        {
            var estadoGuid = await ResolverEstadoAffinityAGuidCatalogoDetalleAsync(idEstadoAffinity.Value, cancellationToken);
            venta.EstadoAffinity = estadoGuid ?? idEstadoAffinity.Value.ToString();
        }

        await _repositorios.VentaRepositorio.ActualizarAsync(venta, cancellationToken);
    }

    /// <summary>
    /// Resuelve el contract_status_id de Affinity al IdCatalogoDetalles (GUID) del catálogo ESTADOS_CONTRATO.
    /// Busca por CodigoAffinity en el catálogo con código 'ESTADOS_CONTRATO' (IdCatalogo 57C3F2FB-3749-4A30-AA5E-DF03709C9164).
    /// </summary>
    /// <returns>GUID del detalle como string, o null si no se encuentra en el catálogo.</returns>
    private async Task<string?> ResolverEstadoAffinityAGuidCatalogoDetalleAsync(
        int contractStatusIdAffinity,
        CancellationToken cancellationToken)
    {
        var detalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerDetalleEstadoContratoPorCodigoAffinityAsync(
            contractStatusIdAffinity.ToString(),
            cancellationToken);
        return detalle != null ? detalle.IdCatalogoDetalles.ToString() : null;
    }

    /// <summary>
    /// Obtiene la dirección asegurada del inmueble y sus 6 partes desde Ventas.Inmuebles.
    /// Solo aplica para planes de bienes.
    /// </summary>
    private async Task<DatosBienesAffinityHelper.DireccionAseguradaPartes?> ObtenerDireccionAseguradaConPartesAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        try
        {
            var inmueble = await _dependenciasAdicionales.InmuebleRepositorio.ObtenerPorIdVentasAsync(
                idVentas, cancellationToken);

            if (inmueble == null)
                return null;

            return DatosBienesAffinityHelper.ConstruirDireccionConPartes(inmueble);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener dirección asegurada desde inmueble",
                ex);
            return null;
        }
    }

    /// <summary>
    /// Valida y retorna el nombre del plan requerido para el request
    /// </summary>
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
    /// Contexto con los datos necesarios para construir el request enriquecido (reduce parámetros del método).
    /// </summary>
    private sealed record ConstruirDatosRequestContext(
        GenerarCertificadoDesdeVentaRequest Request,
        Venta Venta,
        int IdEmpresa,
        DatosRegistroAffinity DatosRegistro,
        DatosRegistroPlanCertificado DatosRegistroPlan,
        Guid? IdUsuario,
        DatosAdicionalesConRegistro DatosAdicionales,
        (string? CiudadAgencia, string? NombreAsesor, string? TipoEstructura) DatosAgenciaAsesor,
        string? DireccionAsegurada = null,
        string? DireccionCallePrincipal = null,
        string? DireccionCalleSecundaria = null,
        string? DireccionSector = null,
        string? DireccionNombreConjunto = null,
        string? DireccionNumeroManzana = null,
        string? DireccionNumeroCasa = null,
        string? DireccionNumeracion = null);

    /// <summary>
    /// Construye el contrato intermedio para generar el request enriquecido con registro
    /// </summary>
    private static DatosRequestEnriquecidoConRegistro ConstruirDatosRequestConRegistro(ConstruirDatosRequestContext ctx)
    {
        return new DatosRequestEnriquecidoConRegistro(
            Request: ctx.Request,
            Venta: ctx.Venta,
            IdEmpresa: ctx.IdEmpresa,
            DatosRegistro: ctx.DatosRegistro,
            NumeroCertificado: ctx.DatosRegistroPlan.NumeroCertificado,
            IdContratoAffinity: ctx.DatosRegistroPlan.IdContratoAffinity,
            PlanNombre: ctx.DatosRegistroPlan.NombrePlan,
            IsContentCovered: ctx.DatosRegistroPlan.IsContentCovered,
            IsStructureCovered: ctx.DatosRegistroPlan.IsStructureCovered,
            HtmlCoberturas: ctx.DatosRegistroPlan.HtmlCoberturas,
            IdUsuario: ctx.IdUsuario,
            DatosContratante: ctx.DatosAdicionales.DatosContratante,
            AseguradoNombresCompletos: ctx.DatosAdicionales.AseguradoNombresCompletos,
            AseguradoEmail: ctx.DatosAdicionales.AseguradoEmail,
            AseguradoTelefono: ctx.DatosAdicionales.AseguradoTelefono,
            AseguradoCiudad: ctx.DatosAdicionales.AseguradoCiudad,
            AseguradoIdentificacion: ctx.DatosAdicionales.AseguradoIdentificacion,
            SolicitanteDireccion: ctx.DatosAdicionales.SolicitanteDireccion,
            SolicitanteEmail: ctx.DatosAdicionales.SolicitanteEmail,
            DireccionAsegurada: ctx.DireccionAsegurada,
            DireccionCallePrincipal: ctx.DireccionCallePrincipal,
            DireccionCalleSecundaria: ctx.DireccionCalleSecundaria,
            DireccionSector: ctx.DireccionSector,
            DireccionNombreConjunto: ctx.DireccionNombreConjunto,
            DireccionNumeroManzana: ctx.DireccionNumeroManzana,
            DireccionNumeroCasa: ctx.DireccionNumeroCasa,
            DireccionNumeracion: ctx.DireccionNumeracion,
            CiudadAgencia: ctx.DatosAgenciaAsesor.CiudadAgencia,
            NombreAsesor: ctx.DatosAgenciaAsesor.NombreAsesor,
            TipoEstructura: ctx.DatosAgenciaAsesor.TipoEstructura,
            Genero: ctx.DatosRegistro.DatosTitular.Genero,
            Provincia: ctx.DatosRegistro.DatosTitular.Provincia,
            FechaFinVigencia: ctx.Venta.CoberturaHasta);
    }

    /// <summary>
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes
    /// </summary>
    private async Task<DatosBienesEnriquecerHelper.DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        _ = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(
            venta.IdClienteTipoContratante,
            cancellationToken);

        var repositorios = new DatosBienesEnriquecerHelper.RepositoriosBienes(
            _dependenciasAdicionales.ContactoRepositorio,
            _dependenciasAdicionales.ClienteRepositorio,
            _repositorios.IntervinienteRepositorio);

        return await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            repositorios,
            _serviciosEnriquecimiento.ObtencionDatosCatalogo.ObtenerGuidTipoContactoAsync,
            _serviciosEnriquecimiento.ObtencionDatosCatalogo.ObtenerNombreCiudadAsync,
            _loggerEventGrid,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity.
    /// Acepta datos del titular ya obtenidos en Fase 1 para evitar consultas duplicadas.
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, DatosCliente datosTitular, CancellationToken cancellationToken)
    {
        var intervinienteRepositorio1 = await _dependenciasAdicionales.RepositorioFactory.CrearIntervinienteRepositorioAsync(cancellationToken);
        var clienteRepositorio2 = await _dependenciasAdicionales.RepositorioFactory.CrearClienteRepositorioAsync(cancellationToken);

        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(
            venta,
            cancellationToken);

        // Secuencial para evitar uso concurrente del mismo DbContext (InvalidOperationException)
        var intervinienteFacturacion = await intervinienteRepositorio1.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion,
            cancellationToken);
        var clienteTitular = await clienteRepositorio2.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular,
            cancellationToken);

        if (intervinienteFacturacion == null)
        {
            throw new InvalidOperationException(
                $"No se encontró el interviniente de facturación con ID {venta.IdIntervinienteTipoFacturacion}. " +
                "El registro puede no existir o estar inactivo.");
        }

        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) =
            await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);

        var tipoCuentaDescripcion = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio
            .ResolverDescripcionTipoCuentaAsync(tipoCuenta, cancellationToken);
        var idTipoCliente = ValoresAdicionales.CalcularIdTipoCliente(venta);

        return new DatosRegistroAffinity
        {
            DatosTitular = datosTitular,
            IntervinienteFacturacion = intervinienteFacturacion,
            MetodoPagoActivo = metodoPagoActivo,
            IdTipoPago = idTipoPago,
            TipoCuentaValor = tipoCuentaDescripcion,
            NumeroCuentaValor = numeroCuenta,
            IdTipoCliente = (int)idTipoCliente,
            ClienteTitular = clienteTitular
        };
    }
}
