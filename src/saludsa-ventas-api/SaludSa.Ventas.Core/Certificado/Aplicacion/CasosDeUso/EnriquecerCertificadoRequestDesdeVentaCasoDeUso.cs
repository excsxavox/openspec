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
    private const string ClaveLoggingIdClienteTipoContratante = "IdClienteTipoContratante";
    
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
        
        // 4.1. Obtener datos del contratante
        // Nota: Los datos del contratante se obtendrán más adelante según el tipo de plan (bienes/persona)
        // Para bienes siempre necesitamos los datos del contratante
        // Para personas solo si contratante != titular
        DatosCliente? datosContratante = null;
        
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

        // 10. Determinar si es bienes o persona y obtener nombre del plan
        bool esPersona;
        string? nombrePlan;
        bool? isContentCovered = null;
        bool? isStructureCovered = null;
        
        if (idEmpresa.HasValue)
        {
            (esPersona, nombrePlan) = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
                (long)idEmpresa.Value, 
                venta.IdGrupoProducto, 
                venta.IdPlan,
                venta.IdVentas,
                cancellationToken);
            
            // Obtener propiedades de cobertura del plan desde el catálogo
            try
            {
                var planDetalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerPlanPorIdAsync(
                    (long)venta.IdPlan, 
                    (long)idEmpresa.Value, 
                    cancellationToken);
                
                if (planDetalle != null)
                {
                    isContentCovered = planDetalle.IsContentCovered;
                    isStructureCovered = planDetalle.IsStructureCovered;
                    
                    _loggerEventGrid.Info(
                        "Propiedades de cobertura del plan obtenidas",
                        new Dictionary<string, string>
                        {
                            { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                            { "IdPlan", venta.IdPlan.ToString() },
                            { "IsContentCovered", isContentCovered?.ToString() ?? "null" },
                            { "IsStructureCovered", isStructureCovered?.ToString() ?? "null" },
                            { "NombrePlan", nombrePlan ?? "null" }
                        });
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener propiedades de cobertura del plan",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { "IdPlan", venta.IdPlan.ToString() }
                    });
            }
        }
        else
        {
            throw new InvalidOperationException($"No se puede determinar el tipo de plan: idEmpresa es requerido para la venta {venta.IdVentas}");
        }

        // 11. Obtener datos adicionales según el tipo de plan y si contratante != titular
        string? aseguradoNombresCompletos = null;
        string? aseguradoEmail = null;
        string? aseguradoTelefono = null;
        string? aseguradoCiudad = null;
        string? aseguradoIdentificacion = null;
        string? solicitanteDireccion = null;
        string? solicitanteEmail = null;
        
        if (!esPersona)
        {
            // Para bienes: obtener datos del contratante (solicitante) y representante legal (asegurado)
            try
            {
                // Siempre obtener datos del contratante para bienes
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                
                var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
                aseguradoNombresCompletos = datosBienes.AseguradoNombresCompletos;
                aseguradoEmail = datosBienes.AseguradoEmail;
                aseguradoTelefono = datosBienes.AseguradoTelefono;
                aseguradoCiudad = datosBienes.AseguradoCiudad;
                aseguradoIdentificacion = datosBienes.AseguradoIdentificacion;
                solicitanteDireccion = datosBienes.SolicitanteDireccion;
                solicitanteEmail = datosBienes.SolicitanteEmail;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener datos de bienes",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { ClaveLoggingIdClienteTipoContratante, venta.IdClienteTipoContratante.ToString() }
                    });
                // Si falla obtener datos de bienes, intentar obtener al menos los datos del contratante
                if (datosContratante == null)
                {
                    datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                }
            }
        }
        else if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            // Para personas con contratante != titular: obtener datos de contacto del contratante y titular
            try
            {
                // Obtener datos del contratante si no se obtuvieron antes
                if (datosContratante == null)
                {
                    datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                }
                
                // Obtener dirección y email del contratante desde su interviniente
                (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                    venta.IdClienteTipoContratante, cancellationToken);
                
                // El titular es el asegurado - obtener sus nombres completos
                aseguradoNombresCompletos = datosTitular.NombresCompletos;
                if (string.IsNullOrWhiteSpace(aseguradoNombresCompletos))
                {
                    var nombresTitular = datosTitular.Nombres;
                    var apellidosTitular = datosTitular.Apellidos;
                    if (!string.IsNullOrWhiteSpace(nombresTitular) || !string.IsNullOrWhiteSpace(apellidosTitular))
                    {
                        aseguradoNombresCompletos = $"{nombresTitular} {apellidosTitular}".Trim();
                    }
                }
                
                // Obtener datos de contacto del titular desde su interviniente
                var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
                aseguradoEmail = datosContactoTitular.Email;
                aseguradoTelefono = datosContactoTitular.Telefono;
                aseguradoCiudad = datosContactoTitular.Ciudad;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener datos adicionales cuando contratante != titular",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { ClaveLoggingIdClienteTipoContratante, venta.IdClienteTipoContratante.ToString() },
                        { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() }
                    });
                // Los datos adicionales quedarán como null/vacío y se reemplazarán con string vacío en el PDF
            }
        }
        else
        {
            // Para personas con contratante == titular: usar los mismos datos y obtener datos de contacto
            aseguradoNombresCompletos = datosTitular.NombresCompletos;
            
            try
            {
                // Obtener datos de contacto del titular desde su interviniente
                var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
                aseguradoEmail = datosContactoTitular.Email;
                aseguradoTelefono = datosContactoTitular.Telefono;
                aseguradoCiudad = datosContactoTitular.Ciudad;
                
                // También obtener dirección y email del solicitante (que es el mismo que el titular)
                (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener datos de contacto cuando contratante == titular",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() }
                    });
                // Continuar sin datos de contacto adicionales
            }
        }

        // 12. Construir el request enriquecido usando el servicio refactorizado
        var datosRequest = new DatosRequestEnriquecidoDesdeVenta(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            IdTipoCliente: idTipoCliente,
            DatosTitular: datosTitular,
            DatosContratante: datosContratante,
            IntervinienteFacturacion: intervinienteFacturacion,
            IdTipoPago: idTipoPago,
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            NombrePlan: nombrePlan,
            IsContentCovered: isContentCovered,
            IsStructureCovered: isStructureCovered,
            NumeroPoliza: numeroPoliza,
            NumeroCertificado: documentoCertificado?.NumeroCertificado,
            IdGeneradoPorUsuario: documentoCertificado?.IdGeneradoPorUsuario,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            AseguradoIdentificacion: aseguradoIdentificacion,
            SolicitanteDireccion: solicitanteDireccion,
            SolicitanteEmail: solicitanteEmail);
        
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
            // 1. Obtener la venta usando el servicio refactorizado
            var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        if (!idCompaniaDelToken.HasValue)
        {
            throw new InvalidOperationException(
                $"El idCompania del token es requerido para generar el certificado con registro en Affinity para la venta {venta.IdVentas}");
        }
        var idEmpresaNullable = await _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(idCompaniaDelToken.Value, cancellationToken);
        
        if (!idEmpresaNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {idCompaniaDelToken.Value}. " +
                "El idSponsor debe obtenerse del token del usuario.");
        }
        
        int idEmpresa = idEmpresaNullable.Value;

        (bool esPersona, string? nombrePlanDesdeCatalogo) = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            venta.IdVentas,
            cancellationToken);
        
        // Obtener propiedades de cobertura del plan desde el catálogo
        bool? isContentCovered = null;
        bool? isStructureCovered = null;
        
        try
        {
            var planDetalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerPlanPorIdAsync(
                (long)venta.IdPlan, 
                (long)idEmpresa, 
                cancellationToken);
            
            if (planDetalle != null)
            {
                isContentCovered = planDetalle.IsContentCovered;
                isStructureCovered = planDetalle.IsStructureCovered;
                
                _loggerEventGrid.Info(
                    "Propiedades de cobertura del plan obtenidas (con registro)",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { "IdPlan", venta.IdPlan.ToString() },
                        { "IsContentCovered", isContentCovered?.ToString() ?? "null" },
                        { "IsStructureCovered", isStructureCovered?.ToString() ?? "null" },
                        { "NombrePlan", nombrePlanDesdeCatalogo ?? "null" }
                    });
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener propiedades de cobertura del plan (con registro)",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "IdPlan", venta.IdPlan.ToString() }
                });
        }

        // 3.1. Obtener datos del contratante y datos adicionales según el tipo de plan
        DatosCliente? datosContratante = null;
        string? aseguradoNombresCompletos = null;
        string? aseguradoEmail = null;
        string? aseguradoTelefono = null;
        string? aseguradoCiudad = null;
        string? aseguradoIdentificacion = null;
        string? solicitanteDireccion = null;
        string? solicitanteEmail = null;

        // Obtener datos del titular para usar como base
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // Calcular idTipoCliente para determinar si contratante == titular
        var idTipoCliente = CalcularIdTipoCliente(venta);

        if (!esPersona)
        {
            // Para bienes: obtener datos del contratante (solicitante) y representante legal (asegurado)
            var datosBienes = await ObtenerDatosBienesAsync(venta, cancellationToken);
            datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            aseguradoNombresCompletos = datosBienes.AseguradoNombresCompletos;
            aseguradoEmail = datosBienes.AseguradoEmail;
            aseguradoTelefono = datosBienes.AseguradoTelefono;
            aseguradoCiudad = datosBienes.AseguradoCiudad;
            aseguradoIdentificacion = datosBienes.AseguradoIdentificacion;
            solicitanteDireccion = datosBienes.SolicitanteDireccion;
            solicitanteEmail = datosBienes.SolicitanteEmail;
        }
        else if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            // Para personas con contratante != titular: obtener datos de contacto del contratante y titular
            try
            {
                // Obtener datos del contratante
                datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
                
                // Obtener dirección y email del contratante desde su interviniente
                (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                    venta.IdClienteTipoContratante, cancellationToken);
                
                // El titular es el asegurado - obtener sus nombres completos
                aseguradoNombresCompletos = datosTitular.NombresCompletos;
                if (string.IsNullOrWhiteSpace(aseguradoNombresCompletos))
                {
                    var nombresTitular = datosTitular.Nombres;
                    var apellidosTitular = datosTitular.Apellidos;
                    if (!string.IsNullOrWhiteSpace(nombresTitular) || !string.IsNullOrWhiteSpace(apellidosTitular))
                    {
                        aseguradoNombresCompletos = $"{nombresTitular} {apellidosTitular}".Trim();
                    }
                }
                
                // Obtener datos de contacto del titular desde su interviniente
                var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
                aseguradoEmail = datosContactoTitular.Email;
                aseguradoTelefono = datosContactoTitular.Telefono;
                aseguradoCiudad = datosContactoTitular.Ciudad;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener datos adicionales cuando contratante != titular",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { ClaveLoggingIdClienteTipoContratante, venta.IdClienteTipoContratante.ToString() },
                        { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() }
                    });
                throw;
            }
        }
        else
        {
            // Para personas con contratante == titular: usar los mismos datos y obtener datos de contacto
            // Obtener datos del contratante explícitamente (aunque sean iguales al titular)
            datosContratante = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, cancellationToken);
            aseguradoNombresCompletos = datosTitular.NombresCompletos;
            
            try
            {
                // Obtener datos de contacto del titular desde su interviniente
                var datosContactoTitular = await ObtenerDatosContactoIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
                aseguradoEmail = datosContactoTitular.Email;
                aseguradoTelefono = datosContactoTitular.Telefono;
                aseguradoCiudad = datosContactoTitular.Ciudad;
                
                // También obtener dirección y email del solicitante (que es el mismo que el titular)
                (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinientePorClienteAsync(
                    venta.IdClienteTipoTitular, cancellationToken);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener datos de contacto cuando contratante == titular",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() }
                    });
                // Los datos de contacto quedarán como null/vacío y se reemplazarán con string vacío en el PDF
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

        // 11. Obtener nombre del plan
        var nombrePlan = nombrePlanDesdeCatalogo;
        if (string.IsNullOrWhiteSpace(nombrePlan))
        {
            throw new InvalidOperationException($"No se pudo obtener el nombre del plan para la venta {venta.IdVentas}");
        }

        // 12. Construir el request enriquecido usando el servicio refactorizado
        var datosRequestConRegistro = new DatosRequestEnriquecidoConRegistro(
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
            DatosContratante: datosContratante,
            AseguradoNombresCompletos: aseguradoNombresCompletos,
            AseguradoEmail: aseguradoEmail,
            AseguradoTelefono: aseguradoTelefono,
            AseguradoCiudad: aseguradoCiudad,
            AseguradoIdentificacion: aseguradoIdentificacion,
            SolicitanteDireccion: solicitanteDireccion,
            SolicitanteEmail: solicitanteEmail);
        
        var requestEnriquecido = _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
        
        return requestEnriquecido;
        }
        catch (Exception)
        {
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
            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            
            // Consultar directamente desde la base de datos usando SQL raw
            // Buscar el detalle del catálogo TIPO_CONTACTO que coincida con el código
            var codigoParam = codigoNormalizado;
            var codigoSinGuion = codigoNormalizado.Replace("_", "");
            var codigoLike = $"%{codigoNormalizado}%";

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
            Guid guid = Guid.Empty;
            var connection = _unidadTrabajo.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            if (!wasOpen)
            {
                await connection.OpenAsync(cancellationToken);
            }
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql.Format;
                var result = await command.ExecuteScalarAsync(cancellationToken);
                if (result != null && result != DBNull.Value)
                {
                    guid = (Guid)result;
                }
            }
            catch (Exception)
            {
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
            ObtenerNombreCiudadDesdeCatalogoAsync,
            _loggerEventGrid,
            cancellationToken);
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
            // Usar el servicio de catálogos a través del repositorio de catálogos
            // Nota: Por ahora retornamos null ya que no tenemos acceso directo al servicio de catálogos
            // Esto se puede mejorar agregando IServicioCatalogos a las dependencias adicionales
            // Por ahora, la ciudad se obtendrá desde el interviniente en el método ObtenerDatosContactoIntervinientePorClienteAsync
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de ciudad desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoCiudad", codigoCiudad ?? "null" },
                    { ClaveLoggingMensaje, ex.Message }
                });
            return null;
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
            var cliente = await _dependenciasAdicionales.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null)
            {
                _loggerEventGrid.Warning(
                    "Cliente no encontrado al obtener datos de interviniente",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() }
                    });
                return (null, null);
            }
            
            if (cliente.IdIntervinientes == Guid.Empty)
            {
                _loggerEventGrid.Warning(
                    "Cliente sin interviniente asignado",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() }
                    });
                return (null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                _loggerEventGrid.Warning(
                    "Interviniente no encontrado",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() },
                        { "IdIntervinientes", cliente.IdIntervinientes.ToString() }
                    });
                return (null, null);
            }

            _loggerEventGrid.Info(
                "Datos de interviniente obtenidos exitosamente",
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() },
                    { "IdIntervinientes", cliente.IdIntervinientes.ToString() },
                    { "TieneDireccion", (!string.IsNullOrWhiteSpace(interviniente.Direccion)).ToString() },
                    { "TieneEmail", (!string.IsNullOrWhiteSpace(interviniente.CorreoElectronico)).ToString() }
                });

            return (interviniente.Direccion, interviniente.CorreoElectronico);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de interviniente por cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() }
                });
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
            var cliente = await _dependenciasAdicionales.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            
            if (cliente == null)
            {
                _loggerEventGrid.Warning(
                    "Cliente no encontrado al obtener datos de contacto de interviniente",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() }
                    });
                return (null, null, null);
            }
            
            if (cliente.IdIntervinientes == Guid.Empty)
            {
                _loggerEventGrid.Warning(
                    "Cliente sin interviniente asignado al obtener datos de contacto",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() }
                    });
                return (null, null, null);
            }

            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(cliente.IdIntervinientes, cancellationToken);
            
            if (interviniente == null)
            {
                _loggerEventGrid.Warning(
                    "Interviniente no encontrado al obtener datos de contacto",
                    new Dictionary<string, string>
                    {
                        { "IdCliente", idCliente.ToString() },
                        { "IdIntervinientes", cliente.IdIntervinientes.ToString() }
                    });
                return (null, null, null);
            }

            // Obtener teléfono: priorizar celular sobre teléfono fijo
            string? telefono = !string.IsNullOrWhiteSpace(interviniente.Celular) 
                ? interviniente.Celular 
                : interviniente.Telefono;

            // Nota: La ciudad se puede obtener desde catálogo si es necesario, pero por ahora la dejamos como null
            // para evitar dependencias adicionales. Se puede obtener desde interviniente.IdCatCiudad si se necesita.
            string? nombreCiudad = null;

            _loggerEventGrid.Info(
                "Datos de contacto de interviniente obtenidos exitosamente",
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() },
                    { "IdIntervinientes", cliente.IdIntervinientes.ToString() },
                    { "TieneEmail", (!string.IsNullOrWhiteSpace(interviniente.CorreoElectronico)).ToString() },
                    { "TieneTelefono", (!string.IsNullOrWhiteSpace(telefono)).ToString() }
                });

            return (interviniente.CorreoElectronico, telefono, nombreCiudad);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto de interviniente por cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() }
                });
            return (null, null, null);
        }
    }
}
