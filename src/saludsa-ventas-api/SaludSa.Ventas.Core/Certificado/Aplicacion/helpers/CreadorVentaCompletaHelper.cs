using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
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
/// Helper para crear una venta completa con todas sus relaciones
/// Reutiliza GuardarVentaCompletaRequest para mantener consistencia
/// </summary>
public class CreadorVentaCompletaHelper
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IMetodoPagoRepositorio _metodoPagoRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IAgregarMetodoPagoClienteCasoDeUso _agregarMetodoPagoClienteCasoDeUso;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<CreadorVentaCompletaHelper> _logger;

    private const string PROPOSITO_DATOS_FINANCIEROS = "SaludSa.DatosFinancieros";

    public CreadorVentaCompletaHelper(
        IVentaRepositorio ventaRepositorio,
        IMetodoPagoRepositorio metodoPagoRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IAgregarMetodoPagoClienteCasoDeUso agregarMetodoPagoClienteCasoDeUso,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<CreadorVentaCompletaHelper> logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _metodoPagoRepositorio = metodoPagoRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _agregarMetodoPagoClienteCasoDeUso = agregarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(agregarMetodoPagoClienteCasoDeUso));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #region Métodos Auxiliares para Refactorización

    private static Venta CrearVenta(GuardarVentaCompletaRequest request, Guid idCompania, string usuarioAuditoria)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;

        return new Venta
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
    }

    private async Task<Resultado<string>> ObtenerInformacionMetodoPagoClienteAsync(
        Guid idMetodosPagoCliente,
        Guid idClienteContratante,
        Guid idClienteTitular,
        CancellationToken cancellationToken)
    {
        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            idMetodosPagoCliente, cancellationToken);

        if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
        {
            return Resultado<string>.Fallo(
                $"No se encontró el método de pago del cliente con ID {idMetodosPagoCliente}");
        }

        if (metodoPagoCliente.IdClientes != idClienteContratante &&
            metodoPagoCliente.IdClientes != idClienteTitular)
        {
            return Resultado<string>.Fallo(
                "El método de pago del cliente no pertenece al cliente contratante ni al titular de esta venta");
        }

        return Resultado<string>.Exito(metodoPagoCliente.InformacionMetodoPago);
    }

    private async Task<Resultado<TarjetaCreditoRequest>> ProcesarTarjetaCreditoAsync(
        TarjetaCreditoRequest tarjetaCredito,
        CancellationToken cancellationToken)
    {
        var numeroTarjetaCifradoRSA = tarjetaCredito.NumeroTarjeta;

        var numeroTarjetaPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
            numeroTarjetaCifradoRSA,
            cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var numeroParaLog = numeroTarjetaPlano?.Length > 4
                ? $"****{numeroTarjetaPlano.Substring(numeroTarjetaPlano.Length - 4)}"
                : "****";
            _logger.LogInformation("Número de tarjeta desencriptado. Últimos 4: {Ultimos4}", numeroParaLog);
        }

        if (string.IsNullOrWhiteSpace(numeroTarjetaPlano))
        {
            return Resultado<TarjetaCreditoRequest>.Fallo("El número de tarjeta no puede estar vacío");
        }

        var validacion = ValidarFormatoTarjeta(numeroTarjetaPlano);
        if (!string.IsNullOrEmpty(validacion))
        {
            _logger.LogWarning("Validación de tarjeta falló: {Validacion}", validacion);
            return Resultado<TarjetaCreditoRequest>.Fallo($"Formato de tarjeta inválido: {validacion}");
        }

        var numeroTarjetaCifradoDP = await _seguridadGrpcClient.EncriptarAsync(
            numeroTarjetaPlano,
            PROPOSITO_DATOS_FINANCIEROS,
            cancellationToken);

        var tarjetaCreditoProcesada = tarjetaCredito with
        {
            NumeroTarjeta = numeroTarjetaCifradoDP
        };

        return Resultado<TarjetaCreditoRequest>.Exito(tarjetaCreditoProcesada);
    }

    private async Task<Resultado<string>> CrearMetodoPagoClienteYObtenerInformacionAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Guid idClienteContratante,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        TarjetaCreditoRequest? tarjetaCreditoProcesada = null;

        if (metodoPagoRequest.TarjetaCredito != null &&
            !string.IsNullOrWhiteSpace(metodoPagoRequest.TarjetaCredito.NumeroTarjeta))
        {
            var resultadoTarjeta = await ProcesarTarjetaCreditoAsync(
                metodoPagoRequest.TarjetaCredito, cancellationToken);

            if (resultadoTarjeta.EsFallido)
            {
                return Resultado<string>.Fallo(resultadoTarjeta.Error);
            }

            tarjetaCreditoProcesada = resultadoTarjeta.Valor!;
        }

        var agregarMetodoPagoClienteRequest = new AgregarMetodoPagoClienteRequest
        {
            IdClientes = idClienteContratante,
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

    private async Task<Resultado<VentaDto>?> ProcesarMetodosPagoAsync(
        List<MetodoPagoCompletoRequest> metodosPago,
        GuardarVentaCompletaRequest request,
        Venta ventaGuardada,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var metodoPagoRequest in metodosPago)
        {
            Resultado<string> resultadoInformacion;

            if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
                metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
            {
                resultadoInformacion = await ObtenerInformacionMetodoPagoClienteAsync(
                    metodoPagoRequest.IdMetodosPagoCliente.Value,
                    request.IdClienteTipoContratante,
                    request.IdClienteTipoTitular,
                    cancellationToken);
            }
            else if (metodoPagoRequest.TarjetaCredito != null || metodoPagoRequest.TransferenciaBancaria != null)
            {
                resultadoInformacion = await CrearMetodoPagoClienteYObtenerInformacionAsync(
                    metodoPagoRequest,
                    request.IdClienteTipoContratante,
                    usuarioAuditoria,
                    cancellationToken);
            }
            else
            {
                var informacionJson = SerializarInformacionMetodoPago(metodoPagoRequest);
                resultadoInformacion = Resultado<string>.Exito(informacionJson);
            }

            if (resultadoInformacion.EsFallido)
            {
                return Resultado<VentaDto>.Fallo(resultadoInformacion.Error);
            }

            var metodoPago = new MetodoPago
            {
                IdMetodosPago = Guid.NewGuid(),
                IdVentas = ventaGuardada.IdVentas,
                IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                InformacionMetodoPago = resultadoInformacion.Valor!,
                Observaciones = metodoPagoRequest.Observaciones,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _metodoPagoRepositorio.AgregarAsync(metodoPago, cancellationToken);
        }

        return null; // Éxito, no hay error
    }

    private async Task CrearDocumentosAsync(
        List<DocumentoCompletoRequest> documentos,
        Venta ventaGuardada,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var documentoRequest in documentos)
        {
            var documento = new Documento
            {
                IdDocumentos = Guid.NewGuid(),
                IdVentas = ventaGuardada.IdVentas,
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
        List<InmuebleCompletoRequest> inmuebles,
        Venta ventaGuardada,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var inmuebleRequest in inmuebles)
        {
            var inmueble = new Inmueble
            {
                IdInmuebles = Guid.NewGuid(),
                IdVentas = ventaGuardada.IdVentas,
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

    private static VentaDto CrearVentaDto(Venta ventaGuardada)
    {
        return new VentaDto(
            IdVentas: ventaGuardada.IdVentas,
            IdVentasPadre: ventaGuardada.IdVentasPadre,
            IdCompania: ventaGuardada.IdCompania,
            IdClienteTipoContratante: ventaGuardada.IdClienteTipoContratante,
            IdClienteTipoTitular: ventaGuardada.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: ventaGuardada.IdIntervinienteTipoFacturacion,
            IdGrupoProducto: ventaGuardada.IdGrupoProducto,
            IdProducto: ventaGuardada.IdProducto,
            IdPlan: ventaGuardada.IdPlan,
            IdCatPeriodicidadPago: ventaGuardada.IdCatPeriodicidadPago,
            Monto: ventaGuardada.Monto,
            IdCatFormaPago: ventaGuardada.IdCatFormaPago,
            IdCatEtapa: ventaGuardada.IdCatEtapa,
            IdCatEstado: ventaGuardada.IdCatEstado,
            IdCatTipoVenta: ventaGuardada.IdCatTipoVenta,
            IdVendedor: ventaGuardada.IdVendedor,
            IdJerarquiaZona: ventaGuardada.IdJerarquiaZona,
            IdLugar: ventaGuardada.IdLugar,
            Activo: ventaGuardada.Activo,
            FechaCreacion: ventaGuardada.FechaCreacion,
            FechaModificacion: ventaGuardada.FechaModificacion,
            FechaEliminacion: ventaGuardada.FechaEliminacion,
            UsuarioCreacion: ventaGuardada.UsuarioCreacion,
            UsuarioModificacion: ventaGuardada.UsuarioModificacion,
            UsuarioEliminacion: ventaGuardada.UsuarioEliminacion);
    }

    #endregion

    public async Task<Resultado<VentaDto>> CrearVentaCompletaAsync(
        GuardarVentaCompletaRequest request,
        ClienteInfo contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        try
        {
            var venta = CrearVenta(request, idCompania, usuarioAuditoria);
            var ventaGuardada = await _ventaRepositorio.CrearAsync(venta, cancellationToken);

            if (request.MetodosPago != null && request.MetodosPago.Count > 0)
            {
                var resultadoMetodosPago = await ProcesarMetodosPagoAsync(
                    request.MetodosPago, request, ventaGuardada, usuarioAuditoria, cancellationToken);
                if (resultadoMetodosPago != null)
                {
                    return resultadoMetodosPago;
                }
            }

            if (request.Documentos != null && request.Documentos.Count > 0)
            {
                await CrearDocumentosAsync(request.Documentos, ventaGuardada, usuarioAuditoria, cancellationToken);
            }

            if (request.Inmuebles != null && request.Inmuebles.Count > 0)
            {
                await CrearInmueblesAsync(request.Inmuebles, ventaGuardada, usuarioAuditoria, cancellationToken);
            }

            var ventaDto = CrearVentaDto(ventaGuardada);
            return Resultado<VentaDto>.Exito(ventaDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear venta completa");
            return Resultado<VentaDto>.Fallo($"Error al crear venta: {ex.Message}");
        }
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
}