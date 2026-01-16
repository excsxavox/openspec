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

    public async Task<Resultado<VentaDto>> CrearVentaCompletaAsync(
        GuardarVentaCompletaRequest request,
        ClienteInfo contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        try
        {
            // 1. Crear venta
            // Establecer estado "PENDIENTE" por defecto si no se proporciona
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

            var ventaGuardada = await _ventaRepositorio.CrearAsync(venta, cancellationToken);

            // 2. Crear métodos de pago
            if (request.MetodosPago != null && request.MetodosPago.Count > 0)
            {
                foreach (var metodoPagoRequest in request.MetodosPago)
                {
                    string informacionJson;

                    // Si viene IdMetodosPagoCliente, obtener el método de pago del cliente
                    if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
                        metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
                    {
                        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
                            metodoPagoRequest.IdMetodosPagoCliente.Value, cancellationToken);

                        if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
                        {
                            return Resultado<VentaDto>.Fallo(
                                $"No se encontró el método de pago del cliente con ID {metodoPagoRequest.IdMetodosPagoCliente}");
                        }

                        // Validar que el método de pago pertenezca al cliente contratante o titular
                        // (ambos están en la venta, así que cualquiera puede tener métodos de pago)
                        if (metodoPagoCliente.IdClientes != request.IdClienteTipoContratante &&
                            metodoPagoCliente.IdClientes != request.IdClienteTipoTitular)
                        {
                            return Resultado<VentaDto>.Fallo(
                                $"El método de pago del cliente no pertenece al cliente contratante ni al titular de esta venta");
                        }

                        // Usar la información del método de pago del cliente
                        informacionJson = metodoPagoCliente.InformacionMetodoPago;
                    }
                    // Si no viene IdMetodosPagoCliente pero vienen datos completos, crear en cliente primero
                    else if (metodoPagoRequest.TarjetaCredito != null || metodoPagoRequest.TransferenciaBancaria != null)
                    {
                        // Procesar número de tarjeta si viene cifrado con RSA
                        TarjetaCreditoRequest? tarjetaCreditoProcesada = null;
                        if (metodoPagoRequest.TarjetaCredito != null &&
                            !string.IsNullOrWhiteSpace(metodoPagoRequest.TarjetaCredito.NumeroTarjeta))
                        {
                            var numeroTarjetaCifradoRSA = metodoPagoRequest.TarjetaCredito.NumeroTarjeta;

                            // Desencriptar RSA vía gRPC al microservicio de Seguridad
                            var numeroTarjetaPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                                numeroTarjetaCifradoRSA,
                                cancellationToken);

                            // Log del número desencriptado (solo últimos 4 dígitos por seguridad)
                            var numeroParaLog = numeroTarjetaPlano?.Length > 4
                                ? $"****{numeroTarjetaPlano.Substring(numeroTarjetaPlano.Length - 4)}"
                                : "****";
                            _logger.LogInformation("Número de tarjeta desencriptado. Últimos 4: {Ultimos4}", numeroParaLog);

                            // Validar formato de tarjeta
                            if (string.IsNullOrWhiteSpace(numeroTarjetaPlano))
                            {
                                return Resultado<VentaDto>.Fallo("El número de tarjeta no puede estar vacío");
                            }
                            var validacion = ValidarFormatoTarjeta(numeroTarjetaPlano);
                            if (!string.IsNullOrEmpty(validacion))
                            {
                                _logger.LogWarning("Validación de tarjeta falló: {Validacion}", validacion);
                                return Resultado<VentaDto>.Fallo($"Formato de tarjeta inválido: {validacion}");
                            }

                            // Cifrar con Data Protection vía gRPC
                            var numeroTarjetaCifradoDP = await _seguridadGrpcClient.EncriptarAsync(
                                numeroTarjetaPlano,
                                PROPOSITO_DATOS_FINANCIEROS,
                                cancellationToken);

                            // Crear tarjeta con número procesado
                            tarjetaCreditoProcesada = metodoPagoRequest.TarjetaCredito with
                            {
                                NumeroTarjeta = numeroTarjetaCifradoDP
                            };
                        }

                        // Crear método de pago en el cliente contratante (por defecto)
                        // Nota: Si se necesita asociar al titular, se debería agregar un campo adicional en el request
                        var agregarMetodoPagoClienteRequest = new AgregarMetodoPagoClienteRequest
                        {
                            IdClientes = request.IdClienteTipoContratante, // Usar el ID del cliente contratante por defecto
                            IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                            UsuarioCreacion = usuarioAuditoria,
                            Observaciones = metodoPagoRequest.Observaciones,
                            TarjetaCredito = tarjetaCreditoProcesada != null ? tarjetaCreditoProcesada : metodoPagoRequest.TarjetaCredito,
                            TransferenciaBancaria = metodoPagoRequest.TransferenciaBancaria
                        };

                        var resultadoMetodoPagoCliente = await _agregarMetodoPagoClienteCasoDeUso.EjecutarAsync(
                            agregarMetodoPagoClienteRequest, cancellationToken);

                        if (resultadoMetodoPagoCliente.EsFallido)
                        {
                            return Resultado<VentaDto>.Fallo(
                                $"Error al crear método de pago del cliente: {string.Join(", ", resultadoMetodoPagoCliente.Errores)}");
                        }

                        // Obtener el método de pago creado para usar su información
                        var metodoPagoClienteCreado = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
                            resultadoMetodoPagoCliente.Valor!.IdMetodosPago, cancellationToken);

                        if (metodoPagoClienteCreado == null)
                        {
                            return Resultado<VentaDto>.Fallo("Error al obtener el método de pago del cliente creado");
                        }

                        informacionJson = metodoPagoClienteCreado.InformacionMetodoPago;
                    }
                    else
                    {
                        // Si no viene ni ID ni datos, serializar lo que venga (comportamiento anterior)
                        informacionJson = CreadorVentaCompletaHelper.SerializarInformacionMetodoPago(metodoPagoRequest);
                    }

                    // Crear método de pago en la venta
                    var metodoPago = new MetodoPago
                    {
                        IdMetodosPago = Guid.NewGuid(),
                        IdVentas = ventaGuardada.IdVentas,
                        IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                        InformacionMetodoPago = informacionJson,
                        Observaciones = metodoPagoRequest.Observaciones,
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };

                    await _metodoPagoRepositorio.AgregarAsync(metodoPago, cancellationToken);
                }
            }

            // 3. Crear documentos
            if (request.Documentos != null && request.Documentos.Count > 0)
            {
                foreach (var documentoRequest in request.Documentos)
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

            // 4. Crear inmuebles
            if (request.Inmuebles != null && request.Inmuebles.Count > 0)
            {
                foreach (var inmuebleRequest in request.Inmuebles)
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

            // 5. Mapear a DTO (con todos los campos requeridos)
            var ventaDto = new VentaDto(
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