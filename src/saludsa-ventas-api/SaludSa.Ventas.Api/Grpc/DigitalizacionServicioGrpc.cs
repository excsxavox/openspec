using Google.Protobuf;
using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Api.Grpc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using System.Globalization;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Digitalización
/// </summary>
public class DigitalizacionServicioGrpc : DigitalizacionGrpc.DigitalizacionGrpcBase
{
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioCatalogos _servicioCatalogos;

    public DigitalizacionServicioGrpc(
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        CrearDocumentoCasoDeUso crearDocumentoCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarDocumentoCasoDeUso,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioCatalogos servicioCatalogos)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _crearDocumentoCasoDeUso = crearDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(crearDocumentoCasoDeUso));
        _eliminarDocumentoCasoDeUso = eliminarDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarDocumentoCasoDeUso));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
    }

    public override async Task<ConsultarDigitalizacionRespuesta> ConsultarDigitalizacion(
        ConsultarDigitalizacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var idsClientes = await ObtenerIdsClientesSiExisteAsync(request, context.CancellationToken);
            var (fechaDesde, fechaHasta) = ParsearFechas(request);

            // Resolver filtro de estado: si el request envía estado, filtrar solo por ese; si no, por defecto Activo, Anulado, Cancelado
            string? idCatEstado = null;
            List<string>? idsCatEstado = null;
            var estadoFiltro = request.Estado?.Trim();
            var sinFiltroEstado = string.IsNullOrEmpty(estadoFiltro) ||
                string.Equals(estadoFiltro, "Todos", StringComparison.OrdinalIgnoreCase);

            if (sinFiltroEstado)
            {
                idsCatEstado = await ResolverIdsEstadoPorCodigosAsync(
                    ["ACTIVO", "ANULADO", "CANCELADO"],
                    context.CancellationToken);
            }
            else
            {
                idCatEstado = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
                    "ESTADO", estadoFiltro!, context.CancellationToken)
                    ?? throw new RpcException(new Status(StatusCode.FailedPrecondition,
                        $"No se pudo resolver el estado '{estadoFiltro}' desde el catálogo."));
            }

            var consultarVentasRequest = ConstruirRequestConsulta(request, idsClientes, fechaDesde, fechaHasta, idCatEstado, idsCatEstado);
            var idCompania = ObtenerIdCompania(request);

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                consultarVentasRequest,
                idCompania,
                request.Pagina > 0 ? request.Pagina : null,
                request.TamanoPagina > 0 ? request.TamanoPagina : null,
                context.CancellationToken);

            var ventasEnriquecidas = await EnriquecerVentasConNumeroCertificadoAsync(
                resultado.Datos ?? new List<Core.Certificado.Aplicacion.Ventas.VentaConClienteDto>(),
                context.CancellationToken);
            resultado.Datos = ventasEnriquecidas;

            return ConstruirRespuesta(resultado);
        }
        catch (Exception ex)
        {
            throw new RpcException(new Status(StatusCode.Internal, $"Error al consultar digitalización: {ex.Message}"));
        }
    }

    public override async Task<ConsultarDocumentosPorVentaRespuesta> ConsultarDocumentosPorVenta(
        ConsultarDocumentosPorVentaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdVenta, out var idVenta))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El ID de venta no es válido"));
            }

            var consultarRequest = new ConsultarDocumentosRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: null,
                IdCatEstadoDocumento: null,
                NumeroCertificado: null,
                IdGeneradoPorUsuario: null,
                FechaGeneracionDesde: null,
                FechaGeneracionHasta: null);

            var resultado = await _consultarDocumentosCasoDeUso.EjecutarAsync(
                consultarRequest,
                request.Pagina > 0 ? request.Pagina : null,
                request.TamanoPagina > 0 ? request.TamanoPagina : null,
                context.CancellationToken);

            var respuesta = new ConsultarDocumentosPorVentaRespuesta
            {
                Exito = true,
                Mensaje = "Documentos consultados exitosamente"
            };

            // Mapear documentos
            if (resultado.Datos != null)
            {
                foreach (var documento in resultado.Datos)
                {
                    respuesta.Documentos.Add(MapearDocumentoDto(documento));
                }
            }

            // Mapear paginación
            if (resultado.EsPaginada && resultado.Pagina.HasValue && resultado.TamanoPagina.HasValue)
            {
                respuesta.Paginacion = MapearPaginacionDto(resultado);
            }

            return respuesta;
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RpcException(new Status(StatusCode.Internal, $"Error al consultar documentos: {ex.Message}"));
        }
    }

    public override async Task<CrearDocumentoRespuesta> CrearDocumento(
        CrearDocumentoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdVenta, out var idVenta))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El ID de venta no es válido"));
            }

            if (request.ContenidoArchivo == null || request.ContenidoArchivo.Length == 0)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El contenido del archivo es requerido"));
            }

            // Obtener ID del usuario desde el contexto gRPC (metadata)
            var usuarioAuditoria = ObtenerUsuarioDesdeContexto(context);

            // Valores por defecto si tipo y estado no se proporcionan
            var idCatTipoDocumento = string.IsNullOrWhiteSpace(request.IdCatTipoDocumento)
                ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
                : request.IdCatTipoDocumento;
            var idCatEstadoDocumento = string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento)
                ? ValoresConstantes.IdCatEstadoDocumentoCargado
                : request.IdCatEstadoDocumento;

            var crearRequest = new CrearDocumentoRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: idCatTipoDocumento,
                NumeroCertificado: string.IsNullOrWhiteSpace(request.NumeroCertificado) ? null : request.NumeroCertificado,
                Repositorio: null, // Se generará al subir a blob storage
                NombreArchivo: request.NombreArchivo,
                Extension: request.Extension,
                Tamanio: request.Tamanio,
                IdCatEstadoDocumento: idCatEstadoDocumento,
                IdGeneradoPorUsuario: Guid.Parse(usuarioAuditoria),
                FechaGeneracion: DateTime.UtcNow,
                ReferenciaExterna: string.IsNullOrWhiteSpace(request.ReferenciaExterna) ? null : request.ReferenciaExterna,
                IdContratoAffinity: request.IdContratoAffinity > 0 ? request.IdContratoAffinity : null,
                CodigoDigitalizacion: string.IsNullOrWhiteSpace(request.CodigoDigitalizacion) ? null : request.CodigoDigitalizacion,
                ContenidoArchivo: request.ContenidoArchivo.ToByteArray());

            var resultado = await _crearDocumentoCasoDeUso.EjecutarAsync(
                crearRequest,
                usuarioAuditoria,
                context.CancellationToken);

            if (resultado.EsFallido)
            {
                return new CrearDocumentoRespuesta
                {
                    Exito = false,
                    Mensaje = resultado.Error ?? "Error al crear documento"
                };
            }

            var respuestaCreacion = resultado.Valor!;
            return new CrearDocumentoRespuesta
            {
                Exito = true,
                Mensaje = "Documento creado exitosamente",
                Documento = MapearDocumentoDto(respuestaCreacion.Documento)
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RpcException(new Status(StatusCode.Internal, $"Error al crear documento: {ex.Message}"));
        }
    }

    public override async Task<EliminarDocumentoRespuesta> EliminarDocumento(
        EliminarDocumentoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdDocumento, out var idDocumento))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El ID del documento no es válido"));
            }

            var eliminarRequest = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

            // Obtener ID del usuario desde el contexto gRPC (metadata)
            var usuarioAuditoria = ObtenerUsuarioDesdeContexto(context);

            var resultado = await _eliminarDocumentoCasoDeUso.EjecutarAsync(
                eliminarRequest,
                usuarioAuditoria,
                context.CancellationToken);

            if (resultado.EsFallido)
            {
                return new EliminarDocumentoRespuesta
                {
                    Exito = false,
                    Mensaje = resultado.Error ?? "Error al eliminar documento"
                };
            }

            return new EliminarDocumentoRespuesta
            {
                Exito = true,
                Mensaje = "Documento eliminado exitosamente",
                IdDocumento = request.IdDocumento
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RpcException(new Status(StatusCode.Internal, $"Error al eliminar documento: {ex.Message}"));
        }
    }

    private async Task<List<Guid>> BuscarClientesPorIdentificacionTitularAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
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
            return new List<Guid>();
        }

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

        return idsClientes;
    }

    /// <summary>
    /// Obtiene los IDs de clientes si se proporciona identificación del titular
    /// </summary>
    private async Task<List<Guid>?> ObtenerIdsClientesSiExisteAsync(
        ConsultarDigitalizacionSolicitud request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.IdentificacionTitular))
        {
            return null;
        }

        return await BuscarClientesPorIdentificacionTitularAsync(
            request.IdentificacionTitular,
            cancellationToken);
    }

    /// <summary>
    /// Parsea las fechas desde y hasta del request
    /// </summary>
    private static (DateTime? fechaDesde, DateTime? fechaHasta) ParsearFechas(ConsultarDigitalizacionSolicitud request)
    {
        DateTime? fechaDesde = null;
        DateTime? fechaHasta = null;

        if (!string.IsNullOrWhiteSpace(request.FechaDesde) && 
            DateTime.TryParse(request.FechaDesde, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaDesdeParsed))
        {
            fechaDesde = fechaDesdeParsed;
        }

        if (!string.IsNullOrWhiteSpace(request.FechaHasta) && 
            DateTime.TryParse(request.FechaHasta, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaHastaParsed))
        {
            fechaHasta = fechaHastaParsed;
        }

        return (fechaDesde, fechaHasta);
    }

    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros de digitalización (zonificación dinámica como Reportes)
    /// </summary>
    private static ConsultarVentasRequest ConstruirRequestConsulta(
        ConsultarDigitalizacionSolicitud request,
        List<Guid>? idsClientes,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? idCatEstado,
        List<string>? idsCatEstado)
    {
        var idJerarquiaZona = ExtraerGuid(request.Zona) ?? ExtraerGuid(request.Region);
        var idLugar = ExtraerGuid(request.Lugar);

        var parametros = new ParametrosConsultaDigitalizacion(
            IdCatEstado: idCatEstado,
            IdsCatEstado: idsCatEstado,
            IdGrupoProducto: request.GrupoProducto > 0 ? request.GrupoProducto : null,
            IdProducto: request.Producto > 0 ? request.Producto : null,
            IdPlan: request.Plan > 0 ? request.Plan : null,
            IdJerarquiaZona: idJerarquiaZona,
            IdLugar: idLugar,
            FechaVentaDesde: fechaDesde,
            FechaVentaHasta: fechaHasta,
            IdsClientes: idsClientes);
        return ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);
    }

    private static Guid? ExtraerGuid(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) || !Guid.TryParse(valor, out var guid) || guid == Guid.Empty)
            return null;
        return guid;
    }

    /// <summary>
    /// Obtiene el ID de compañía desde el sponsor del request
    /// </summary>
    private static Guid? ObtenerIdCompania(ConsultarDigitalizacionSolicitud request)
    {
        if (!string.IsNullOrWhiteSpace(request.Sponsor) && Guid.TryParse(request.Sponsor, out var sponsorGuid))
        {
            return sponsorGuid;
        }

        return null;
    }

    /// <summary>
    /// Resuelve varios códigos de estado desde el catálogo ESTADO y retorna la lista de GUIDs.
    /// </summary>
    private async Task<List<string>> ResolverIdsEstadoPorCodigosAsync(
        string[] codigos,
        CancellationToken cancellationToken)
    {
        var lista = new List<string>();
        foreach (var codigo in codigos)
        {
            var id = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
                "ESTADO", codigo, cancellationToken);
            if (!string.IsNullOrEmpty(id))
            {
                lista.Add(id);
            }
        }
        if (lista.Count == 0)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition,
                "No se pudo resolver ningún estado (Activo, Anulado, Cancelado) desde el catálogo."));
        }
        return lista;
    }

    /// <summary>
    /// Enriquece las ventas con NumeroCertificado del documento relacionado.
    /// </summary>
    private async Task<List<Core.Certificado.Aplicacion.Ventas.VentaConClienteDto>> EnriquecerVentasConNumeroCertificadoAsync(
        List<Core.Certificado.Aplicacion.Ventas.VentaConClienteDto> ventas,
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
    /// Construye la respuesta de digitalización con ventas y paginación
    /// </summary>
    private static ConsultarDigitalizacionRespuesta ConstruirRespuesta(RespuestaConsultaRepositorio<Core.Certificado.Aplicacion.Ventas.VentaConClienteDto> resultado)
    {
        var respuesta = new ConsultarDigitalizacionRespuesta
        {
            Exito = true,
            Mensaje = "Digitalización consultada exitosamente"
        };

        if (resultado.Datos != null)
        {
            foreach (var venta in resultado.Datos)
            {
                respuesta.Ventas.Add(MapearVentaConClienteDto(venta));
            }
        }

        if (resultado.EsPaginada && resultado.Pagina.HasValue && resultado.TamanoPagina.HasValue)
        {
            respuesta.Paginacion = MapearPaginacionDto(resultado);
        }

        return respuesta;
    }

    private static VentaConClienteDto MapearVentaConClienteDto(Core.Certificado.Aplicacion.Ventas.VentaConClienteDto venta)
    {
        return new VentaConClienteDto
        {
            IdVentas = venta.IdVentas.ToString(),
            IdProducto = venta.IdProducto ?? 0,
            NombreProducto = venta.NombreProducto ?? string.Empty,
            FechaVenta = venta.FechaVenta?.ToString("O") ?? string.Empty,
            FechaCreacion = venta.FechaCreacion?.ToString("O"),
            IdGrupoProducto = venta.IdGrupoProducto ?? 0,
            NombreGrupoProducto = venta.NombreGrupoProducto ?? string.Empty,
            IdPlan = venta.IdPlan ?? 0,
            NombrePlan = venta.NombrePlan ?? string.Empty,
            IdVendedor = venta.IdVendedor.ToString(),
            NombreVendedor = venta.NombreVendedor ?? string.Empty,
            IdCliente = venta.IdCliente.ToString(),
            NombreCliente = venta.NombreCliente ?? string.Empty,
            IdCatEstado = venta.IdCatEstado,
            IdJerarquiaZona = venta.IdJerarquiaZona.ToString(),
            NombreJerarquiaZona = venta.NombreJerarquiaZona ?? string.Empty,
            IdLugar = venta.IdLugar.ToString(),
            NombreLugar = venta.NombreLugar ?? string.Empty,
            Sucursal = venta.Sucursal ?? string.Empty,
            NumeroCertificado = venta.NumeroCertificado ?? string.Empty,
            CantidadDocumentos = venta.CantidadDocumentos
        };
    }

    private static DocumentoDto MapearDocumentoDto(Core.Certificado.Aplicacion.Documentos.DocumentoDto documento)
    {
        return new DocumentoDto
        {
            IdDocumentos = documento.IdDocumentos.ToString(),
            IdVentas = documento.IdVentas.ToString(),
            IdCatTipoDocumento = documento.IdCatTipoDocumento,
            NumeroCertificado = documento.NumeroCertificado ?? string.Empty,
            Repositorio = documento.Repositorio,
            NombreArchivo = documento.NombreArchivo,
            Extension = documento.Extension,
            Tamanio = documento.Tamanio,
            IdCatEstadoDocumento = documento.IdCatEstadoDocumento,
            IdGeneradoPorUsuario = documento.IdGeneradoPorUsuario.ToString(),
            FechaGeneracion = documento.FechaGeneracion?.ToString("O") ?? string.Empty,
            ReferenciaExterna = documento.ReferenciaExterna ?? string.Empty,
            IdContratoAffinity = documento.IdContratoAffinity ?? 0,
            CodigoDigitalizacion = documento.CodigoDigitalizacion ?? string.Empty,
            Activo = documento.Activo,
            FechaCreacion = documento.FechaCreacion?.ToString("O") ?? string.Empty,
            FechaModificacion = documento.FechaModificacion?.ToString("O") ?? string.Empty,
            FechaEliminacion = documento.FechaEliminacion?.ToString("O") ?? string.Empty,
            UsuarioCreacion = documento.UsuarioCreacion,
            UsuarioModificacion = documento.UsuarioModificacion ?? string.Empty,
            UsuarioEliminacion = documento.UsuarioEliminacion ?? string.Empty
        };
    }

    /// <summary>
    /// Mapea RespuestaConsultaRepositorio a PaginacionDto para gRPC
    /// </summary>
    private static PaginacionDto MapearPaginacionDto<T>(RespuestaConsultaRepositorio<T> respuestaRepositorio)
    {
        if (!respuestaRepositorio.EsPaginada || !respuestaRepositorio.Pagina.HasValue || !respuestaRepositorio.TamanoPagina.HasValue)
        {
            return new PaginacionDto();
        }

        var totalRegistros = respuestaRepositorio.TotalRegistros ?? 0;
        var paginaActual = respuestaRepositorio.Pagina.Value;
        var tamanoPagina = respuestaRepositorio.TamanoPagina.Value;
        var totalPaginas = tamanoPagina > 0 ? (int)Math.Ceiling(totalRegistros / (double)tamanoPagina) : 0;

        return new PaginacionDto
        {
            PaginaActual = paginaActual,
            TamanoPagina = tamanoPagina,
            TotalRegistros = totalRegistros,
            TotalPaginas = totalPaginas,
            TienePaginaAnterior = paginaActual > 1,
            TienePaginaSiguiente = paginaActual < totalPaginas
        };
    }

    private static string ObtenerUsuarioDesdeContexto(ServerCallContext context)
    {
        // Obtener el HttpContext desde el ServerCallContext
        var httpContext = context.GetHttpContext();
        var user = httpContext.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Usuario no autenticado"));
        }

        try
        {
            var idUsuario = user.ObtenerIdUsuario();
            return idUsuario.ToString();
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, $"No se pudo obtener el ID del usuario: {ex.Message}"));
        }
    }
}
