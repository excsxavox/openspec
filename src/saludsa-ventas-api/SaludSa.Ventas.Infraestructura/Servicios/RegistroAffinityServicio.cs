using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para registrar en Affinity
/// </summary>
public class RegistroAffinityServicio : IRegistroAffinityServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IPreparacionDatosUbicacionServicio _preparacionDatosUbicacionServicio;
    private readonly IPreparacionDatosContactoServicio _preparacionDatosContactoServicio;
    private readonly IPreparacionDatosMetodoPagoServicio _preparacionDatosMetodoPagoServicio;
    private readonly IPreparacionDatosFacturacionServicio _preparacionDatosFacturacionServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;

    public RegistroAffinityServicio(
        DependenciasRepositoriosVenta repositorios,
        ILoggerPort loggerEventGrid,
        DependenciasGrpcClientes grpcClientes,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IPreparacionDatosUbicacionServicio preparacionDatosUbicacionServicio,
        IPreparacionDatosContactoServicio preparacionDatosContactoServicio,
        IPreparacionDatosMetodoPagoServicio preparacionDatosMetodoPagoServicio,
        IPreparacionDatosFacturacionServicio preparacionDatosFacturacionServicio,
        IConstruccionRequestServicio construccionRequestServicio)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _preparacionDatosUbicacionServicio = preparacionDatosUbicacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosUbicacionServicio));
        _preparacionDatosContactoServicio = preparacionDatosContactoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosContactoServicio));
        _preparacionDatosMetodoPagoServicio = preparacionDatosMetodoPagoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosMetodoPagoServicio));
        _preparacionDatosFacturacionServicio = preparacionDatosFacturacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosFacturacionServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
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
        CancellationToken cancellationToken)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                intervinienteFacturacion, clienteTitular, cancellationToken);
            
            // Preparar datos de ubicación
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
            
            var (codigoProvincia, codigoCiudad) = await _preparacionDatosUbicacionServicio.PrepararDatosUbicacionAsync(
                idProvincia, idCiudad, cancellationToken);
            
            var codigoGenero = PrepararDatosGenero(clienteTitular);
            
            var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await _conversionCodigosAffinityServicio.ConvertirCodigosAIdsAffinityAsync(
                codigoProvincia, codigoCiudad, codigoGenero, cancellationToken);
            
            var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
            
            var (telefono, tipoTelefonoAcronimo, email) = await _preparacionDatosContactoServicio.PrepararDatosContactoAsync(
                intervinienteTitular, intervinienteFacturacion, venta.IdClienteTipoTitular, cancellationToken);
            
            var (_, numeroCuenta, tipoCuentaIdAffinity) = await _preparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoAsync(
                metodoPagoActivo, cancellationToken);
            
            ValidarDatosRequeridosPersona(datosTitular);
            
            var datosUbicacion = new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity);
            var datosContacto = new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email);
            var datosMetodoPago = new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuenta);
            var datosVendedorZona = new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity);
            
            var datosRequest = new DatosRequestRegistrarPersona(
                datosTitular, generoIdAffinity, datosUbicacion, datosVendedorZona,
                intervinienteTitular, datosContacto, venta.IdPlan, datosMetodoPago);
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
                    { ClavesLogging.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLogging.IdPlan, venta.IdPlan.ToString() }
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
        CancellationToken cancellationToken)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                intervinienteFacturacion, clienteTitular, cancellationToken);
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
            
            var (provinciaIdAffinity, ciudadIdAffinity) = await _preparacionDatosUbicacionServicio.ObtenerIdsAffinityDesdeInmuebleAsync(
                idProvincia, idCiudad, cancellationToken);
            var vendedorIdAffinity = await ObtenerVendedorIdAffinityConFallbackAsync();
            var (telefono, tipoTelefonoId) = ObtenerDatosTelefonoParaBienes(intervinienteTitular);
            var email = await ObtenerEmailConFallbackAsync(
                intervinienteTitular, intervinienteFacturacion, venta.IdClienteTipoTitular, cancellationToken);
            var direccion = ConstruirDireccionDesdeInmueble(inmueble);
            var (_, numeroCuenta, tipoCuentaIdAffinity) = await _preparacionDatosMetodoPagoServicio.PrepararDatosMetodoPagoParaBienesAsync(
                metodoPagoActivo, cancellationToken);
            var codigoIdentificacion = await ObtenerCodigoIdentificacionConFallbackAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
            var tieneCoberturaContenido = true; // Por defecto, los bienes tienen cobertura de contenido

            // Preparar datos de facturación si existe interviniente de facturación
            var datosFacturacion = intervinienteFacturacion != null
                ? await _preparacionDatosFacturacionServicio.PrepararDatosFacturacionAsync(intervinienteFacturacion, cancellationToken)
                : null;

            var datosRequest = new DatosRequestRegistrarPropiedad(
                datosTitular, venta, provinciaIdAffinity, ciudadIdAffinity, vendedorIdAffinity,
                tipoCuentaIdAffinity, tieneCoberturaContenido, tieneCoberturaEstructura,
                estructuraId, nombreNegocio, direccion, email, telefono, tipoTelefonoId,
                inmueble, codigoIdentificacion, datosFacturacion, numeroCuenta);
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
                    { ClavesLogging.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLogging.IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }


    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        CancellationToken cancellationToken)
    {
        // Siempre obtener el interviniente del cliente titular para business_name (RazonSocial)
        // No usar intervinienteFacturacion porque puede ser diferente del titular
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
            var respuestaGrpc = await _grpcClientes.CatalogosGrpcClient.RegistrarPersonaAsync(jsonBody, cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar persona en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);

            string? numeroCertificado = null;
            long? ventaId = null;

            if (respuesta.TryGetProperty(ClavesJson.NumeroCertificado, out var certElement))
            {
                numeroCertificado = certElement.GetString();
            }

            if (respuesta.TryGetProperty(ClavesJson.VentaId, out var ventaIdElement))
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
            email = ValoresAdicionales.EmailFallback;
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
            var contactos = await _repositorios.ContactoRepositorio.ConsultarTodosAsync(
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
                new Dictionary<string, string> { { ClavesLogging.IdClientes, idClientes.ToString() } });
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
            var respuestaGrpc = await _grpcClientes.CatalogosGrpcClient.RegistrarPropiedadAsync(jsonBody, cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                throw new InvalidOperationException(
                    $"Error al registrar propiedad en Affinity: {respuestaGrpc.Mensaje}");
            }

            var respuesta = JsonSerializer.Deserialize<JsonElement>(respuestaGrpc.DatosJson);

            string? numeroCertificado = null;
            long? contratoId = null;

            if (respuesta.TryGetProperty(ClavesJson.NumeroCertificado, out var certElement) ||
                respuesta.TryGetProperty(ClavesJson.NumeroCertificadoSnakeCase, out certElement))
            {
                numeroCertificado = certElement.GetString();
            }

            if (respuesta.TryGetProperty(ClavesJson.ContratoId, out var contratoIdElement) ||
                respuesta.TryGetProperty(ClavesJson.ContratoIdSnakeCase, out contratoIdElement) ||
                respuesta.TryGetProperty(ClavesJson.ContratoIdPascalCase, out contratoIdElement))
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
