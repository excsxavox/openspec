using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar una venta existente
/// </summary>
public class ActualizarVentaCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ActualizarVentaCasoDeUso> _logger;

    public ActualizarVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<ActualizarVentaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de una venta
    /// </summary>
    public async Task<Resultado<ActualizarVentaResponse>> EjecutarAsync(
        ActualizarVentaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (request.Monto <= 0)
            {
                return Resultado<ActualizarVentaResponse>.Fallo(
                    "El monto debe ser mayor a cero");
            }

            // Validar existencia primero (sin tracking)
            var ventaExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdVentas,
                cancellationToken);

            if (ventaExistente == null)
            {
                return Resultado<ActualizarVentaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            // Obtener con tracking para actualizar
            var ventaParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdVentas,
                cancellationToken);

            if (ventaParaActualizar == null)
            {
                return Resultado<ActualizarVentaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            // Actualizar propiedades
            ventaParaActualizar.IdVentasPadre = request.IdVentasPadre;
            ventaParaActualizar.IdClienteTipoContratante = request.IdClienteTipoContratante;
            ventaParaActualizar.IdClienteTipoTitular = request.IdClienteTipoTitular;
            ventaParaActualizar.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion;
            ventaParaActualizar.IdGrupoProducto = request.IdGrupoProducto;
            ventaParaActualizar.IdProducto = request.IdProducto;
            ventaParaActualizar.IdPlan = request.IdPlan;
            ventaParaActualizar.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
            ventaParaActualizar.Monto = request.Monto;
            ventaParaActualizar.IdCatFormaPago = request.IdCatFormaPago;
            ventaParaActualizar.IdCatEtapa = request.IdCatEtapa;
            ventaParaActualizar.IdCatEstado = request.IdCatEstado;
            ventaParaActualizar.IdCatTipoVenta = request.IdCatTipoVenta;
            ventaParaActualizar.IdVendedor = request.IdVendedor;
            ventaParaActualizar.IdJerarquiaZona = request.IdJerarquiaZona;
            ventaParaActualizar.IdLugar = request.IdLugar;
            ventaParaActualizar.FechaModificacion = DateTime.UtcNow;
            ventaParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var ventaActualizada = await _repositorio.ActualizarAsync(ventaParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarVentaResponse(
                IdVentas: ventaActualizada.IdVentas,
                FechaModificacion: ventaActualizada.FechaModificacion!.Value);

            _logger.LogInformation(
                "Venta actualizada exitosamente. IdVentas: {IdVentas}",
                ventaActualizada.IdVentas);

            return Resultado<ActualizarVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar venta: {Mensaje}", ex.Message);
            return Resultado<ActualizarVentaResponse>.Fallo(
                $"Error al actualizar venta: {ex.Message}");
        }
    }
}
