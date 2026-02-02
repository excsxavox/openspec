using System.Linq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones de consulta de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : VentasControladorBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IExportarVentasExcelServicio _exportarVentasExcelServicio;
    private readonly ObtenerVentaCompletaPorIdCasoDeUso _obtenerVentaCompletaPorIdCasoDeUso;
    private readonly IConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly IClienteRepositorio _clienteRepositorio;

    public VentasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IExportarVentasExcelServicio exportarVentasExcelServicio,
        ObtenerVentaCompletaPorIdCasoDeUso obtenerVentaCompletaPorIdCasoDeUso,
        IConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        IClienteRepositorio clienteRepositorio)
        : base(loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _exportarVentasExcelServicio = exportarVentasExcelServicio ?? throw new ArgumentNullException(nameof(exportarVentasExcelServicio));
        _obtenerVentaCompletaPorIdCasoDeUso = obtenerVentaCompletaPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerVentaCompletaPorIdCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
    }

    /// <summary>
    /// Consulta una lista de ventas con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="idCatEstado">Filtro opcional por estado de la venta</param>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] string? idCatEstado = null,
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = ConstruirConsultarVentasRequest(
                idCatEstado: idCatEstado,
                fechaVentaDesde: fechaVentaDesde,
                fechaVentaHasta: fechaVentaHasta);

            // CORRECCIÓN: Usar el mismo patrón que VentasClienteControlador para mantener consistencia
            // Si el token no tiene IdCompania, usar GuidDefaultDesarrollo para que coincida con la creación
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Ventas consultadas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar ventas");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar ventas");
        }
    }

    /// <summary>
    /// Obtiene una venta completa por ID con todas sus relaciones
    /// Incluye información de la venta, documentos, inmuebles, titular y métodos de pago
    /// </summary>
    /// <param name="idVenta">ID de la venta a consultar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Venta completa con todas sus relaciones</returns>
    [HttpGet("ventas/{idVenta}")]
    [ProducesResponseType(typeof(RespuestaApi<VentaCompletaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerVentaCompletaPorId(
        [FromRoute] Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerVentaCompletaPorIdCasoDeUso.EjecutarAsync(
                idVenta,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al obtener la venta", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta obtenida exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "obtener venta completa");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "obtener venta completa por ID", 
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Exporta las ventas filtradas a un archivo Excel
    /// Utiliza los mismos filtros que el endpoint de consulta para mantener consistencia
    /// </summary>
    /// <param name="idCatEstado">Filtro opcional por estado de la venta</param>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="idVendedor">Filtro opcional por ID del vendedor</param>
    /// <param name="idCliente">Filtro opcional por ID del cliente</param>
    /// <param name="idPlan">Filtro opcional por ID del plan</param>
    /// <param name="numeroIdentificacion">Filtro opcional por número de identificación del cliente (búsqueda parcial)</param>
    /// <param name="nombreCliente">Filtro opcional por nombre del cliente (búsqueda parcial)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpGet("ventas/exportar")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentasExcel(
        [FromQuery] string? idCatEstado = null,
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        [FromQuery] Guid? idVendedor = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] int? idPlan = null,
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] string? nombreCliente = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            
            // Si se proporciona número de identificación o nombre de cliente, buscar los IDs de clientes
            List<Guid>? idsClientes = null;
            if (!string.IsNullOrWhiteSpace(numeroIdentificacion) || !string.IsNullOrWhiteSpace(nombreCliente))
            {
                idsClientes = await BuscarIdsClientesPorFiltrosAsync(
                    idCompania,
                    numeroIdentificacion,
                    nombreCliente,
                    cancellationToken);
                
                if (idsClientes == null || idsClientes.Count == 0)
                {
                    return BadRequest(new { esExitoso = false, mensaje = "No se encontraron clientes con los filtros proporcionados" });
                }
            }

            var request = ConstruirConsultarVentasRequest(
                idCatEstado: idCatEstado,
                fechaVentaDesde: fechaVentaDesde,
                fechaVentaHasta: fechaVentaHasta,
                idVendedor: idVendedor,
                idCliente: idCliente,
                idsClientes: idsClientes,
                idPlan: idPlan);

            // Obtener todas las ventas sin paginación para la exportación completa
            // Al pasar null en ambos parámetros de paginación, el caso de uso ejecuta ConsultarTodosAsync
            // que retorna todos los registros que coincidan con los filtros aplicados
            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina: null,
                tamanoPagina: null,
                cancellationToken);

            var ventas = resultado.Datos ?? new List<VentaConClienteDto>();

            if (ventas.Count == 0)
            {
                return BadRequest(new { esExitoso = false, mensaje = "No hay ventas para exportar con los filtros aplicados" });
            }

            // Generar Excel
            var excelStream = await _exportarVentasExcelServicio.GenerarExcelAsync(ventas, cancellationToken);

            var nombreArchivo = $"ventas_exportacion_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excelStream, ContentTypeExcel, nombreArchivo);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "exportar ventas");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "exportar ventas a Excel");
        }
    }

    /// <summary>
    /// Consulta ventas completas por número de identificación o nombres/apellidos del cliente
    /// El campo numeroIdentificacion busca por: número de identificación exacto, número de identificación parcial (LIKE) y nombres/apellidos combinados (LIKE)
    /// Incluye validaciones y paginación
    /// </summary>
    /// <param name="request">Request con número de identificación o nombres/apellidos e ID de sponsor opcional</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas completas con validaciones y paginación</returns>
    [HttpPost("ventas/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarVentasCompletasResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentasPorCliente(
        [FromBody] ConsultarVentasPorClienteRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                return this.BadRequest("El número de identificación o nombres/apellidos es requerido");
            }

            var idCompaniaNullable = User.ObtenerIdCompania();
            if (!idCompaniaNullable.HasValue)
            {
                return this.BadRequest("No se pudo obtener el ID de compañía del token de autenticación");
            }

            var idCompania = idCompaniaNullable.Value;

            // Construir el request del caso de uso orquestado
            var filtros = new ConsultarVentasCompletasRequest(
                IdCompania: idCompania,
                NumeroIdentificacion: request.NumeroIdentificacion,
                IdSponsor: request.IdSponsor);

            var orquestadoRequest = new ConsultarVentasCompletasOrquestadoRequest(
                Filtros: filtros,
                IdCompaniaUsuario: idCompania,
                Pagina: pagina,
                TamanoPagina: tamanoPagina);

            var resultado = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                orquestadoRequest,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al consultar ventas", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Ventas consultadas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar ventas por cliente");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar ventas por cliente",
                new Dictionary<string, string> 
                { 
                    { "NumeroIdentificacion", request?.NumeroIdentificacion ?? "null" },
                    { "IdSponsor", request?.IdSponsor?.ToString() ?? "null" }
                });
        }
    }

    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros del query string
    /// Unifica la lógica para que ambos endpoints (consulta y exportación) usen los mismos filtros
    /// </summary>
    private static ConsultarVentasRequest ConstruirConsultarVentasRequest(
        string? idCatEstado = null,
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null,
        Guid? idVendedor = null,
        Guid? idCliente = null,
        List<Guid>? idsClientes = null,
        int? idPlan = null)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: idCatEstado,
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta,
            IdVendedor: idVendedor,
            IdCliente: idCliente,
            IdsClientes: idsClientes,
            IdPlan: idPlan);
    }

    /// <summary>
    /// Busca los IDs de clientes por número de identificación o nombre
    /// </summary>
    private async Task<List<Guid>> BuscarIdsClientesPorFiltrosAsync(
        Guid idCompania,
        string? numeroIdentificacion,
        string? nombreCliente,
        CancellationToken cancellationToken)
    {
        var filtrosCliente = new ConsultarClientesFiltros(
            IdCompania: idCompania,
            NumeroIdentificacion: numeroIdentificacion,
            NombresApellidos: nombreCliente);

        var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
        
        return clientes.Select(c => c.IdClientes).Distinct().ToList();
    }
}
