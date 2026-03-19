using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas con filtros y paginación opcional
/// </summary>
public record ConsultarVentasRequest(
    Guid? IdCompania = null,
    /// <summary>Tenants (IdCompania en tabla Ventas) permitidos; reemplaza un solo <see cref="IdCompania"/> cuando aplica jerarquía de negocios.</summary>
    IEnumerable<Guid>? IdsCompania = null,
    Guid? IdVentas = null,
    Guid? IdCliente = null,
    IEnumerable<Guid>? IdsClientes = null, // Para buscar por múltiples clientes (contratante o titular)
    Guid? IdInterviniente = null,  // Renombrado de IdPersona para mejor entendimiento de negocio
    string? IdCatEtapa = null,
    string? IdCatEstado = null,
    IEnumerable<string>? IdsCatEstado = null, // Para filtrar por múltiples estados (ej. Activo, Anulado, Cancelado)
    IEnumerable<string>? EstadosAffinity = null, // Filtro directo por EstadoAffinity (digitalización)
    bool? SoloVentasConDocumentoConNumeroCertificado = null, // true = solo ventas con documento con NumeroCertificado
    bool? SoloVentasPendientesDigitalizacion = null, // true = tienen certificado y ningún documento con CodigoDigitalizacion
    bool? SoloVentasDigitalizadas = null, // true = al menos un documento con CodigoDigitalizacion
    bool NoForzarEstadoCompletadoPorDefecto = false, // true = no aplicar "COMPLETADO" cuando es consulta por cliente sin estado (ej. digitalización)
    string? IdCatTipoVenta = null,
    Guid? IdVendedor = null,
    IEnumerable<Guid>? IdsVendedores = null, // Filtro por múltiples vendedores (WHERE IdVendedor IN; ej. desde gRPC usuarios por lugares)
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    IEnumerable<int>? IdsGrupoProducto = null,
    IEnumerable<int>? IdsProducto = null,
    IEnumerable<int>? IdsPlan = null,
    Guid? IdJerarquiaZona = null,
    IEnumerable<Guid>? IdsJerarquiaZona = null,
    Guid? IdLugar = null,
    IEnumerable<Guid>? IdsLugares = null,
    decimal? MontoMinimo = null,
    decimal? MontoMaximo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null);
