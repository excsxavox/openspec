using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Contexto que encapsula las dependencias de CreadorVentaCompletaHelper
/// para reducir el número de parámetros del constructor
/// </summary>
public sealed record CreadorVentaCompletaContext(
    IVentaRepositorio VentaRepositorio,
    IMetodoPagoRepositorio MetodoPagoRepositorio,
    IDocumentoRepositorio DocumentoRepositorio,
    IInmuebleRepositorio InmuebleRepositorio,
    IMetodoPagoClienteRepositorio MetodoPagoClienteRepositorio,
    IAgregarMetodoPagoClienteCasoDeUso AgregarMetodoPagoClienteCasoDeUso,
    ISeguridadGrpcClient SeguridadGrpcClient,
    ILogger<CreadorVentaCompletaHelper> Logger);

/// <summary>
/// Helper para crear una venta completa con todas sus relaciones
/// Reutiliza GuardarVentaCompletaRequest para mantener consistencia
/// </summary>
public class CreadorVentaCompletaHelper
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IAgregarMetodoPagoClienteCasoDeUso _agregarMetodoPagoClienteCasoDeUso;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<CreadorVentaCompletaHelper> _logger;

    private const string PROPOSITO_DATOS_FINANCIEROS = "SaludSa.DatosFinancieros";

    public CreadorVentaCompletaHelper(
        IVentaRepositorio ventaRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IAgregarMetodoPagoClienteCasoDeUso agregarMetodoPagoClienteCasoDeUso,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<CreadorVentaCompletaHelper> logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _agregarMetodoPagoClienteCasoDeUso = agregarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(agregarMetodoPagoClienteCasoDeUso));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<VentaDto>> CrearVentaCompletaAsync(
        GuardarVentaCompletaRequest request,
        ClienteInfo contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        try
        {
            var ventaGuardada = await CrearVentaAsync(request, idCompania, usuarioAuditoria, cancellationToken);
            
            // NOTA: La creación de métodos de pago en Ventas.MetodosPago fue eliminada porque la tabla fue eliminada.
            // Los métodos de pago ahora se gestionan a través de Clientes.MetodosPago (MetodosPagoCliente).
            // Los métodos de pago se procesan en CrearEntidadesRelacionadasAsync -> CrearMetodosPagoAsync

            await CrearEntidadesRelacionadasAsync(request, ventaGuardada.IdVentas, usuarioAuditoria, cancellationToken);

            var ventaDto = MapearAVentaDto(ventaGuardada);
            return Resultado<VentaDto>.Exito(ventaDto);
        }
        catch (Exception ex)
        {
            var mensajeError = ex.Message;
            var innerException = ex.InnerException?.Message ?? "No hay excepción interna";
            
            // Si es una DbUpdateException, incluir más detalles
            if (ex is Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                mensajeError = $"Error al guardar en la base de datos: {dbEx.InnerException?.Message ?? dbEx.Message}";
            }
            else if (ex.InnerException != null)
            {
                mensajeError = $"{ex.Message} | Detalles: {ex.InnerException.Message}";
            }
            
            _logger.LogError(ex, "Error al crear venta completa. InnerException: {InnerException}", innerException);
            return Resultado<VentaDto>.Fallo($"Error al crear venta: {mensajeError}");
        }
    }

    #region Métodos Auxiliares para Refactorización

    private async Task CrearEntidadesRelacionadasAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        await CrearDocumentosAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        await CrearInmueblesAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        await CrearMetodosPagoAsync(request, usuarioAuditoria, cancellationToken);
    }

    private async Task<Venta> CrearVentaAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdVentasPadre = request.IdVentasPadre,
            IdCompania = idCompania,
            IdClienteTipoContratante = request.IdClienteTipoContratante,
            IdClienteTipoTitular = request.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion,
            IdGrupoProducto = request.IdGrupoProducto,
            IdProducto = request.IdProducto,
            IdPlan = request.IdPlan,
            IdCatPeriodicidadPago = request.IdCatPeriodicidadPago,
            Monto = request.Monto,
            IdCatFormaPago = request.IdCatFormaPago,
            IdCatEtapa = request.IdCatEtapa,
            IdCatEstado = estadoVenta,
            IdCatTipoVenta = request.IdCatTipoVenta,
            IdVendedor = request.IdVendedor,
            IdJerarquiaZona = request.IdJerarquiaZona,
            IdLugar = request.IdLugar,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        return await _ventaRepositorio.CrearAsync(venta, cancellationToken);
    }


    private async Task<Resultado<string>> ObtenerInformacionMetodoPagoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
            metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
        {
            return await ObtenerInformacionDesdeMetodoPagoClienteAsync(
                metodoPagoRequest, request, cancellationToken);
        }

        if (metodoPagoRequest.TarjetaCredito != null || metodoPagoRequest.TransferenciaBancaria != null)
        {
            return await CrearMetodoPagoClienteYObtenerInformacionAsync(
                metodoPagoRequest, request, usuarioAuditoria, cancellationToken);
        }

        var informacionJson = SerializarInformacionMetodoPago(metodoPagoRequest);
        return Resultado<string>.Exito(informacionJson);
    }

    private async Task<Resultado<string>> ObtenerInformacionDesdeMetodoPagoClienteAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken)
    {
        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            metodoPagoRequest.IdMetodosPagoCliente!.Value, cancellationToken);

        if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
        {
            return Resultado<string>.Fallo(
                $"No se encontró el método de pago del cliente con ID {metodoPagoRequest.IdMetodosPagoCliente}");
        }

        if (metodoPagoCliente.IdClientes != request.IdClienteTipoContratante &&
            metodoPagoCliente.IdClientes != request.IdClienteTipoTitular)
        {
            return Resultado<string>.Fallo(
                "El método de pago del cliente no pertenece al cliente contratante ni al titular de esta venta");
        }

        return Resultado<string>.Exito(metodoPagoCliente.InformacionMetodoPago);
    }

    private async Task<Resultado<string>> CrearMetodoPagoClienteYObtenerInformacionAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validar que el ID del cliente contratante esté disponible
        if (request.IdClienteTipoContratante == Guid.Empty)
        {
            return Resultado<string>.Fallo(
                "No se puede crear un método de pago del cliente porque el ID del cliente contratante no está disponible. " +
                "Asegúrese de que el cliente se haya creado correctamente antes de crear el método de pago.");
        }

        var (tarjetaCreditoProcesada, errorTarjeta) = await ProcesarTarjetaCreditoAsync(
            metodoPagoRequest, cancellationToken);

        if (!string.IsNullOrEmpty(errorTarjeta))
            return Resultado<string>.Fallo(errorTarjeta);

        var agregarMetodoPagoClienteRequest = new AgregarMetodoPagoClienteRequest
        {
            IdClientes = request.IdClienteTipoContratante,
            IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
            UsuarioCreacion = usuarioAuditoria,
            Observaciones = metodoPagoRequest.Observaciones,
            TarjetaCredito = tarjetaCreditoProcesada ?? metodoPagoRequest.TarjetaCredito,
            TransferenciaBancaria = metodoPagoRequest.TransferenciaBancaria
        };

        var resultadoMetodoPagoCliente = await _agregarMetodoPagoClienteCasoDeUso.EjecutarAsync(
            agregarMetodoPagoClienteRequest, cancellationToken);

        if (resultadoMetodoPagoCliente.EsFallido)
        {
            return Resultado<string>.Fallo(
                $"Error al crear método de pago del cliente: {string.Join(", ", resultadoMetodoPagoCliente.Errores)}");
        }

        var metodoPagoClienteCreado = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            resultadoMetodoPagoCliente.Valor!.IdMetodosPago, cancellationToken);

        if (metodoPagoClienteCreado == null)
        {
            return Resultado<string>.Fallo("Error al obtener el método de pago del cliente creado");
        }

        return Resultado<string>.Exito(metodoPagoClienteCreado.InformacionMetodoPago);
    }

    private async Task<(TarjetaCreditoRequest? Tarjeta, string? Error)> ProcesarTarjetaCreditoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        CancellationToken cancellationToken)
    {
        if (metodoPagoRequest.TarjetaCredito == null ||
            string.IsNullOrWhiteSpace(metodoPagoRequest.TarjetaCredito.NumeroTarjeta))
        {
            return (null, null);
        }

        var numeroTarjetaCifradoRSA = metodoPagoRequest.TarjetaCredito.NumeroTarjeta;
        var numeroTarjetaPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
            numeroTarjetaCifradoRSA, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var numeroParaLog = numeroTarjetaPlano?.Length > 4
                ? $"****{numeroTarjetaPlano.Substring(numeroTarjetaPlano.Length - 4)}"
                : "****";
            _logger.LogInformation("Número de tarjeta desencriptado. Últimos 4: {Ultimos4}", numeroParaLog);
        }

        if (string.IsNullOrWhiteSpace(numeroTarjetaPlano))
        {
            return (null, "El número de tarjeta no puede estar vacío");
        }

        var validacion = ValidarFormatoTarjeta(numeroTarjetaPlano);
        if (!string.IsNullOrEmpty(validacion))
        {
            _logger.LogWarning("Validación de tarjeta falló: {Validacion}", validacion);
            return (null, $"Formato de tarjeta inválido: {validacion}");
        }

        var numeroTarjetaCifradoDP = await _seguridadGrpcClient.EncriptarAsync(
            numeroTarjetaPlano, PROPOSITO_DATOS_FINANCIEROS, cancellationToken);

        var tarjetaCreditoProcesada = metodoPagoRequest.TarjetaCredito with
        {
            NumeroTarjeta = numeroTarjetaCifradoDP
        };

        return (tarjetaCreditoProcesada, null);
    }

    private async Task CrearDocumentosAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Documentos == null || request.Documentos.Count == 0)
            return;

        foreach (var documentoRequest in request.Documentos)
        {
            var documento = new Documento
            {
                IdDocumentos = Guid.NewGuid(),
                IdVentas = idVentas,
                IdCatTipoDocumento = documentoRequest.IdCatTipoDocumento,
                NumeroCertificado = documentoRequest.NumeroCertificado,
                Repositorio = documentoRequest.Repositorio,
                NombreArchivo = documentoRequest.NombreArchivo,
                Extension = documentoRequest.Extension,
                Tamanio = documentoRequest.Tamanio,
                IdCatEstadoDocumento = documentoRequest.IdCatEstadoDocumento,
                IdGeneradoPorUsuario = documentoRequest.IdGeneradoPorUsuario,
                FechaGeneracion = documentoRequest.FechaGeneracion ?? DateTime.UtcNow,
                ReferenciaExterna = documentoRequest.ReferenciaExterna,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _documentoRepositorio.CrearAsync(documento, cancellationToken);
        }
    }

    private async Task CrearInmueblesAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Inmuebles == null || request.Inmuebles.Count == 0)
            return;

        foreach (var inmuebleRequest in request.Inmuebles)
        {
            var inmueble = new Inmueble
            {
                IdInmuebles = Guid.NewGuid(),
                IdVentas = idVentas,
                IdCatTipoBien = inmuebleRequest.IdCatTipoBien,
                IdCatProvincia = inmuebleRequest.IdCatProvincia,
                IdCatCiudad = inmuebleRequest.IdCatCiudad,
                CallePrincipal = inmuebleRequest.CallePrincipal,
                CalleSecundaria = inmuebleRequest.CalleSecundaria,
                Sector = inmuebleRequest.Sector,
                NombreConjunto = inmuebleRequest.NombreConjunto,
                NumeroManzana = inmuebleRequest.NumeroManzana,
                NumeroCasa = inmuebleRequest.NumeroCasa,
                AnioConstruccion = inmuebleRequest.AnioConstruccion,
                NumeroPisos = inmuebleRequest.NumeroPisos,
                DistanciaMarMetros = inmuebleRequest.DistanciaMarMetros,
                EsRegionInsular = inmuebleRequest.EsRegionInsular,
                EsZonaUrbana = inmuebleRequest.EsZonaUrbana,
                CumpleValidaciones = inmuebleRequest.CumpleValidaciones,
                Observaciones = inmuebleRequest.Observaciones,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _inmuebleRepositorio.CrearAsync(inmueble, cancellationToken);
        }
    }

    private async Task CrearMetodosPagoAsync(
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.MetodosPago == null || request.MetodosPago.Count == 0)
            return;

        // Validar que el ID del cliente contratante esté disponible
        if (request.IdClienteTipoContratante == Guid.Empty)
        {
            _logger.LogWarning(
                "No se puede crear métodos de pago porque el ID del cliente contratante no está disponible");
            return;
        }

        foreach (var metodoPagoRequest in request.MetodosPago)
        {
            try
            {
                // Si viene IdMetodosPagoCliente, solo validar que exista (no crear nada nuevo)
                if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
                    metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
                {
                    var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
                        metodoPagoRequest.IdMetodosPagoCliente.Value, cancellationToken);

                    if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
                    {
                        _logger.LogWarning(
                            "No se encontró el método de pago del cliente con ID {IdMetodosPagoCliente}",
                            metodoPagoRequest.IdMetodosPagoCliente);
                        continue;
                    }

                    // Validar que el método de pago pertenezca al cliente contratante o titular
                    if (metodoPagoCliente.IdClientes != request.IdClienteTipoContratante &&
                        metodoPagoCliente.IdClientes != request.IdClienteTipoTitular)
                    {
                        _logger.LogWarning(
                            "El método de pago del cliente {IdMetodosPagoCliente} no pertenece al cliente contratante ni al titular",
                            metodoPagoRequest.IdMetodosPagoCliente);
                        continue;
                    }

                    // Método de pago existente, no hacer nada más
                    continue;
                }

                // Si viene TarjetaCredito o TransferenciaBancaria, crear nuevo método de pago del cliente
                if (metodoPagoRequest.TarjetaCredito != null || metodoPagoRequest.TransferenciaBancaria != null)
                {
                    var agregarMetodoPagoClienteRequest = new AgregarMetodoPagoClienteRequest
                    {
                        IdClientes = request.IdClienteTipoContratante,
                        IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                        UsuarioCreacion = usuarioAuditoria,
                        Observaciones = metodoPagoRequest.Observaciones,
                        TarjetaCredito = metodoPagoRequest.TarjetaCredito,
                        TransferenciaBancaria = metodoPagoRequest.TransferenciaBancaria
                    };

                    var resultadoMetodoPagoCliente = await _agregarMetodoPagoClienteCasoDeUso.EjecutarAsync(
                        agregarMetodoPagoClienteRequest, cancellationToken);

                    if (resultadoMetodoPagoCliente.EsFallido)
                    {
                        _logger.LogError(
                            "Error al crear método de pago del cliente: {Errores}",
                            string.Join(", ", resultadoMetodoPagoCliente.Errores));
                        // Continuar con el siguiente método de pago en lugar de fallar completamente
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error al procesar método de pago. Continuando con el siguiente.");
                // Continuar con el siguiente método de pago en lugar de fallar completamente
            }
        }
    }

    private static VentaDto MapearAVentaDto(Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdCatFormaPago: venta.IdCatFormaPago,
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }

    private static string SerializarInformacionMetodoPago(MetodoPagoCompletoRequest request)
    {
        var informacion = new Dictionary<string, object>();

        if (request.TarjetaCredito != null)
        {
            informacion["TarjetaCredito"] = new
            {
                request.TarjetaCredito.NumeroTarjeta,
                request.TarjetaCredito.TitularTarjeta,
                request.TarjetaCredito.FechaExpiracion
            };
        }

        if (request.TransferenciaBancaria != null)
        {
            informacion["TransferenciaBancaria"] = new
            {
                request.TransferenciaBancaria.NumeroCuenta,
                request.TransferenciaBancaria.NombreBanco,
                request.TransferenciaBancaria.TipoCuenta
            };
        }

        return JsonSerializer.Serialize(informacion);
    }

    /// <summary>
    /// Valida el formato de un número de tarjeta usando algoritmo Luhn
    /// </summary>
    private static string? ValidarFormatoTarjeta(string numeroTarjeta)
    {
        if (string.IsNullOrWhiteSpace(numeroTarjeta))
        {
            return "El número de tarjeta no puede estar vacío";
        }

        // Remover todos los caracteres no numéricos (espacios, guiones, puntos, etc.)
        var numeroLimpio = new string(numeroTarjeta.Where(char.IsDigit).ToArray());

        if (string.IsNullOrEmpty(numeroLimpio))
        {
            return "El número de tarjeta debe contener al menos un dígito";
        }

        // Validar longitud (típicamente 13-19 dígitos)
        if (numeroLimpio.Length < 13 || numeroLimpio.Length > 19)
        {
            return $"El número de tarjeta debe tener entre 13 y 19 dígitos (actual: {numeroLimpio.Length})";
        }

        // Validar algoritmo Luhn
        var suma = 0;
        var alternar = false;

        // Recorrer de derecha a izquierda
        for (int i = numeroLimpio.Length - 1; i >= 0; i--)
        {
            var digito = int.Parse(numeroLimpio[i].ToString());

            if (alternar)
            {
                digito *= 2;
                if (digito > 9)
                {
                    digito -= 9;
                }
            }

            suma += digito;
            alternar = !alternar;
        }

        if (suma % 10 != 0)
        {
            return $"El número de tarjeta no pasa la validación del algoritmo Luhn (suma: {suma}, módulo 10: {suma % 10})";
        }

        return null; // Válido
    }
    #endregion
}