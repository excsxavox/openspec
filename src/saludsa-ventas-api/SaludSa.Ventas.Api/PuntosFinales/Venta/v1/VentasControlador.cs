using System.Linq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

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

    private readonly IConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IExportarVentasExcelServicio _exportarVentasExcelServicio;
    private readonly ObtenerVentaCompletaPorIdCasoDeUso _obtenerVentaCompletaPorIdCasoDeUso;
    private readonly IConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly IGenerarNombreArchivoDescargasServicio _generarNombreArchivoDescargasServicio;
    private readonly IServicioCompania _servicioCompania;
    private readonly IServicioUsuarios _servicioUsuarios;

    public VentasControlador(
        ILoggerPort loggerEventGrid,
        IConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IExportarVentasExcelServicio exportarVentasExcelServicio,
        ObtenerVentaCompletaPorIdCasoDeUso obtenerVentaCompletaPorIdCasoDeUso,
        IConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        IGenerarNombreArchivoDescargasServicio generarNombreArchivoDescargasServicio,
        IServicioCompania servicioCompania,
        IServicioUsuarios servicioUsuarios)
        : base(loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _exportarVentasExcelServicio = exportarVentasExcelServicio ?? throw new ArgumentNullException(nameof(exportarVentasExcelServicio));
        _obtenerVentaCompletaPorIdCasoDeUso = obtenerVentaCompletaPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerVentaCompletaPorIdCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _generarNombreArchivoDescargasServicio = generarNombreArchivoDescargasServicio ?? throw new ArgumentNullException(nameof(generarNombreArchivoDescargasServicio));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
    }

    /// <summary>
    /// Consulta una lista de ventas con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="request">Request con los filtros opcionales y parámetros de paginación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarVentasResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] ConsultarVentasRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request ??= new ConsultarVentasRequest();
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var idUsuario = User.ObtenerIdUsuario();
            var contextoZona = await _servicioUsuarios.ObtenerContextoZonaUsuarioAsync(idUsuario, cancellationToken);
            var idsCompaniaVentasJerarquia = contextoZona.IgnorarZonificacion
                ? (contextoZona.IdsTenantsVentasJerarquia ?? Array.Empty<Guid>())
                : null;

            var (idVendedorFiltro, idsJerarquiaZonaFiltro) = ObtenerFiltrosZonaVendedor(contextoZona, idUsuario, request.SoloZonasHijas);
            var (idLugarFiltro, idsLugaresFiltro) = await ObtenerFiltrosLugarAsync(
                request, idCompania, cancellationToken);
            idsLugaresFiltro = AplicarZonificacionALugares(contextoZona, idsLugaresFiltro);

            var consultarVentasRequest = new ConsultarVentasConFiltrosClienteRequest(
                IdCompania: idCompania,
                IdCatEstado: request.IdCatEstado,
                FechaVentaDesde: request.FechaVentaDesde,
                FechaVentaHasta: request.FechaVentaHasta,
                NumeroIdentificacion: request.NumeroIdentificacion,
                NombreCliente: request.NombreCliente,
                IdVendedor: idVendedorFiltro,
                IdsJerarquiaZona: idsJerarquiaZonaFiltro,
                IdLugar: idLugarFiltro,
                IdsLugares: idsLugaresFiltro,
                Pagina: request.Pagina,
                TamanoPagina: request.TamanoPagina,
                IdsCompaniaVentasJerarquia: idsCompaniaVentasJerarquia,
                IgnorarEnriquecimientoZonificacion: contextoZona.IgnorarZonificacion);

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                consultarVentasRequest,
                cancellationToken);

            var contextoLugar = ConstruirContextoLugarVentas(request);

            var responseDto = ConstruirConsultarVentasResponse(resultado, contextoZona, contextoLugar);
            var respuesta = RespuestaApi<ConsultarVentasResponseDto>.Exito(responseDto, "Ventas consultadas exitosamente");
            return this.Respuesta(respuesta);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar ventas");
            return ManejarErrorGeneral(ex, "consultar ventas");
        }
    }

    /// <summary>
    /// Indica si el usuario debe ver solo sus propias ventas (filtrar por IdVendedor), sin zonificación.
    /// Cierto cuando: EsUltimoNivel (zona sin hijos) o cuando la única zona visible es la suya (equivalente a hoja).
    /// </summary>
    private static bool EsZonaUltimoNivelOSoloMiZona(ContextoZonaUsuarioDto contextoZona)
    {
        if (contextoZona.EsUltimoNivel)
            return true;
        if (contextoZona.IdsZonasVisibles == null || contextoZona.IdsZonasVisibles.Count != 1)
            return false;
        return contextoZona.IdsZonasVisibles[0] == contextoZona.IdZona;
    }

    /// <summary>
    /// Obtiene los filtros de vendedor y jerarquía de zona según el contexto de zona del usuario.
    /// Cuando la zona es de último nivel (sin hijas) o solo tiene visible su propia zona, solo se traen ventas donde el usuario es el vendedor.
    /// </summary>
    private static (Guid? idVendedorFiltro, IEnumerable<Guid>? idsJerarquiaZonaFiltro) ObtenerFiltrosZonaVendedor(
        ContextoZonaUsuarioDto contextoZona,
        Guid idUsuario,
        bool? soloZonasHijas)
    {
        if (contextoZona.IgnorarZonificacion)
            return (null, null);
        if (EsZonaUltimoNivelOSoloMiZona(contextoZona))
            return (idUsuario, null);
        if (contextoZona.IdsZonasVisibles.Count == 0)
            return (null, null);
        var ids = soloZonasHijas == true
            ? contextoZona.IdsZonasVisibles.Where(id => id != contextoZona.IdZona).ToList()
            : contextoZona.IdsZonasVisibles;
        return (null, ids);
    }

    /// <summary>
    /// Obtiene los filtros de lugar (idLugar o idsLugares) según el request y la jerarquía de lugares.
    /// </summary>
    private async Task<(Guid? idLugarFiltro, IEnumerable<Guid>? idsLugaresFiltro)> ObtenerFiltrosLugarAsync(
        ConsultarVentasRequest request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        return await ObtenerFiltrosLugarAsync(
            request.IdLugar,
            request.SoloEsteLugar,
            request.SoloLugaresHijos,
            idCompania,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene los filtros de lugar (idLugar o idsLugares) según los parámetros y la jerarquía de lugares.
    /// Compartido entre consulta y exportación para mantener consistencia.
    /// </summary>
    private async Task<(Guid? idLugarFiltro, IEnumerable<Guid>? idsLugaresFiltro)> ObtenerFiltrosLugarAsync(
        Guid? idLugar,
        bool? soloEsteLugar,
        bool? soloLugaresHijos,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (!idLugar.HasValue || idLugar.Value == Guid.Empty)
            return (null, null);
        if (soloEsteLugar == true)
            return (idLugar, null);

        var idsLugares = await _servicioUsuarios.ObtenerIdsLugaresIncluyendoHijosAsync(
            idLugar.Value,
            idCompania,
            cancellationToken);
        if (soloLugaresHijos == true)
            return (null, idsLugares.Where(id => id != idLugar!.Value).ToList());
        if (idsLugares.Count > 0)
            return (null, idsLugares);
        return (idLugar, null);
    }

    /// <summary>
    /// Aplica la zonificación del usuario al filtro de lugares (restringe a IdsLugaresVisibles si aplica).
    /// Cuando la zona es de último nivel o solo visible su zona, no se aplica zonificación: solo se traen las ventas del vendedor.
    /// </summary>
    private static IEnumerable<Guid>? AplicarZonificacionALugares(
        ContextoZonaUsuarioDto contextoZona,
        IEnumerable<Guid>? idsLugaresFiltro)
    {
        if (contextoZona.IgnorarZonificacion || EsZonaUltimoNivelOSoloMiZona(contextoZona) || contextoZona.IdsLugaresVisibles == null)
            return idsLugaresFiltro;
        if (idsLugaresFiltro == null)
            return contextoZona.IdsLugaresVisibles;
        var setVisibles = contextoZona.IdsLugaresVisibles.ToHashSet();
        return idsLugaresFiltro.Where(id => setVisibles.Contains(id)).ToList();
    }

    /// <summary>
    /// Construye el DTO de contexto de lugar cuando el request incluye filtro por lugar.
    /// </summary>
    private static ContextoLugarVentasDto? ConstruirContextoLugarVentas(ConsultarVentasRequest request)
    {
        if (!request.IdLugar.HasValue || request.IdLugar.Value == Guid.Empty)
            return null;
        string descripcion;
        if (request.SoloLugaresHijos == true)
            descripcion = "Solo ventas de sucursales dependientes (excluye este lugar)";
        else if (request.SoloEsteLugar == true)
            descripcion = "Solo ventas de este lugar";
        else
            descripcion = "Ventas de este lugar y sucursales dependientes";
        return new ContextoLugarVentasDto(
            request.IdLugar,
            EsSoloEsteLugar: request.SoloEsteLugar == true,
            Descripcion: descripcion);
    }

    /// <summary>
    /// Construye la respuesta de consulta de ventas con datos paginados, contexto de zona y opcionalmente contexto de lugar.
    /// </summary>
    /// <param name="resultado">Respuesta del repositorio con ventas y paginación.</param>
    /// <param name="contextoZona">Contexto de zona del usuario.</param>
    /// <param name="contextoLugar">Contexto de lugar cuando se aplicó filtro por lugar (opcional).</param>
    /// <returns>DTO con datos, paginado, contexto de zona y contexto de lugar.</returns>
    private static ConsultarVentasResponseDto ConstruirConsultarVentasResponse(
        RespuestaConsultaRepositorio<VentaConClienteDto> resultado,
        ContextoZonaUsuarioDto contextoZona,
        ContextoLugarVentasDto? contextoLugar = null)
    {
        var totalRegistros = Math.Max(0, resultado.TotalRegistros ?? 0);
        var tamanoPagina = resultado.TamanoPagina > 0 ? resultado.TamanoPagina.Value : 1;
        var paginaActual = Math.Max(1, resultado.Pagina ?? 1);
        var totalPaginas = totalRegistros <= 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)tamanoPagina);
        if (totalPaginas > 0 && paginaActual > totalPaginas)
        {
            paginaActual = totalPaginas;
        }

        var paginado = new InformacionPaginacion(
            totalRegistros,
            paginaActual,
            tamanoPagina,
            totalPaginas);

        return new ConsultarVentasResponseDto
        {
            Datos = resultado.Datos ?? new List<VentaConClienteDto>(),
            Paginado = paginado,
            ContextoZona = ContextoZonaVentasDto.DesdeContextoUsuario(contextoZona),
            ContextoLugar = contextoLugar
        };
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
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status403Forbidden)]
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

            var ventaCompleta = resultado.Valor!;
            var idUsuario = User.ObtenerIdUsuario();
            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var contextoZona = await _servicioUsuarios.ObtenerContextoZonaUsuarioAsync(idUsuario, cancellationToken);

            // Ventas completadas: acceso por compañía del token (sin exigir zona/vendedor). Pendientes u otros estados: jerarquía como antes.
            bool tieneAcceso;
            if (contextoZona.IgnorarZonificacion)
                tieneAcceso = true;
            else if (VentaConsultaHelper.EsEstadoCompletado(ventaCompleta.Venta.IdCatEstado))
                tieneAcceso = ventaCompleta.Venta.IdCompania == idCompania;
            else
                tieneAcceso = EsZonaUltimoNivelOSoloMiZona(contextoZona)
                    ? ventaCompleta.Venta.IdVendedor == idUsuario
                    : contextoZona.IdsZonasVisibles.Count > 0 && contextoZona.IdsZonasVisibles.Contains(ventaCompleta.Venta.IdJerarquiaZona);

            if (!tieneAcceso)
            {
                return ControllerBaseExtensions.Forbid(
                    this,
                    "No tiene acceso a esta venta. Solo puede ver y editar ventas dentro de su jerarquía.");
            }

            return this.Ok(ventaCompleta, "Venta obtenida exitosamente");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "obtener venta completa");
            return ManejarErrorGeneral(ex, "obtener venta completa por ID", 
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Exporta las ventas filtradas a un archivo Excel
    /// Utiliza los mismos filtros que el endpoint de consulta para mantener consistencia
    /// </summary>
    /// <param name="request">Request con los filtros opcionales para exportar ventas</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpGet("ventas/exportar")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentasExcel(
        [FromQuery] ExportarVentasRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request ??= new ExportarVentasRequest();

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var idUsuario = User.ObtenerIdUsuario();
            var contextoZona = await _servicioUsuarios.ObtenerContextoZonaUsuarioAsync(idUsuario, cancellationToken);
            var idsCompaniaVentasJerarquia = contextoZona.IgnorarZonificacion
                ? (contextoZona.IdsTenantsVentasJerarquia ?? Array.Empty<Guid>())
                : null;

            // Usar la misma lógica de filtros que la consulta: zona/vendedor, lugar y zonificación
            var (idVendedorFiltro, idsJerarquiaZonaFiltro) = ObtenerFiltrosZonaVendedor(contextoZona, idUsuario, request.SoloZonasHijas);
            if (contextoZona.IgnorarZonificacion && request.IdVendedor.HasValue)
                idVendedorFiltro = request.IdVendedor;

            var (idLugarFiltro, idsLugaresFiltro) = await ObtenerFiltrosLugarAsync(
                request.IdLugar,
                request.SoloEsteLugar,
                request.SoloLugaresHijos,
                idCompania,
                cancellationToken);
            idsLugaresFiltro = AplicarZonificacionALugares(contextoZona, idsLugaresFiltro);

            var consultarRequest = new ConsultarVentasConFiltrosClienteRequest(
                IdCompania: idCompania,
                IdCatEstado: request.IdCatEstado,
                FechaVentaDesde: request.FechaVentaDesde,
                FechaVentaHasta: request.FechaVentaHasta,
                NumeroIdentificacion: request.NumeroIdentificacion,
                NombreCliente: request.NombreCliente,
                IdVendedor: idVendedorFiltro,
                IdCliente: request.IdCliente,
                IdPlan: request.IdPlan,
                IdsJerarquiaZona: idsJerarquiaZonaFiltro,
                IdLugar: idLugarFiltro,
                IdsLugares: idsLugaresFiltro,
                Pagina: null,
                TamanoPagina: null,
                IdsCompaniaVentasJerarquia: idsCompaniaVentasJerarquia);

            // Obtener todas las ventas sin paginación para la exportación completa
            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                consultarRequest,
                cancellationToken);

            var ventas = resultado.Datos ?? new List<VentaConClienteDto>();

            if (ventas.Count == 0)
            {
                return BadRequest(new { esExitoso = false, mensaje = "No hay ventas para exportar con los filtros aplicados" });
            }

            var filtrosAplicados = ConstruirFiltrosAplicadosExportar(request);
            var tituloReporte = string.Equals(request.IdCatEstado?.Trim(), "COMPLETADO", StringComparison.OrdinalIgnoreCase)
                ? "Reporte Ventas Realizadas"
                : "Reporte Ventas Pendientes";

            var nombreSponsor = "General";
            var resultadoNombre = await _servicioCompania.ObtenerNombreCompaniaAsync(idCompania, cancellationToken);
            if (resultadoNombre.EsExitoso && !string.IsNullOrWhiteSpace(resultadoNombre.Valor))
            {
                nombreSponsor = resultadoNombre.Valor;
            }

            // Generar Excel con diseño alineado a reportes (colores, autofiltros, filtros aplicados)
            var excelStream = await _exportarVentasExcelServicio.GenerarExcelAsync(
                ventas,
                filtrosAplicados,
                tituloReporte,
                nombreSponsor,
                cancellationToken);

            var usuario = User.Identity?.Name ?? "sistema";
            var nombreArchivo = await _generarNombreArchivoDescargasServicio.GenerarNombreArchivoYRegistrarAsync(
                "VentasPendientes",
                nombreSponsor,
                usuario,
                request.FechaVentaDesde,
                request.FechaVentaHasta,
                cancellationToken) ?? $"ventas_exportacion_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excelStream, ContentTypeExcel, nombreArchivo);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "exportar ventas");
            return ManejarErrorGeneral(ex, "exportar ventas a Excel");
        }
    }

    /// <summary>
    /// Construye el diccionario de filtros aplicados para la sección del Excel, siguiendo el diseño de reportes.
    /// Retorna null si no hay filtros aplicados.
    /// </summary>
    private static Dictionary<string, string>? ConstruirFiltrosAplicadosExportar(ExportarVentasRequest request)
    {
        var filtros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // No incluir el filtro Estado en el Excel: el título del reporte ya indica "Ventas Pendientes" o "Ventas Realizadas".

        if (request.FechaVentaDesde.HasValue)
        {
            filtros["Fecha venta desde"] = request.FechaVentaDesde.Value.ToString("dd/MM/yyyy");
        }

        if (request.FechaVentaHasta.HasValue)
        {
            filtros["Fecha venta hasta"] = request.FechaVentaHasta.Value.ToString("dd/MM/yyyy");
        }

        if (request.IdVendedor.HasValue)
        {
            filtros["ID vendedor"] = request.IdVendedor.Value.ToString();
        }

        if (request.IdCliente.HasValue)
        {
            filtros["ID cliente"] = request.IdCliente.Value.ToString();
        }

        if (request.IdPlan.HasValue)
        {
            filtros["ID plan"] = request.IdPlan.Value.ToString();
        }

        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            filtros["Número de identificación"] = request.NumeroIdentificacion.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.NombreCliente))
        {
            filtros["Nombre de cliente"] = request.NombreCliente.Trim();
        }

        if (request.IdLugar.HasValue && request.IdLugar.Value != Guid.Empty)
        {
            filtros["ID lugar"] = request.IdLugar.Value.ToString();
        }

        return filtros.Count > 0 ? filtros : null;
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
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar ventas por cliente");
            return ManejarErrorGeneral(ex, "consultar ventas por cliente",
                new Dictionary<string, string> 
                { 
                    { "NumeroIdentificacion", request?.NumeroIdentificacion ?? "null" },
                    { "IdSponsor", request?.IdSponsor?.ToString() ?? "null" }
                });
        }
    }

}
