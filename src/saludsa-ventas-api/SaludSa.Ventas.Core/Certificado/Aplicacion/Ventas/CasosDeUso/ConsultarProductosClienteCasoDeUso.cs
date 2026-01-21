using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar productos (planes/pólizas) de un cliente
/// </summary>
public class ConsultarProductosClienteCasoDeUso
{
    private readonly IServicioProductosCliente _servicio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarProductosClienteCasoDeUso(
        IServicioProductosCliente servicio,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de productos del cliente
    /// </summary>
    public async Task<ConsultarProductosClienteResponse> EjecutarAsync(
        ConsultarProductosClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener productos desde el servicio del dominio
            var productosDominio = await _servicio.ObtenerProductosAsync(
                request.NumeroIdentificacion,
                request.IdCliente,
                request.SoloActivos,
                cancellationToken);

            // Transformar a DTOs de aplicación
            var productosDto = new List<ProductoClienteDto>();

            foreach (var producto in productosDominio)
            {
                // Obtener nombre del plan desde el catálogo
                var nombrePlan = await ObtenerNombrePlanAsync(
                    producto.IdPlan,
                    producto.IdCompania,
                    cancellationToken);

                // Determinar rol del cliente
                var rol = DeterminarRol(producto);

                // Calcular fecha de cobertura hasta
                var fechaCoberturaHasta = CalcularFechaCoberturaHasta(
                    producto.FechaCreacion,
                    producto.IdCatPeriodicidadPago);

                var productoDto = new ProductoClienteDto
                {
                    Id = producto.IdVenta.ToString(),
                    Nombre = nombrePlan,
                    IdPoliza = GenerarIdPoliza(producto.IdVenta),
                    Certificado = producto.NumeroCertificado ?? string.Empty,
                    Tarifa = FormatearTarifa(producto.Monto),
                    FechaCoberturaHasta = fechaCoberturaHasta,
                    Activo = producto.Activo,
                    Rol = rol
                };

                productosDto.Add(productoDto);
            }

            return new ConsultarProductosClienteResponse
            {
                Productos = productosDto,
                TotalRegistros = productosDto.Count
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", request.NumeroIdentificacion ?? "null" },
                    { "IdCliente", request.IdCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el catálogo
    /// </summary>
    private async Task<string> ObtenerNombrePlanAsync(
        int idPlan,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            // Convertir Guid a long para el servicio de catálogos
            // Nota: Esto es una aproximación, puede necesitar ajuste según cómo se almacene el ID de compañía
            var empresaId = ConvertirGuidALong(idCompania);

            var planDetalle = await _servicioCatalogos.ObtenerPlanPorIdAsync(
                idPlan,
                empresaId,
                cancellationToken);

            return planDetalle?.Nombre ?? $"Plan {idPlan}";
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre del plan desde catálogo",
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdCompania", idCompania.ToString() },
                    { "Mensaje", ex.Message }
                });
            return $"Plan {idPlan}";
        }
    }

    /// <summary>
    /// Convierte un Guid a long (aproximación para compatibilidad con el servicio de catálogos)
    /// </summary>
    private static long ConvertirGuidALong(Guid guid)
    {
        // Tomar los primeros 8 bytes del GUID y convertirlos a long
        var bytes = guid.ToByteArray();
        return BitConverter.ToInt64(bytes, 0);
    }

    /// <summary>
    /// Determina el rol del cliente en la venta
    /// </summary>
    private static string DeterminarRol(ProductoClienteDominio producto)
    {
        // Si el cliente consultado es el titular, retornar "Titular"
        if (producto.IdClienteConsulta.HasValue && producto.IdClienteConsulta.Value == producto.IdClienteTipoTitular)
        {
            return "Titular";
        }

        // Si el cliente consultado es el contratante, retornar "Contratante"
        if (producto.IdClienteConsulta.HasValue && producto.IdClienteConsulta.Value == producto.IdClienteTipoContratante)
        {
            return "Contratante";
        }

        // Por defecto, si no se puede determinar, usar "Titular"
        return "Titular";
    }

    /// <summary>
    /// Genera un ID de póliza a partir del ID de venta
    /// </summary>
    private static string GenerarIdPoliza(Guid idVenta)
    {
        // Formatear como POL-YYYY-XXX usando los primeros caracteres del GUID
        var año = DateTime.UtcNow.Year;
        var guidString = idVenta.ToString("N").Substring(0, 6).ToUpperInvariant();
        return $"POL-{año}-{guidString}";
    }

    /// <summary>
    /// Formatea el monto como tarifa
    /// </summary>
    private static string FormatearTarifa(decimal monto)
    {
        return monto.ToString("C", new CultureInfo("es-EC"));
    }

    /// <summary>
    /// Calcula la fecha de cobertura hasta basándose en la periodicidad de pago
    /// </summary>
    private static string CalcularFechaCoberturaHasta(DateTime fechaCreacion, string idCatPeriodicidadPago)
    {
        DateTime fechaHasta;

        if (string.IsNullOrWhiteSpace(idCatPeriodicidadPago))
        {
            // Por defecto, 1 año desde la fecha de creación
            fechaHasta = fechaCreacion.AddYears(1);
        }
        else
        {
            var periodicidadUpper = idCatPeriodicidadPago.ToUpperInvariant();

            fechaHasta = periodicidadUpper switch
            {
                var p when p.Contains("MENSUAL") => fechaCreacion.AddMonths(1),
                var p when p.Contains("TRIMESTRAL") => fechaCreacion.AddMonths(3),
                var p when p.Contains("SEMESTRAL") => fechaCreacion.AddMonths(6),
                var p when p.Contains("ANUAL") => fechaCreacion.AddYears(1),
                _ => fechaCreacion.AddYears(1) // Por defecto, 1 año
            };
        }

        return fechaHasta.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
    }
}
