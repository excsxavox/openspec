using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using ClavesJsonCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesJson;
using ClavesLoggingCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesLogging;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para registrar en Affinity (personas o bienes)
/// Este caso de uso orquesta la preparación de datos y el registro en el sistema Affinity
/// </summary>
public class RegistroAffinityCasoDeUso : IRegistroAffinityServicio
{
    private const string PrefijoConsolaAffinityVentaConCliente = "[VentaConCliente→Affinity sales/person]";

    private readonly IDependenciasRegistroAffinity _dependencias;
    private readonly ILoggerPort _loggerEventGrid;

    public RegistroAffinityCasoDeUso(
        IDependenciasRegistroAffinity dependencias,
        ILoggerPort loggerEventGrid)
    {
        _dependencias = dependencias ?? throw new ArgumentNullException(nameof(dependencias));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(string? numeroCertificado, long? idContratoAffinity, int? idEstadoAffinity)> RegistrarEnAffinitySegunTipoAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        bool? hasDigitalAcceptance = null,
        CancellationToken cancellationToken = default)
    {
        var aceptacionDigital = hasDigitalAcceptance ?? false;
        if (esPersona)
        {
            return await RegistrarPersonaEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                aceptacionDigital,
                cancellationToken: cancellationToken);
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

    public async Task<(string? NumeroCertificado, long? ContractId, int? IdEstadoAffinity)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        bool aceptacionDigital = false,
        bool escribirIntercambioAffinityEnConsola = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                clienteTitular, cancellationToken);
            
            // Obtener IDs de Affinity directamente desde los GUIDs (igual que en bienes)
            var (idProvincia, idCiudad) = ExtraerGuidsProvinciaYCiudad(
                intervinienteTitular.IdCatProvincia, intervinienteTitular.IdCatCiudad);
            
            // Preparar datos comunes (ubicación, género, contacto, método de pago, vendedor)
            var datosComunes = await PrepararDatosComunesParaRegistroAsync(
                new ParametrosPreparacionDatosComunes
                {
                    IntervinienteTitular = intervinienteTitular,
                    IntervinienteFacturacion = intervinienteFacturacion,
                    ClienteTitular = clienteTitular,
                    IdProvincia = idProvincia,
                    IdCiudad = idCiudad,
                    IdClienteTipoTitular = venta.IdClienteTipoTitular,
                    MetodoPagoActivo = metodoPagoActivo
                },
                cancellationToken);
            
            // Calcular idTipoCliente temprano para determinar si necesitamos datos del contratante
            var idTipoCliente = venta.IdClienteTipoContratante == venta.IdClienteTipoTitular 
                ? ValoresAdicionales.IdTipoClienteMismoContratanteTitular 
                : ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
            
            // Procesar datos del contratante si idTipoCliente es diferente
            var datosContratanteCompletos = await PrepararDatosContratanteSiEsNecesarioAsync(
                idTipoCliente, venta.IdClienteTipoContratante, intervinienteFacturacion, cancellationToken);
            
            ValidacionesAffinityHelper.ValidarDatosRequeridosPersona(datosTitular.FechaNacimiento);
            
            // Obtener detail_plan_id del catálogo de Affinity
            var (_, detailPlanIdAffinity) = await ObtenerIdsSponsorYPlanAffinityAsync(venta, cancellationToken);
            
            // Obtener idTipoPago desde el método de pago
            var (idTipoPago, _, _, _) = await _dependencias.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);
            
            // OPTIMIZACIÓN: Paralelizar obtención de códigos de identificación para titular y contratante
            var codigoIdentificacionTitular = ValoresAdicionales.Cedula;
            if (!string.IsNullOrWhiteSpace(datosTitular.TipoIdentificacion))
            {
                var codigoIdentificacionObtenido = await _dependencias.ConversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                    datosTitular.TipoIdentificacion, cancellationToken);
                if (!string.IsNullOrWhiteSpace(codigoIdentificacionObtenido))
                {
                    codigoIdentificacionTitular = codigoIdentificacionObtenido;
                }
            }
            
            var datosRequest = new DatosRequestRegistrarPersona(
                datosTitular, datosComunes.GeneroIdAffinity, datosComunes.DatosUbicacion, datosComunes.DatosVendedorZona,
                intervinienteTitular, datosComunes.DatosContacto, venta.IdPlan, datosComunes.DatosMetodoPago, detailPlanIdAffinity,
                idTipoPago, idTipoCliente,
                datosContratanteCompletos.DatosCliente, datosContratanteCompletos.Interviniente, datosContratanteCompletos.GeneroId,
                datosContratanteCompletos.DatosUbicacion, datosContratanteCompletos.DatosContacto,
                codigoIdentificacionTitular, datosContratanteCompletos.CodigoIdentificacion,
                AceptacionDigital: aceptacionDigital);
            var registrarPersonaRequest = _dependencias.ConstruccionRequestServicio.ConstruirRequestRegistrarPersona(datosRequest);
            
            (string? numeroCertificado, long? contractId, int? idEstadoAffinity) = await EnviarRegistroPersonaAsync(
                registrarPersonaRequest,
                cancellationToken,
                escribirIntercambioAffinityEnConsola,
                venta.IdVentas);

            return (numeroCertificado, contractId, idEstadoAffinity);
        }
        catch (Exception ex)
        {
            LogErrorRegistroAffinity(ex, venta, "persona");
            throw;
        }
    }

    public async Task<(string? NumeroCertificado, long? ContratoId, int? IdEstadoAffinity)> RegistrarBienesEnAffinityAsync(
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

            ClienteEntity? clienteFacturador = null;
            if (intervinienteFacturacion != null && venta.IdIntervinienteTipoFacturacion != Guid.Empty)
            {
                clienteFacturador = await _dependencias.ClienteRepositorio.ObtenerPorIdIntervinienteAsync(
                    venta.IdIntervinienteTipoFacturacion, cancellationToken);
            }

            // Obtener IDs de Affinity directamente desde los GUIDs del inmueble usando CodigoAffinity
            var (idProvincia, idCiudad) = ExtraerGuidsProvinciaYCiudad(
                inmueble.IdCatProvincia, inmueble.IdCatCiudad);
            
            // Preparar datos comunes para bienes (ubicación, vendedor, método de pago, código identificación, email, facturación)
            var datosBienes = await PrepararDatosComunesParaBienesAsync(
                new DatosUbicacionGuid { IdProvincia = idProvincia, IdCiudad = idCiudad },
                new DatosIntervinientesBienes
                {
                    IntervinienteTitular = intervinienteTitular,
                    IntervinienteFacturacion = intervinienteFacturacion,
                    IdClienteTipoTitular = venta.IdClienteTipoTitular,
                    ClienteTitular = clienteTitular,
                    ClienteFacturador = clienteFacturador
                },
                datosTitular.TipoIdentificacion,
                metodoPagoActivo,
                inmueble,
                cancellationToken);
            
            var (_, detailPlanIdAffinity) = await ObtenerIdsSponsorYPlanAffinityAsync(venta, cancellationToken);

            var datosRequest = new DatosRequestRegistrarPropiedad(
                datosTitular, venta, datosBienes.ProvinciaIdAffinity, datosBienes.CiudadIdAffinity, datosBienes.VendedorIdAffinity,
                datosBienes.TipoCuentaIdAffinity, datosBienes.TieneCoberturaContenido, datosBienes.TieneCoberturaEstructura,
                datosBienes.EstructuraId, datosBienes.NombreNegocio, datosBienes.Direccion, datosBienes.Email, datosBienes.Telefono, datosBienes.TipoTelefonoId,
                inmueble, datosBienes.CodigoIdentificacion ?? ValoresAdicionales.Cedula, detailPlanIdAffinity, datosBienes.DatosFacturacion, datosBienes.NumeroCuenta);
            var registrarPropiedadRequest = _dependencias.ConstruccionRequestServicio.ConstruirRequestRegistrarPropiedad(datosRequest);

            return await EnviarRegistroPropiedadAsync(
                registrarPropiedadRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            LogErrorRegistroAffinity(ex, venta, "propiedad");
            throw;
        }
    }

    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        ClienteEntity? clienteTitular,
        CancellationToken cancellationToken)
    {
        return await ObtenerIntervinienteTitularAsyncConRepositorio(clienteTitular, _dependencias.IntervinienteRepositorio, cancellationToken);
    }

    private static async Task<Interviniente> ObtenerIntervinienteTitularAsyncConRepositorio(
        ClienteEntity? clienteTitular,
        IIntervinienteRepositorio intervinienteRepositorio,
        CancellationToken cancellationToken)
    {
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
        
        if (!string.IsNullOrWhiteSpace(codigoGeneroOriginal) &&
            Guid.TryParse(codigoGeneroOriginal, out _))
        {
            return codigoGeneroOriginal;
        }
        
        return NormalizacionCodigosAffinityHelper.NormalizarCodigoGenero(codigoGeneroOriginal);
    }

    private static async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync()
    {
        return (ValoresAdicionales.VendedorIdAffinityFallback, null);
    }


    private async Task<(string? numeroCertificado, long? contractId, int? contractStatusId)> EnviarRegistroPersonaAsync(
        object registrarPersonaRequest,
        CancellationToken cancellationToken,
        bool escribirIntercambioAffinityEnConsola,
        Guid idVentas)
    {
        var (numeroCertificado, contractId, contractStatusId) = await EnviarRegistroAffinityAsync(
            registrarPersonaRequest,
            async (jsonBody, ct) => await _dependencias.CatalogosGrpcClient.RegistrarPersonaAsync(jsonBody, ct),
            "persona",
            cancellationToken,
            escribirIntercambioAffinityEnConsola,
            idVentas);
        return (numeroCertificado, contractId, contractStatusId);
    }

    private async Task<Inmueble> ObtenerInmuebleDeVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var inmuebles = await _dependencias.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas, cancellationToken);
        
        if (inmuebles == null || inmuebles.Count == 0)
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: no se encontraron inmuebles para la venta {idVentas}.");
        }

        return inmuebles.FirstOrDefault(i => i.Activo) ?? inmuebles[0];
    }

    private async Task<(DatosCliente DatosCliente, Interviniente Interviniente, int GeneroId, DatosUbicacionAffinity DatosUbicacion, DatosContactoAffinity DatosContacto)?> PrepararDatosContratanteParaHolderAsync(
        Guid idClienteContratante,
        Interviniente? intervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteRepositorio1 = await _dependencias.RepositorioFactory.CrearClienteRepositorioAsync(cancellationToken);
            var intervinienteRepositorio2 = await _dependencias.RepositorioFactory.CrearIntervinienteRepositorioAsync(cancellationToken);
            
            // Secuencial para evitar uso concurrente del mismo DbContext
            var clienteContratante = await clienteRepositorio1.ObtenerPorIdAsync(idClienteContratante, cancellationToken);
            if (clienteContratante == null)
            {
                return null;
            }

            var datosContratante = await _dependencias.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(idClienteContratante, cancellationToken);
            var intervinienteContratante = await ObtenerIntervinienteTitularAsyncConRepositorio(clienteContratante, intervinienteRepositorio2, cancellationToken);
            
            var (idProvinciaContratante, idCiudadContratante) = ExtraerGuidsProvinciaYCiudad(
                intervinienteContratante.IdCatProvincia, intervinienteContratante.IdCatCiudad);
            
            ValidacionesAffinityHelper.ValidarIdsProvinciaYCiudad(idProvinciaContratante, idCiudadContratante);
            
            var codigoGeneroContratante = PrepararDatosGenero(clienteContratante);
            var esGeneroGuidContratante = Guid.TryParse(codigoGeneroContratante, out var guidGeneroContratante);
            
            var (provinciaIdAffinityContratante, ciudadIdAffinityContratante, generoIdAffinityContratante) = 
                await ObtenerIdsAffinityUbicacionYGeneroAsync(
                    idProvinciaContratante!.Value, idCiudadContratante!.Value,
                    esGeneroGuidContratante, guidGeneroContratante, codigoGeneroContratante, cancellationToken);
            
            (string? telefonoContratante, string? tipoTelefonoAcronimoContratante, string? emailContratante) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosContactoServicio.PrepararDatosContactoAsync(
                intervinienteContratante, intervinienteFacturacion, idClienteContratante, clienteContratante.TelefonoTrabajo, cancellationToken);
            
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
                    { ClavesLoggingCore.IdClientes, idClienteContratante.ToString() }
                });
            return null;
        }
    }



    private async Task<(string? numeroCertificado, long? contratoId, int? idEstadoAffinity)> EnviarRegistroPropiedadAsync(
        object registrarPropiedadRequest,
        CancellationToken cancellationToken)
    {
        var (numeroCertificado, contractId, contractStatusId) = await EnviarRegistroAffinityAsync(
            registrarPropiedadRequest,
            async (json, ct) => await _dependencias.CatalogosGrpcClient.RegistrarPropiedadAsync(json, ct),
            "propiedad",
            cancellationToken);

        return (numeroCertificado, contractId, contractStatusId);
    }


    private async Task<(string? numeroCertificado, long? contractId, int? contractStatusId)> EnviarRegistroAffinityAsync(
        object request,
        Func<string, CancellationToken, Task<CatalogoRespuestaDto>> llamadaGrpc,
        string tipoRegistro,
        CancellationToken cancellationToken,
        bool escribirIntercambioAffinityEnConsola = false,
        Guid? idVentasParaConsola = null)
    {
        var jsonBody = JsonSerializer.Serialize(request);
        try
        {
            if (escribirIntercambioAffinityEnConsola)
            {
                var idTxt = idVentasParaConsola?.ToString() ?? "?";
                Console.WriteLine($"{PrefijoConsolaAffinityVentaConCliente} IdVentas={idTxt} — JSON enviado (sales/person):");
                Console.WriteLine(jsonBody);
            }

            var respuestaGrpc = await llamadaGrpc(jsonBody, cancellationToken);

            if (escribirIntercambioAffinityEnConsola)
            {
                Console.WriteLine(
                    $"{PrefijoConsolaAffinityVentaConCliente} Exito={respuestaGrpc.Exito} TotalRegistros={respuestaGrpc.TotalRegistros} Mensaje={respuestaGrpc.Mensaje ?? string.Empty}");
                Console.WriteLine($"{PrefijoConsolaAffinityVentaConCliente} JSON respuesta (DatosJson):");
                Console.WriteLine(string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson) ? "(vacío o null)" : respuestaGrpc.DatosJson);
            }

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar {tipoRegistro} en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);
            var (numeroCertificado, contractId, contractStatusId) = RespuestaAffinityHelper.ExtraerDatosRespuesta(respuesta);

            if (escribirIntercambioAffinityEnConsola)
            {
                Console.WriteLine(
                    $"{PrefijoConsolaAffinityVentaConCliente} Extraído: NumeroCertificado={numeroCertificado ?? "null"} ContractId={contractId?.ToString() ?? "null"} ContractStatusId={contractStatusId?.ToString() ?? "null"}");
            }

            return (numeroCertificado, contractId, contractStatusId);
        }
        catch (Exception ex)
        {
            if (escribirIntercambioAffinityEnConsola)
            {
                Console.WriteLine(
                    $"{PrefijoConsolaAffinityVentaConCliente} Error tras enviar; payload fue el JSON de arriba. Excepción: {ex.Message}");
            }

            _loggerEventGrid.Error(
                $"Error al registrar {tipoRegistro} en Affinity mediante gRPC",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    /// <summary>
    /// DTO para parámetros de ubicación
    /// </summary>
    private sealed class DatosUbicacionGuid
    {
        public Guid? IdProvincia { get; init; }
        public Guid? IdCiudad { get; init; }
    }

    /// <summary>
    /// DTO para parámetros de intervinientes
    /// </summary>
    private sealed class DatosIntervinientesBienes
    {
        public required Interviniente IntervinienteTitular { get; init; }
        public Interviniente? IntervinienteFacturacion { get; init; }
        public required Guid IdClienteTipoTitular { get; init; }
        /// <summary>Opcional. Para usar TelefonoTrabajo como fallback si no hay celular ni casa (titular).</summary>
        public ClienteEntity? ClienteTitular { get; init; }
        /// <summary>Opcional. Cliente facturador para usar TelefonoTrabajo en facturación (celular → casa → oficina).</summary>
        public ClienteEntity? ClienteFacturador { get; init; }
    }

    private async Task<(int ProvinciaIdAffinity, int CiudadIdAffinity, int VendedorIdAffinity, int TipoCuentaIdAffinity, string NumeroCuenta, string CodigoIdentificacion, string Email, DatosFacturacionAffinity? DatosFacturacion, string Telefono, int TipoTelefonoId, string Direccion, bool TieneCoberturaContenido, bool TieneCoberturaEstructura, int? EstructuraId, string? NombreNegocio)> PrepararDatosComunesParaBienesAsync(
        DatosUbicacionGuid datosUbicacion,
        DatosIntervinientesBienes datosIntervinientes,
        string? tipoIdentificacion,
        MetodoPagoCliente? metodoPagoActivo,
        Inmueble inmueble,
        CancellationToken cancellationToken)
    {
        // Secuencial para evitar uso concurrente del mismo DbContext (p. ej. con ObtenerEmailDesdeContactosAsync más abajo).
        var (provinciaIdAffinity, ciudadIdAffinity) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosUbicacionServicio.ObtenerIdsAffinityDesdeInmuebleAsync(
            datosUbicacion.IdProvincia, datosUbicacion.IdCiudad, cancellationToken);
        var vendedorIdAffinity = await _dependencias.ObtencionVendedorAffinityServicio.ObtenerVendedorIdAffinityConFallbackAsync(cancellationToken);
        var (_, numeroCuenta, tipoCuentaIdAffinity) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoParaBienesAsync(
            metodoPagoActivo, cancellationToken);
        var codigo = ValoresAdicionales.Cedula;
        if (!string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            var codigoObtenido = await _dependencias.ConversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                tipoIdentificacion, cancellationToken);
            if (!string.IsNullOrWhiteSpace(codigoObtenido))
            {
                codigo = codigoObtenido;
            }
        }
        var codigoIdentificacion = codigo;
        
        var email = datosIntervinientes.IntervinienteTitular.CorreoElectronico ?? datosIntervinientes.IntervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await _dependencias.ObtencionEmailContactoServicio.ObtenerEmailDesdeContactosAsync(datosIntervinientes.IdClienteTipoTitular, cancellationToken);
        }

        email ??= string.Empty;
        var datosFacturacion = datosIntervinientes.IntervinienteFacturacion != null
            ? await _dependencias.ServiciosPreparacionDatos.PreparacionDatosFacturacionServicio.PrepararDatosFacturacionAsync(
                datosIntervinientes.IntervinienteFacturacion,
                datosIntervinientes.ClienteFacturador?.TelefonoTrabajo,
                cancellationToken)
            : null;
        
        var telefonoTrabajo = datosIntervinientes.ClienteTitular?.TelefonoTrabajo;
        var (telefono, tipoTelefonoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(datosIntervinientes.IntervinienteTitular, telefonoTrabajo);
        var direccion = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
        var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, datosIntervinientes.IntervinienteTitular);
        var tieneCoberturaContenido = true;
        
        return (
            provinciaIdAffinity, ciudadIdAffinity, vendedorIdAffinity, tipoCuentaIdAffinity, numeroCuenta,
            codigoIdentificacion ?? ValoresAdicionales.Cedula, email, datosFacturacion,
            telefono, tipoTelefonoId, direccion, tieneCoberturaContenido,
            tieneCoberturaEstructura, estructuraId, nombreNegocio
        );
    }

    /// <summary>
    /// DTO para parámetros de preparación de datos comunes
    /// </summary>
    private sealed class ParametrosPreparacionDatosComunes
    {
        public required Interviniente IntervinienteTitular { get; init; }
        public Interviniente? IntervinienteFacturacion { get; init; }
        public ClienteEntity? ClienteTitular { get; init; }
        public Guid? IdProvincia { get; init; }
        public Guid? IdCiudad { get; init; }
        public required Guid IdClienteTipoTitular { get; init; }
        public MetodoPagoCliente? MetodoPagoActivo { get; init; }
    }

    private async Task<(int GeneroIdAffinity, DatosUbicacionAffinity DatosUbicacion, DatosContactoAffinity DatosContacto, DatosMetodoPagoAffinity DatosMetodoPago, DatosVendedorZonaAffinity DatosVendedorZona)> PrepararDatosComunesParaRegistroAsync(
        ParametrosPreparacionDatosComunes parametros,
        CancellationToken cancellationToken)
    {
        var codigoGenero = PrepararDatosGenero(parametros.ClienteTitular);
        var esGeneroGuid = Guid.TryParse(codigoGenero, out var guidGenero);
        
        ValidacionesAffinityHelper.ValidarIdsProvinciaYCiudad(parametros.IdProvincia, parametros.IdCiudad);
        
        var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await ObtenerIdsAffinityUbicacionYGeneroAsync(
            parametros.IdProvincia!.Value, parametros.IdCiudad!.Value, esGeneroGuid, guidGenero, codigoGenero, cancellationToken);
        
        var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
        var telefonoTrabajo = parametros.ClienteTitular?.TelefonoTrabajo;
        var (telefono, tipoTelefonoAcronimo, email) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosContactoServicio.PrepararDatosContactoAsync(
            parametros.IntervinienteTitular, parametros.IntervinienteFacturacion, parametros.IdClienteTipoTitular, telefonoTrabajo, cancellationToken);
        var (_, numeroCuentaFinal, tipoCuentaIdAffinity) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoAsync(
            parametros.MetodoPagoActivo, cancellationToken);
        
        return (
            generoIdAffinity,
            new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity),
            new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email),
            new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuentaFinal),
            new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity)
        );
    }

    private static (Guid? idProvincia, Guid? idCiudad) ExtraerGuidsProvinciaYCiudad(
        string? idCatProvincia, string? idCatCiudad)
    {
        Guid? idProvincia = null;
        Guid? idCiudad = null;
        
        if (Guid.TryParse(idCatProvincia, out var guidProvincia))
        {
            idProvincia = guidProvincia;
        }
        
        if (Guid.TryParse(idCatCiudad, out var guidCiudad))
        {
            idCiudad = guidCiudad;
        }
        
        return (idProvincia, idCiudad);
    }

    private async Task<(DatosCliente? DatosCliente, Interviniente? Interviniente, int? GeneroId, DatosUbicacionAffinity? DatosUbicacion, DatosContactoAffinity? DatosContacto, string? CodigoIdentificacion)> PrepararDatosContratanteSiEsNecesarioAsync(
        int idTipoCliente,
        Guid idClienteTipoContratante,
        Interviniente? intervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        if (idTipoCliente != ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            return (null, null, null, null, null, null);
        }

        var datosContratantePreparados = await PrepararDatosContratanteParaHolderAsync(
            idClienteTipoContratante, intervinienteFacturacion, cancellationToken);
        
        if (datosContratantePreparados == null)
        {
            return (null, null, null, null, null, null);
        }

        var codigoIdentificacionContratante = ValoresAdicionales.Cedula;
        if (!string.IsNullOrWhiteSpace(datosContratantePreparados.Value.DatosCliente.TipoIdentificacion))
        {
            var codigoObtenido = await _dependencias.ConversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                datosContratantePreparados.Value.DatosCliente.TipoIdentificacion, cancellationToken);
            if (!string.IsNullOrWhiteSpace(codigoObtenido))
            {
                codigoIdentificacionContratante = codigoObtenido;
            }
        }

        return (
            datosContratantePreparados.Value.DatosCliente,
            datosContratantePreparados.Value.Interviniente,
            datosContratantePreparados.Value.GeneroId,
            datosContratantePreparados.Value.DatosUbicacion,
            datosContratantePreparados.Value.DatosContacto,
            codigoIdentificacionContratante
        );
    }

    private void LogErrorRegistroAffinity(Exception ex, Venta venta, string tipoRegistro)
    {
        _loggerEventGrid.Error(
            $"Error al registrar {tipoRegistro} en Affinity",
            ex,
            new Dictionary<string, string>
            {
                { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() }
            });
    }

    private async Task<(int provinciaIdAffinity, int ciudadIdAffinity, int generoIdAffinity)> ObtenerIdsAffinityUbicacionYGeneroAsync(
        Guid idProvincia, Guid idCiudad, bool esGeneroGuid, Guid? guidGenero, string? codigoGenero, CancellationToken cancellationToken)
    {
        // Secuencial para evitar uso concurrente del mismo DbContext en el flujo de certificados.
        var provinciaIdAffinityNullable = await _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(idProvincia, cancellationToken);
        var ciudadIdAffinityNullable = await _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(idCiudad, cancellationToken);
        var generoIdAffinityNullable = esGeneroGuid
            ? await _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityGeneroDesdeGuidAsync(guidGenero!.Value, cancellationToken)
            : await _dependencias.ConversionCodigosAffinityServicio.ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero!, cancellationToken);
        
        ValidarIdAffinityProvincia(provinciaIdAffinityNullable, idProvincia);
        ValidarIdAffinityCiudad(ciudadIdAffinityNullable, idCiudad);
        ValidarIdAffinityGenero(generoIdAffinityNullable, esGeneroGuid, guidGenero, codigoGenero);
        
        return (provinciaIdAffinityNullable!.Value, ciudadIdAffinityNullable!.Value, generoIdAffinityNullable!.Value);
    }

    private static void ValidarIdAffinityProvincia(int? provinciaIdAffinity, Guid idProvincia)
    {
        if (!provinciaIdAffinity.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener ID de Affinity para la provincia del titular. " +
                $"IdCatProvincia: {idProvincia}.");
        }
    }

    private static void ValidarIdAffinityCiudad(int? ciudadIdAffinity, Guid idCiudad)
    {
        if (!ciudadIdAffinity.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener ID de Affinity para la ciudad del titular. " +
                $"IdCatCiudad: {idCiudad}.");
        }
    }

    private static void ValidarIdAffinityGenero(int? generoIdAffinity, bool esGeneroGuid, Guid? guidGenero, string? codigoGenero)
    {
        if (!generoIdAffinity.HasValue)
        {
            var mensajeGenero = esGeneroGuid
                ? $"No se pudo obtener ID de Affinity para el género del titular. IdCatGenero: {guidGenero}."
                : $"No se pudo convertir el código de género '{codigoGenero}' a ID de Affinity.";
            throw new InvalidOperationException(mensajeGenero);
        }
    }

    private async Task<(int idSponsor, int detailPlanIdAffinity)> ObtenerIdsSponsorYPlanAffinityAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var idSponsor = await ObtenerIdSponsorAffinityAsync(venta, cancellationToken);
        var detailPlanIdAffinity = await ObtenerDetailPlanIdAffinityAsync(venta, idSponsor, cancellationToken);
        return (idSponsor, detailPlanIdAffinity);
    }

    private async Task<int> ObtenerIdSponsorAffinityAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var (idSponsor, encontradoSponsor) = await _dependencias.ServicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(
            venta.IdCompania,
            cancellationToken);

        if (!encontradoSponsor || !idSponsor.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el idSponsor (IdAffinity) para la compañía {venta.IdCompania}.");
        }

        return idSponsor.Value;
    }

    private async Task<int> ObtenerDetailPlanIdAffinityAsync(
        Venta venta,
        int idSponsor,
        CancellationToken cancellationToken)
    {
        var detailPlanIdAffinityNullable = await _dependencias.ObtencionDatosPlanServicio.ObtenerDetailPlanIdDesdeCatalogoAsync(
            idSponsor,
            venta.IdGrupoProducto,
            venta.IdPlan,
            cancellationToken);

        if (detailPlanIdAffinityNullable.HasValue)
        {
            return detailPlanIdAffinityNullable.Value;
        }

        var mensajeError = $"No se pudo obtener el detail_plan_id del catálogo de Affinity para el plan {venta.IdPlan} " +
            $"del grupo de producto {venta.IdGrupoProducto} con idSponsor {idSponsor}.";

        _loggerEventGrid.Error(
            mensajeError,
            null,
            new Dictionary<string, string>
            {
                { ClavesLoggingCore.IdVentas, venta.IdVentas.ToString() },
                { ClavesLoggingCore.IdPlan, venta.IdPlan.ToString() },
                { "IdSponsor", idSponsor.ToString() },
                { "IdGrupoProducto", venta.IdGrupoProducto.ToString() }
            });

        throw new InvalidOperationException(mensajeError);
    }
}
