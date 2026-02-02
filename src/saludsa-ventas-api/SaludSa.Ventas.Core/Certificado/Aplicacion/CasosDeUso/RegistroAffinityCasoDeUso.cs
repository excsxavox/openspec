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
    private readonly IDependenciasRegistroAffinity _dependencias;
    private readonly ILoggerPort _loggerEventGrid;

    public RegistroAffinityCasoDeUso(
        IDependenciasRegistroAffinity dependencias,
        ILoggerPort loggerEventGrid)
    {
        _dependencias = dependencias ?? throw new ArgumentNullException(nameof(dependencias));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            
            ValidarDatosRequeridosPersona(datosTitular);
            
            // Obtener detail_plan_id del catálogo de Affinity
            var (_, detailPlanIdAffinity) = await ObtenerIdsSponsorYPlanAffinityAsync(venta, cancellationToken);
            
            // Obtener idTipoPago desde el método de pago
            var (idTipoPago, _, _, _) = _dependencias.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
            
            // OPTIMIZACIÓN: Paralelizar obtención de códigos de identificación para titular y contratante
            var codigoIdentificacionTitular = await ObtenerCodigoIdentificacionConFallbackAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            
            var datosRequest = new DatosRequestRegistrarPersona(
                datosTitular, datosComunes.GeneroIdAffinity, datosComunes.DatosUbicacion, datosComunes.DatosVendedorZona,
                intervinienteTitular, datosComunes.DatosContacto, venta.IdPlan, datosComunes.DatosMetodoPago, detailPlanIdAffinity,
                idTipoPago, idTipoCliente,
                datosContratanteCompletos.DatosCliente, datosContratanteCompletos.Interviniente, datosContratanteCompletos.GeneroId,
                datosContratanteCompletos.DatosUbicacion, datosContratanteCompletos.DatosContacto,
                codigoIdentificacionTitular, datosContratanteCompletos.CodigoIdentificacion);
            var registrarPersonaRequest = _dependencias.ConstruccionRequestServicio.ConstruirRequestRegistrarPersona(datosRequest);
            
            (string? numeroCertificado, long? ventaId) = await EnviarRegistroPersonaAsync(
                registrarPersonaRequest, cancellationToken);
            
            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            LogErrorRegistroAffinity(ex, venta, "persona");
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
            var (idProvincia, idCiudad) = ExtraerGuidsProvinciaYCiudad(
                inmueble.IdCatProvincia, inmueble.IdCatCiudad);
            
            // Preparar datos comunes para bienes (ubicación, vendedor, método de pago, código identificación, email, facturación)
            var datosBienes = await PrepararDatosComunesParaBienesAsync(
                idProvincia, idCiudad, intervinienteTitular, intervinienteFacturacion,
                venta.IdClienteTipoTitular, datosTitular.TipoIdentificacion,
                metodoPagoActivo, inmueble, cancellationToken);
            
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
        
        return NormalizarCodigoGenero(codigoGeneroOriginal);
    }

    private static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            throw new InvalidOperationException(
                $"No se puede normalizar código de género: el valor está vacío o es null. " +
                $"IdCatGenero debe tener un valor válido (M, F, MASCULINO, FEMENINO, o GUID).");
        }

        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

        if (Guid.TryParse(codigoNormalizado, out var guidGenero))
        {
            throw new InvalidOperationException(
                $"NormalizarCodigoGenero NO debe recibir un GUID. " +
                $"GUID recibido: {guidGenero}.");
        }

        if (codigoNormalizado == "M")
        {
            return ValoresGenero.Masculino;
        }
        
        if (codigoNormalizado == "F")
        {
            return "FEMENINO";
        }

        if (codigoNormalizado == ValoresGenero.Masculino || codigoNormalizado == ValoresGenero.Femenino)
        {
            return codigoNormalizado;
        }

        throw new InvalidOperationException(
            $"No se puede normalizar código de género: '{idCatGenero}' no es un código válido.");
    }

    private static async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync()
    {
        return (ValoresAdicionales.VendedorIdAffinityFallback, null);
    }

    private static void ValidarIdsProvinciaYCiudad(Guid? idProvincia, Guid? idCiudad)
    {
        if (!idProvincia.HasValue)
        {
            throw new InvalidOperationException(
                "El IdCatProvincia del titular no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        if (!idCiudad.HasValue)
        {
            throw new InvalidOperationException(
                "El IdCatCiudad del titular no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }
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
        return await EnviarRegistroAffinityAsync(
            registrarPersonaRequest,
            async (jsonBody, ct) => await _dependencias.CatalogosGrpcClient.RegistrarPersonaAsync(jsonBody, ct),
            "persona",
            cancellationToken);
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
            email = await _dependencias.ObtencionEmailContactoServicio.ObtenerEmailDesdeContactosAsync(idClienteTipoTitular, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {idClienteTipoTitular}");
        }

        return email;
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
            
            var clienteContratanteTask = clienteRepositorio1.ObtenerPorIdAsync(idClienteContratante, cancellationToken);
            var datosContratanteTask = _dependencias.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(idClienteContratante, cancellationToken);
            
            await Task.WhenAll(clienteContratanteTask, datosContratanteTask);
            
            var clienteContratante = await clienteContratanteTask;
            if (clienteContratante == null)
            {
                return null;
            }

            var datosContratante = await datosContratanteTask;
            var intervinienteContratante = await ObtenerIntervinienteTitularAsyncConRepositorio(clienteContratante, intervinienteRepositorio2, cancellationToken);
            
            var (idProvinciaContratante, idCiudadContratante) = ExtraerGuidsProvinciaYCiudad(
                intervinienteContratante.IdCatProvincia, intervinienteContratante.IdCatCiudad);
            
            ValidarIdsProvinciaYCiudad(idProvinciaContratante, idCiudadContratante);
            
            var codigoGeneroContratante = PrepararDatosGenero(clienteContratante);
            var esGeneroGuidContratante = Guid.TryParse(codigoGeneroContratante, out var guidGeneroContratante);
            
            var (provinciaIdAffinityContratante, ciudadIdAffinityContratante, generoIdAffinityContratante) = 
                await ObtenerIdsAffinityUbicacionYGeneroAsync(
                    idProvinciaContratante!.Value, idCiudadContratante!.Value,
                    esGeneroGuidContratante, guidGeneroContratante, codigoGeneroContratante, cancellationToken);
            
            (string? telefonoContratante, string? tipoTelefonoAcronimoContratante, string? emailContratante) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosContactoServicio.PrepararDatosContactoAsync(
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
                    { ClavesLoggingCore.IdClientes, idClienteContratante.ToString() }
                });
            return null;
        }
    }

    private static string ConstruirDireccionDesdeInmueble(Inmueble inmueble)
    {
        var partesDireccion = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
        {
            partesDireccion.Add(inmueble.CallePrincipal.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
        {
            partesDireccion.Add(inmueble.CalleSecundaria.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
        {
            partesDireccion.Add(inmueble.Sector.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partesDireccion.Add(inmueble.NombreConjunto.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partesDireccion.Add($"Mzna. {inmueble.NumeroManzana.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
        {
            partesDireccion.Add($"Casa {inmueble.NumeroCasa.Trim()}");
        }

        if (partesDireccion.Count == 0)
        {
            return "Dirección no especificada";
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

    private async Task<string?> ObtenerCodigoIdentificacionConFallbackAsync(
        string? tipoIdentificacion,
        CancellationToken cancellationToken)
    {
        var codigoIdentificacion = ValoresAdicionales.Cedula;
        
        if (!string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            var codigoIdentificacionObtenido = await _dependencias.ConversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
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
        var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest);
        
        _loggerEventGrid.Info(
            "Enviando request de registrar propiedad a catálogos",
            new Dictionary<string, string>
            {
                { "JsonBody", jsonBody.Length > 1000 ? string.Concat(jsonBody.AsSpan(0, 1000), "...") : jsonBody }
            });
        
        var (numeroCertificado, ventaId) = await EnviarRegistroAffinityAsync(
            registrarPropiedadRequest,
            async (json, ct) => await _dependencias.CatalogosGrpcClient.RegistrarPropiedadAsync(json, ct),
            "propiedad",
            cancellationToken);
        
        return (numeroCertificado, ventaId);
    }

    private async Task<(string? numeroCertificado, long? ventaId)> EnviarRegistroAffinityAsync(
        object request,
        Func<string, CancellationToken, Task<CatalogoRespuestaDto>> llamadaGrpc,
        string tipoRegistro,
        CancellationToken cancellationToken)
    {
        try
        {
            var jsonBody = JsonSerializer.Serialize(request);
            
            var respuestaGrpc = await llamadaGrpc(jsonBody, cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar {tipoRegistro} en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);

            string? numeroCertificado = null;
            long? ventaId = null;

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
            else if ((respuesta.TryGetProperty(ClavesJsonCore.ContratoId, out var contratoIdElement) ||
                      respuesta.TryGetProperty(ClavesJsonCore.ContratoIdSnakeCase, out contratoIdElement) ||
                      respuesta.TryGetProperty(ClavesJsonCore.ContratoIdPascalCase, out contratoIdElement)) &&
                     contratoIdElement.ValueKind == JsonValueKind.Number)
            {
                ventaId = contratoIdElement.GetInt64();
            }

            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al registrar {tipoRegistro} en Affinity mediante gRPC",
                ex,
                new Dictionary<string, string>());
            throw;
        }
    }

    private async Task<(int ProvinciaIdAffinity, int CiudadIdAffinity, int VendedorIdAffinity, int TipoCuentaIdAffinity, string NumeroCuenta, string CodigoIdentificacion, string Email, DatosFacturacionAffinity? DatosFacturacion, string Telefono, int TipoTelefonoId, string Direccion, bool TieneCoberturaContenido, bool TieneCoberturaEstructura, int? EstructuraId, string? NombreNegocio)> PrepararDatosComunesParaBienesAsync(
        Guid? idProvincia,
        Guid? idCiudad,
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        string? tipoIdentificacion,
        MetodoPagoCliente? metodoPagoActivo,
        Inmueble inmueble,
        CancellationToken cancellationToken)
    {
        var ubicacionTask = _dependencias.ServiciosPreparacionDatos.PreparacionDatosUbicacionServicio.ObtenerIdsAffinityDesdeInmuebleAsync(
            idProvincia, idCiudad, cancellationToken);
        var vendedorTask = _dependencias.ObtencionVendedorAffinityServicio.ObtenerVendedorIdAffinityConFallbackAsync(cancellationToken);
        var metodoPagoTask = _dependencias.ServiciosPreparacionDatos.PreparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoParaBienesAsync(
            metodoPagoActivo, cancellationToken);
        var codigoIdentificacionTask = ObtenerCodigoIdentificacionConFallbackAsync(
            tipoIdentificacion, cancellationToken);
        
        await Task.WhenAll(ubicacionTask, vendedorTask, metodoPagoTask, codigoIdentificacionTask);
        
        var (provinciaIdAffinity, ciudadIdAffinity) = await ubicacionTask;
        var vendedorIdAffinity = await vendedorTask;
        var (_, numeroCuenta, tipoCuentaIdAffinity) = await metodoPagoTask;
        var codigoIdentificacion = await codigoIdentificacionTask;
        
        var email = await ObtenerEmailConFallbackAsync(
            intervinienteTitular, intervinienteFacturacion, idClienteTipoTitular, cancellationToken);
        var datosFacturacion = intervinienteFacturacion != null
            ? await _dependencias.ServiciosPreparacionDatos.PreparacionDatosFacturacionServicio.PrepararDatosFacturacionAsync(intervinienteFacturacion, cancellationToken)
            : null;
        
        var (telefono, tipoTelefonoId) = ObtenerDatosTelefonoParaBienes(intervinienteTitular);
        var direccion = ConstruirDireccionDesdeInmueble(inmueble);
        var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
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
        
        ValidarIdsProvinciaYCiudad(parametros.IdProvincia, parametros.IdCiudad);
        
        var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await ObtenerIdsAffinityUbicacionYGeneroAsync(
            parametros.IdProvincia!.Value, parametros.IdCiudad!.Value, esGeneroGuid, guidGenero, codigoGenero, cancellationToken);
        
        var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
        var (telefono, tipoTelefonoAcronimo, email) = await _dependencias.ServiciosPreparacionDatos.PreparacionDatosContactoServicio.PrepararDatosContactoAsync(
            parametros.IntervinienteTitular, parametros.IntervinienteFacturacion, parametros.IdClienteTipoTitular, cancellationToken);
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

        var codigoIdentificacionContratante = await ObtenerCodigoIdentificacionConFallbackAsync(
            datosContratantePreparados.Value.DatosCliente.TipoIdentificacion, cancellationToken);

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
        var provinciaTask = _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(idProvincia, cancellationToken);
        var ciudadTask = _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(idCiudad, cancellationToken);
        
        var generoTask = esGeneroGuid
            ? _dependencias.ConversionCodigosAffinityServicio.ObtenerIdAffinityGeneroDesdeGuidAsync(guidGenero!.Value, cancellationToken)
            : _dependencias.ConversionCodigosAffinityServicio.ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero!, cancellationToken);
        
        await Task.WhenAll(provinciaTask, ciudadTask, generoTask);
        
        var provinciaIdAffinityNullable = await provinciaTask;
        var ciudadIdAffinityNullable = await ciudadTask;
        var generoIdAffinityNullable = await generoTask;
        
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
