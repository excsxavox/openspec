using System.Text.Json;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    public CrearVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
                IdIntervinienteEmpresa = request.IdIntervinienteEmpresa,
                IdGrupoProducto = request.IdGrupoProducto,
                IdProducto = request.IdProducto,
                IdPlan = request.IdPlan,
                IdCatPeriodicidadPago = request.IdCatPeriodicidadPago,
                Monto = request.Monto,
                // Convertir Guid? a JSON string (array con un solo elemento o null)
                IdMetodosPago = request.IdMetodosPago.HasValue 
                    ? JsonSerializer.Serialize(new List<Guid> { request.IdMetodosPago.Value }) 
                    : null,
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

            return Resultado<CrearVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear venta",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            return Resultado<CrearVentaResponse>.Fallo(
                $"Error al crear venta: {ex.Message}");
        }
    }
}
