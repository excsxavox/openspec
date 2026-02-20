using System.Linq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Controlador para operaciones de digitalización
/// Reutiliza la lógica de ventas y agrega funcionalidad de documentos
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/digitalizacion")]
[Produces("application/json")]
public class DigitalizacionControlador : VentasControladorBase
{
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogCantidadIntervinientes = "CantidadIntervinientes";
    private const string ClaveLogCantidadClientes = "CantidadClientes";

    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;

    public DigitalizacionControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        CrearDocumentoCasoDeUso crearDocumentoCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarDocumentoCasoDeUso,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IServicioCatalogos servicioCatalogos,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio)
        : base(loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _crearDocumentoCasoDeUso = crearDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(crearDocumentoCasoDeUso));
        _eliminarDocumentoCasoDeUso = eliminarDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarDocumentoCasoDeUso));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
    }

    /// <summary>
    /// Consulta ventas para digitalización por query params (GET).
    /// El front debe enviar: idTenant, estados (array), fechaDesde, fechaHasta, pagina, tamanoPagina. Resto opcional.
    /// </summary>
    /// <param name="idTenant">ID del tenant/sponsor (idCompania)</param>
    /// <param name="region">Región/zona (IdJerarquiaZona como GUID)</param>
    /// <param name="estados">Estados de la venta (array: estados=Activo&amp;estados=Anulado&amp;estados=Cancelado). Uno o varios.</param>
    /// <param name="grupoProducto">Grupo de producto (int, CodigoAffinity o GUID - se resuelve vía catálogo)</param>
    /// <param name="producto">Producto (int, CodigoAffinity o GUID)</param>
    /// <param name="plan">Plan (int, CodigoAffinity o GUID)</param>
    /// <param name="fechaDesde">Fecha de venta desde (inclusive)</param>
    /// <param name="fechaHasta">Fecha de venta hasta (inclusive)</param>
    /// <param name="pagina">Número de página</param>
    /// <param name="tamanoPagina">Tamaño de página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes</returns>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ConsultarDigitalizacionGet(
        [FromQuery] Guid? idTenant = null,
        [FromQuery] string? region = null,
        [FromQuery] string[]? estados = null,
        [FromQuery] string? grupoProducto = null,
        [FromQuery] string? producto = null,
        [FromQuery] string? plan = null,
        [FromQuery] DateTime? fechaDesde = null,
        [FromQuery] DateTime? fechaHasta = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ConsultarDigitalizacionRequest(
            Sponsor: idTenant?.ToString(),
            Estados: estados?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList(),
            GrupoProductoCodigoAffinity: string.IsNullOrWhiteSpace(grupoProducto) ? null : grupoProducto,
            ProductoCodigoAffinity: string.IsNullOrWhiteSpace(producto) ? null : producto,
            PlanCodigoAffinity: string.IsNullOrWhiteSpace(plan) ? null : plan,
            Region: region,
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);
        return ConsultarDigitalizacionCore(request, pagina, tamanoPagina, cancellationToken);
    }

    /// <summary>
    /// Consulta una lista de ventas para digitalización con información de clientes y filtros opcionales.
    /// Igual que Reportes: POST con body, soporta FiltrosDinamicos para zonificación dinámica (region, zona, agencia, sucursal, lugar).
    /// Paginación en query params: ?pagina=1&amp;tamanoPagina=25
    /// </summary>
    /// <param name="request">Filtros de consulta en body (sponsor, estados, fechas, FiltrosDinamicos para zonificación)</param>
    /// <param name="pagina">Número de página (query param)</param>
    /// <param name="tamanoPagina">Tamaño de página (query param)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpPost("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ConsultarDigitalizacionPost(
        [FromBody] ConsultarDigitalizacionRequest? request = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarDigitalizacionRequest();
        return ConsultarDigitalizacionCore(request, pagina, tamanoPagina, cancellationToken);
    }

    /// <summary>
    /// Lógica compartida de consulta digitalización (GET y POST).
    /// </summary>
    private async Task<IActionResult> ConsultarDigitalizacionCore(
        ConsultarDigitalizacionRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        try
        {
            // Buscar clientes por número de identificación del titular si se proporciona
            List<Guid>? idsClientes = null;
            if (!string.IsNullOrWhiteSpace(request.IdentificacionTitular))
            {
                idsClientes = await BuscarClientesPorIdentificacionTitularAsync(
                    request.IdentificacionTitular,
                    cancellationToken);
            }

            // Extraer zonificación dinámica (zona, agencia, lugar) desde request y FiltrosDinamicos
            var idJerarquiaZona = FiltrosZonificacionDigitalizacionHelper.ExtraerIdJerarquiaZona(request);
            var idLugar = FiltrosZonificacionDigitalizacionHelper.ExtraerIdLugar(request);

            // Resolver grupo de producto, producto y plan desde CodigoAffinity o GUID vía catálogo (como Reportes exportar)
            var idGrupoProducto = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdGrupoProductoAsync(
                FiltrosZonificacionDigitalizacionHelper.ExtraerValorGrupoProducto(request),
                _conversionCodigosAffinityServicio,
                cancellationToken);
            var idProducto = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdProductoAsync(
                FiltrosZonificacionDigitalizacionHelper.ExtraerValorProducto(request),
                _conversionCodigosAffinityServicio,
                cancellationToken);
            var idPlan = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdPlanAsync(
                FiltrosZonificacionDigitalizacionHelper.ExtraerValorPlan(request),
                _conversionCodigosAffinityServicio,
                cancellationToken);

            // Resolver filtro de estado: solo los estados que envía el front (uno o varios). Sin envío = sin filtro.
            // Se usa siempre IdsCatEstado con código y GUID para que coincida sin importar si Ventas.IdCatEstado guarda código o GUID.
            string? idCatEstado = null;
            List<string>? idsCatEstado = null;
            var codigosEstado = ObtenerCodigosEstadoDesdeRequest(request);
            if (codigosEstado.Count > 0)
            {
                idsCatEstado = await _servicioCatalogos.ObtenerValoresEstadoParaFiltroAsync(
                    "ESTADO", codigosEstado, cancellationToken);
                if (idsCatEstado.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"No se pudo resolver ningún estado desde el catálogo. Códigos enviados: {string.Join(", ", codigosEstado)}");
                }
                LoggerEventGrid.Info("Estados resueltos para filtro digitalización",
                    new Dictionary<string, string>
                    {
                        { "CodigosBuscados", string.Join(", ", codigosEstado) },
                        { "CantidadValores", idsCatEstado.Count.ToString() }
                    });
            }

            var parametros = new ParametrosConsultaDigitalizacion(
                IdCatEstado: idCatEstado,
                IdsCatEstado: idsCatEstado,
                IdGrupoProducto: idGrupoProducto ?? request.GrupoProducto,
                IdProducto: idProducto ?? request.Producto,
                IdPlan: idPlan ?? request.Plan,
                IdJerarquiaZona: idJerarquiaZona,
                IdLugar: idLugar,
                FechaVentaDesde: request.FechaDesde,
                FechaVentaHasta: request.FechaHasta,
                IdsClientes: idsClientes);
            var consultarVentasRequest = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

            // Si se proporciona sponsor, usarlo como idCompania
            Guid? idCompania = null;
            if (!string.IsNullOrEmpty(request.Sponsor) && Guid.TryParse(request.Sponsor, out var sponsorGuid))
            {
                idCompania = sponsorGuid;
            }
            else
            {
                // Si no se proporciona sponsor, obtener del token
                idCompania = User.ObtenerIdCompania();
            }

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                consultarVentasRequest,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            // Enriquecer con NumeroCertificado del documento relacionado a cada venta
            var ventasEnriquecidas = await EnriquecerVentasConNumeroCertificadoAsync(
                resultado.Datos ?? new List<VentaConClienteDto>(),
                cancellationToken);
            resultado.Datos = ventasEnriquecidas;

            return this.RespuestaDesdeRepositorio(resultado, "Digitalización consultada exitosamente");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar digitalización");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar digitalización");
        }
    }

    /// <summary>
    /// Obtiene los documentos asociados a una venta específica
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de documentos asociados a la venta</returns>
    [HttpGet("ventas/{idVenta}/documentos")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<DocumentoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDocumentosPorVenta(
        [FromRoute] Guid idVenta,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ConsultarDocumentosRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: null,
                IdCatEstadoDocumento: null,
                NumeroCertificado: null,
                IdGeneradoPorUsuario: null,
                FechaGeneracionDesde: null,
                FechaGeneracionHasta: null);

            var resultado = await _consultarDocumentosCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Documentos consultados exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar documentos");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar documentos de la venta",
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Crea un nuevo documento asociado a una venta (con archivo)
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="formRequest">Datos del formulario con el archivo y metadatos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Documento creado</returns>
    [HttpPost("ventas/{idVenta}/documentos")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(RespuestaApi<CrearDocumentoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearDocumento(
        [FromRoute] Guid idVenta,
        [FromForm] CrearDocumentoFormRequest formRequest,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (formRequest?.Archivo == null || formRequest.Archivo.Length == 0)
            {
                return this.BadRequest("Error al crear documento", new List<string> { "El archivo es requerido" });
            }

            // Obtener ID del usuario desde el token JWT
            Guid idUsuario;
            string usuarioAuditoria;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
                usuarioAuditoria = idUsuario.ToString();
            }
            catch (UnauthorizedAccessException)
            {
                return ManejarErrorAutorizacion(new UnauthorizedAccessException("No se pudo obtener el ID del usuario"), "crear documento");
            }

            // Leer el contenido del archivo
            byte[] contenidoArchivo;
            using (var memoryStream = new MemoryStream())
            {
                await formRequest.Archivo.CopyToAsync(memoryStream, cancellationToken);
                contenidoArchivo = memoryStream.ToArray();
            }

            // Obtener extensión del archivo
            var extension = Path.GetExtension(formRequest.Archivo.FileName).TrimStart('.');

            // Crear request con el contenido del archivo (valores por defecto si tipo y estado no se proporcionan)
            var idCatTipoDocumento = string.IsNullOrWhiteSpace(formRequest.IdCatTipoDocumento)
                ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
                : formRequest.IdCatTipoDocumento;
            var idCatEstadoDocumento = string.IsNullOrWhiteSpace(formRequest.IdCatEstadoDocumento)
                ? ValoresConstantes.IdCatEstadoDocumentoCargado
                : formRequest.IdCatEstadoDocumento;

            var request = new CrearDocumentoRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: idCatTipoDocumento,
                NumeroCertificado: formRequest.NumeroCertificado,
                Repositorio: null, // Se generará al subir a blob storage
                NombreArchivo: formRequest.Archivo.FileName,
                Extension: extension,
                Tamanio: (int)formRequest.Archivo.Length,
                IdCatEstadoDocumento: idCatEstadoDocumento,
                IdGeneradoPorUsuario: idUsuario,
                FechaGeneracion: DateTime.UtcNow,
                ReferenciaExterna: formRequest.ReferenciaExterna,
                IdContratoAffinity: formRequest.IdContratoAffinity,
                CodigoDigitalizacion: formRequest.CodigoDigitalizacion,
                ContenidoArchivo: contenidoArchivo);

            var resultado = await _crearDocumentoCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear documento", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Documento creado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "crear documento");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "crear documento",
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Elimina (soft delete) un documento
    /// </summary>
    /// <param name="idDocumento">ID del documento a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de eliminación</returns>
    [HttpDelete("documentos/{idDocumento}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarDocumentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarDocumento(
        [FromRoute] Guid idDocumento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

            // Obtener ID del usuario desde el token JWT
            Guid idUsuario;
            string usuarioAuditoria;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
                usuarioAuditoria = idUsuario.ToString();
            }
            catch (UnauthorizedAccessException)
            {
                return ManejarErrorAutorizacion(new UnauthorizedAccessException("No se pudo obtener el ID del usuario"), "eliminar documento");
            }

            var resultado = await _eliminarDocumentoCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Documento no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar documento", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Documento eliminado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "eliminar documento");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "eliminar documento",
                new Dictionary<string, string> { { "IdDocumento", idDocumento.ToString() } });
        }
    }

    /// <summary>
    /// Enriquece las ventas con NumeroCertificado del documento relacionado.
    /// Prioriza documentos de tipo DIGITALIZACION o CERTIFICADO; si no hay, usa el primero.
    /// </summary>
    private async Task<List<VentaConClienteDto>> EnriquecerVentasConNumeroCertificadoAsync(
        List<VentaConClienteDto> ventas,
        CancellationToken cancellationToken)
    {
        if (ventas.Count == 0)
        {
            return ventas;
        }

        var idsVentas = ventas.Select(v => v.IdVentas).Distinct().ToList();
        var documentosPorVenta = await _documentoRepositorio.ObtenerPorIdsVentasAsync(idsVentas, cancellationToken);

        return ventas.Select(venta =>
        {
            var documentos = documentosPorVenta.GetValueOrDefault(venta.IdVentas) ?? [];
            var docPrincipal = documentos
                .FirstOrDefault(d => string.Equals(d.IdCatTipoDocumento, ValoresConstantes.IdCatTipoDocumentoDigitalizacion, StringComparison.OrdinalIgnoreCase))
                ?? documentos.FirstOrDefault(d => string.Equals(d.IdCatTipoDocumento, ValoresConstantes.IdCatTipoDocumentoCertificado, StringComparison.OrdinalIgnoreCase))
                ?? documentos.FirstOrDefault();

            var numeroCertificado = docPrincipal?.NumeroCertificado;
            return venta with { NumeroCertificado = numeroCertificado, CantidadDocumentos = documentos.Count };
        }).ToList();
    }

    /// <summary>
    /// Busca clientes por número de identificación del titular
    /// </summary>
    private async Task<List<Guid>> BuscarClientesPorIdentificacionTitularAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        try
        {
            // Buscar TODOS los intervinientes con este número de identificación
            // porque puede haber duplicados en la base de datos
            var filtrosInterviniente = new ConsultarIntervinientesFiltros(
                IdCompania: null, // Buscar en todas las compañías
                NumeroIdentificacion: numeroIdentificacion);

            var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                filtrosInterviniente,
                cancellationToken);

            var idsIntervinientes = intervinientes
                .Where(p => p.Activo)
                .Select(p => p.IdIntervinientes)
                .ToList();

            if (idsIntervinientes.Count == 0)
            {
                LoggerEventGrid.Info("No se encontraron intervinientes con el número de identificación proporcionado",
                    new Dictionary<string, string> { { ClaveLogNumeroIdentificacion, numeroIdentificacion } });
                return new List<Guid>();
            }

            LoggerEventGrid.Info("Búsqueda de intervinientes por número de identificación completada",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion },
                    { ClaveLogCantidadIntervinientes, idsIntervinientes.Count.ToString() }
                });

            // Buscar TODOS los clientes de TODOS los intervinientes encontrados
            var idsClientes = new List<Guid>();
            foreach (var idInterviniente in idsIntervinientes)
            {
                var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: idInterviniente);
                var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
                var clientesActivos = VentaConsultaHelper.ObtenerIdsClientesActivos(clientes);
                idsClientes.AddRange(clientesActivos);
            }

            // Eliminar duplicados
            idsClientes = idsClientes.Distinct().ToList();

            LoggerEventGrid.Info("Búsqueda de clientes asociados completada",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion },
                    { ClaveLogCantidadClientes, idsClientes.Count.ToString() }
                });

            return idsClientes;
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error("Error al buscar clientes por número de identificación del titular", ex,
                new Dictionary<string, string> { { ClaveLogNumeroIdentificacion, numeroIdentificacion } });
            return new List<Guid>();
        }
    }

    /// <summary>
    /// Obtiene los códigos de estado desde el request (Estados o FiltrosDinamicos.estados).
    /// </summary>
    private static List<string> ObtenerCodigosEstadoDesdeRequest(ConsultarDigitalizacionRequest request)
    {
        if (request.Estados != null && request.Estados.Any())
        {
            return request.Estados
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList();
        }
        return FiltrosZonificacionDigitalizacionHelper.ExtraerEstadosDesdeFiltrosDinamicos(request.FiltrosDinamicos);
    }

}
