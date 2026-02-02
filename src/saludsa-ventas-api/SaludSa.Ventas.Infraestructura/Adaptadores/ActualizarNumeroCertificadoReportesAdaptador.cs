using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador para actualizar el número de certificado en las tablas de reportes
/// (sl_rp_hechos_contratos y sl_rp_hechos_cancelaciones)
/// </summary>
public class ActualizarNumeroCertificadoReportesAdaptador : IActualizarNumeroCertificadoReportesServicio
{
    private const string ClaveLogIdVentas = "IdVentas";

    private readonly VentasDbContext _context;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly ILoggerPort _loggerEventGrid;

    public ActualizarNumeroCertificadoReportesAdaptador(
        VentasDbContext context,
        IVentaRepositorio ventaRepositorio,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<bool> ActualizarNumeroCertificadoAsync(
        Guid idVentas,
        string? numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener la venta para obtener los datos necesarios
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
            if (venta == null)
            {
                _loggerEventGrid.Warning(
                    "No se encontró la venta",
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
                return false;
            }

            if (string.IsNullOrWhiteSpace(numeroCertificado))
            {
                _loggerEventGrid.Warning(
                    "El número de certificado está vacío para la venta",
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
                return false;
            }

            // Obtener el Interviniente (titular) para obtener el NumeroIdentificacion
            var interviniente = await _context.Intervinientes
                .FirstOrDefaultAsync(i => i.IdIntervinientes == venta.IdClienteTipoTitular, cancellationToken);

            if (interviniente == null || string.IsNullOrWhiteSpace(interviniente.NumeroIdentificacion))
            {
                _loggerEventGrid.Warning(
                    "No se encontró el interviniente o su número de identificación para la venta",
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
                return false;
            }

            // Obtener la cadena de conexión desde Key Vault
            var nombreSecreto = _configuration["KeyVault:VentasConnectionSecret"];
            if (string.IsNullOrEmpty(nombreSecreto))
            {
                _loggerEventGrid.Warning("No se encontró la configuración de KeyVault:VentasConnectionSecret");
                return false;
            }

            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(nombreSecreto!);
            if (string.IsNullOrEmpty(connectionString))
            {
                _loggerEventGrid.Warning(
                    "No se encontró el secreto en Key Vault o está vacío",
                    new Dictionary<string, string> { { "NombreSecreto", nombreSecreto ?? string.Empty } });
                return false;
            }

            var registrosActualizados = 0;

            // Actualizar tabla sl_rp_hechos_contratos
            // Buscar por NumeroIdentificacion del Interviniente, IdProducto e IdPlan
            // Usando DimCliente para obtener la identificación del cliente
            var sqlHechosContratos = @"
                UPDATE hc
                SET hc.NUMERO_CERTIFICADO = @NumeroCertificado
                FROM sl_rp_hechos_contratos hc
                INNER JOIN sl_rp_dim_clientes dc ON hc.ID_CLIENTE = dc.ID_CLIENTE
                WHERE dc.CMP_IDENTIFICACION = @NumeroIdentificacion
                  AND hc.ID_PRODUCTO = @IdProducto
                  AND hc.ID_PLAN_PRODUCTO = @IdPlan
                  AND (hc.NUMERO_CERTIFICADO IS NULL OR hc.NUMERO_CERTIFICADO = '')";

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = new SqlCommand(sqlHechosContratos, connection);
                command.Parameters.AddWithValue("@NumeroIdentificacion", interviniente.NumeroIdentificacion);
                command.Parameters.AddWithValue("@IdProducto", venta.IdProducto);
                command.Parameters.AddWithValue("@IdPlan", venta.IdPlan);
                command.Parameters.AddWithValue("@NumeroCertificado", numeroCertificado);

                var filasActualizadasContratos = await command.ExecuteNonQueryAsync(cancellationToken);
                registrosActualizados += filasActualizadasContratos;

                _loggerEventGrid.Info(
                    "Actualizados registros en sl_rp_hechos_contratos para venta",
                    new Dictionary<string, string>
                    {
                        { "Filas", filasActualizadasContratos.ToString() },
                        { ClaveLogIdVentas, idVentas.ToString() }
                    });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al actualizar sl_rp_hechos_contratos para venta",
                    ex,
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
            }

            // Actualizar tabla sl_rp_hechos_cancelaciones
            var sqlHechosCancelaciones = @"
                UPDATE hc
                SET hc.NUMERO_CERTIFICADO = @NumeroCertificado
                FROM sl_rp_hechos_cancelaciones hc
                WHERE hc.IDENTIFICACION_TITULAR = @NumeroIdentificacion
                  AND hc.ID_PRODUCTO = @IdProducto
                  AND hc.ID_PLAN_PRODUCTO = @IdPlan
                  AND (hc.NUMERO_CERTIFICADO IS NULL OR hc.NUMERO_CERTIFICADO = '')";

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = new SqlCommand(sqlHechosCancelaciones, connection);
                command.Parameters.AddWithValue("@NumeroIdentificacion", interviniente.NumeroIdentificacion);
                command.Parameters.AddWithValue("@IdProducto", venta.IdProducto);
                command.Parameters.AddWithValue("@IdPlan", venta.IdPlan);
                command.Parameters.AddWithValue("@NumeroCertificado", numeroCertificado);

                var filasActualizadasCancelaciones = await command.ExecuteNonQueryAsync(cancellationToken);
                registrosActualizados += filasActualizadasCancelaciones;

                _loggerEventGrid.Info(
                    "Actualizados registros en sl_rp_hechos_cancelaciones para venta",
                    new Dictionary<string, string>
                    {
                        { "Filas", filasActualizadasCancelaciones.ToString() },
                        { ClaveLogIdVentas, idVentas.ToString() }
                    });
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al actualizar sl_rp_hechos_cancelaciones para venta",
                    ex,
                    new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
            }

            return registrosActualizados > 0;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar número de certificado en tablas de reportes para venta",
                ex,
                new Dictionary<string, string> { { ClaveLogIdVentas, idVentas.ToString() } });
            return false;
        }
    }
}
