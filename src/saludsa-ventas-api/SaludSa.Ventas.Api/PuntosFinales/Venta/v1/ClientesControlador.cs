using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para gestionar clientes
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class ClientesControlador : ControllerBase
{
    private const string RolTitular = "Titular";
    private const string RolContratante = "Contratante";

    private readonly ILoggerPort _loggerEventGrid;

    public ClientesControlador(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene la lista de clientes con paginación
    /// </summary>
    /// <param name="page">Número de página (inicia en 1)</param>
    /// <param name="pageSize">Tamaño de página (cantidad de registros por página)</param>
    /// <param name="idSponsor">Filtro opcional por sponsor</param>
    /// <param name="busqueda">Búsqueda general por nombre, identificador, etc.</param>
    /// <returns>Lista paginada de clientes</returns>
    [HttpGet("clientes")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ClienteListadoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ClienteListadoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerClientes(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? idSponsor = null,
        [FromQuery] string? busqueda = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de clientes", new Dictionary<string, string>
            {
                { "Accion", "ObtenerClientes" },
                { "Page", page.ToString() },
                { "PageSize", pageSize.ToString() },
                { "IdSponsor", idSponsor ?? "null" },
                { "Busqueda", busqueda ?? "null" }
            });

            // Aquí deberías obtener los clientes desde tu repositorio o servicio
            // Por ahora, ejemplo con datos mock
            var clientes = new List<ClienteListadoDto>
            {
                new ClienteListadoDto(
                    "1",
                    "María Fernanda González",
                    "1798765432",
                    "CI",
                    "Guayaquil",
                    RolTitular,
                    "MFG",
                    "banco-internacional",
                    "Banco Internacional",
                    true
                ),
                new ClienteListadoDto(
                    "2",
                    "ACME S.A.",
                    "0993370116001",
                    "RUC",
                    "Quito",
                    RolTitular,
                    "AC",
                    "produbanco",
                    "Produbanco",
                    true
                ),
                new ClienteListadoDto(
                    "3",
                    "Roberto Martínez",
                    "1712345678",
                    "CI",
                    "Cuenca",
                    RolTitular,
                    "RM",
                    "banco-pichincha",
                    "Banco Pichincha",
                    true
                ),
                new ClienteListadoDto(
                    "4",
                    "Julio César González",
                    "1754321098",
                    "CI",
                    "Quito",
                    RolTitular,
                    "JCG",
                    "hunter",
                    "Hunter",
                    true
                ),
                new ClienteListadoDto(
                    "5",
                    "Carlos González",
                    "1711111111",
                    "CI",
                    "Guayaquil",
                    RolContratante,
                    "CG",
                    "gea",
                    "GEA",
                    true
                ),
                new ClienteListadoDto(
                    "6",
                    "Ana Lucía Pérez",
                    "1723456789",
                    "CI",
                    "Quito",
                    RolTitular,
                    "ALP",
                    "banco-internacional",
                    "Banco Internacional",
                    true
                ),
                new ClienteListadoDto(
                    "7",
                    "Tech Solutions Cía. Ltda.",
                    "0991234567001",
                    "RUC",
                    "Guayaquil",
                    RolContratante,
                    "TS",
                    "produbanco",
                    "Produbanco",
                    true
                )
            };

            // Aplicar filtros si se proporcionan
            if (!string.IsNullOrWhiteSpace(idSponsor))
            {
                clientes = clientes.Where(c => c.IdSponsor == idSponsor).ToList();
            }

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                clientes = clientes.Where(c =>
                    c.Nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase) || c.Identificador.Contains(busqueda, StringComparison.OrdinalIgnoreCase) || c.Ubicacion.Contains(busqueda, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            var totalRegistros = clientes.Count;

            // Aplicar paginación
            var clientesPaginados = clientes
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Retornar usando el helper de paginación
            return this.OkPaginado(
                clientesPaginados,
                totalRegistros,
                page,
                pageSize,
                "Clientes obtenidos exitosamente"
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener clientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener clientes");
        }
    }
}
