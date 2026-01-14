using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para crear una nueva venta
/// </summary>
public class CrearVentaCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<CrearVentaCasoDeUso> _logger;

    public CrearVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<CrearVentaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de una nueva venta
    /// </summary>
    public async Task<Resultado<CrearVentaResponse>> EjecutarAsync(
        CrearVentaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones de negocio
            if (request.Monto <= 0)
            {
                return Resultado<CrearVentaResponse>.Fallo(
                    "El monto debe ser mayor a cero");
            }

            if (request.IdClienteTipoContratante == Guid.Empty)
            {
                return Resultado<CrearVentaResponse>.Fallo(
                    "El IdClienteTipoContratante es requerido");
            }

            if (request.IdClienteTipoTitular == Guid.Empty)
            {
                return Resultado<CrearVentaResponse>.Fallo(
                    "El IdClienteTipoTitular es requerido");
            }

            if (request.IdVendedor == Guid.Empty)
            {
                return Resultado<CrearVentaResponse>.Fallo(
                    "El IdVendedor es requerido");
            }

            // Establecer estado "PENDIENTE" por defecto si no se proporciona
            var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;
            
            // Crear entidad
            var venta = new Venta
            {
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

            // Guardar en repositorio
            var ventaGuardada = await _repositorio.CrearAsync(venta, cancellationToken);

            // Mapear a DTO
            var response = new CrearVentaResponse(
                IdVentas: ventaGuardada.IdVentas,
                IdCompania: ventaGuardada.IdCompania,
                FechaCreacion: ventaGuardada.FechaCreacion);

            _logger.LogInformation(
                "Venta creada exitosamente. IdVentas: {IdVentas}, IdCompania: {IdCompania}",
                ventaGuardada.IdVentas,
                ventaGuardada.IdCompania);

            return Resultado<CrearVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear venta: {Mensaje}", ex.Message);
            return Resultado<CrearVentaResponse>.Fallo(
                $"Error al crear venta: {ex.Message}");
        }
    }
}
