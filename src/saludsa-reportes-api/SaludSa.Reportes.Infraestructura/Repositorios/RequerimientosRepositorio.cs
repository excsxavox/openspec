using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de requerimientos usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class RequerimientosRepositorio : IRequerimientosRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y mapper.
    /// </summary>
    public RequerimientosRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados y paginación.
    /// </summary>
    public async Task<(List<ReporteRequerimientosItemDto> Datos, int TotalRegistros)> ConsultarRequerimientosAsync(
        ReporteRequerimientosConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = new FiltrosRequerimientosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Estados = request.Estados,
            TiposSolicitud = request.TiposSolicitud,
            Sponsors = request.Sponsors,
            Usuario = request.Usuario,
            TipoUsuario = request.TipoUsuario,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
        var queryBase = AplicarFiltrosRequerimientos(context, filtros);

        // Materializar requerimientos primero
        var requerimientos = await queryBase
            .OrderByDescending(r => r.FechaNotificacionRequerimiento)
            .ToListAsync(cancellationToken);

        // Deduplicar registros basándose en campos que identifican únicamente un requerimiento
        var requerimientosDeduplicados = requerimientos
            .DistinctBy(r => new
            {
                r.Solicitud,
                r.IdTipoEvento,
                r.FechaNotificacionRequerimiento,
                r.IdSolicitante,
                r.IdEstado,
                r.Observacion
            })
            .ToList();

        var totalRegistros = requerimientosDeduplicados.Count;

        // Aplicar paginación después de deduplicar
        var requerimientosPaginados = requerimientosDeduplicados
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        // Obtener datos adicionales mediante JOINs en memoria
        var resultadosConDatosAdicionales = await ObtenerDatosAdicionalesAsync(
            context, requerimientosPaginados, cancellationToken);

        var datos = MapearAReporteRequerimientosItemDto(resultadosConDatosAdicionales);

        return (datos, totalRegistros);
    }

    /// <summary>
    /// Consulta todas las requerimientos que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteRequerimientosItemDto>> ConsultarRequerimientosParaExportarAsync(
        ReporteRequerimientosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = new FiltrosRequerimientosConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            Estados = request.Estados,
            TiposSolicitud = request.TiposSolicitud,
            Sponsors = request.Sponsors,
            Usuario = request.Usuario,
            TipoUsuario = request.TipoUsuario,
            FiltrosDinamicos = request.FiltrosDinamicos
        };
        var queryBase = AplicarFiltrosRequerimientos(context, filtros);

        // Materializar requerimientos primero
        var requerimientos = await queryBase
            .OrderByDescending(r => r.FechaNotificacionRequerimiento)
            .ToListAsync(cancellationToken);

        // Deduplicar registros basándose en campos que identifican únicamente un requerimiento
        // La tabla no tiene clave primaria, por lo que pueden existir duplicados
        var requerimientosDeduplicados = requerimientos
            .DistinctBy(r => new
            {
                r.Solicitud,
                r.IdTipoEvento,
                r.FechaNotificacionRequerimiento,
                r.IdSolicitante,
                r.IdEstado,
                r.Observacion
            })
            .ToList();

        // Obtener datos adicionales mediante JOINs en memoria
        var resultadosConDatosAdicionales = await ObtenerDatosAdicionalesAsync(
            context, requerimientosDeduplicados, cancellationToken);

        var datos = MapearAReporteRequerimientosItemDto(resultadosConDatosAdicionales);

        return datos;
    }

    /// <summary>
    /// Configuración de filtros para el reporte de requerimientos
    /// </summary>
    private sealed class FiltrosRequerimientosConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string FechaHastaStr { get; set; } = string.Empty;
        public List<string>? Estados { get; set; }
        public List<string>? TiposSolicitud { get; set; }
        public List<string>? Sponsors { get; set; }
        public string? Usuario { get; set; }
        public string? TipoUsuario { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    /// <summary>
    /// Clase de proyección que incluye datos de requerimiento y campos adicionales de los JOINs
    /// </summary>
    private sealed class RequerimientoConDatosAdicionales
    {
        public DetalleRequerimiento Requerimiento { get; set; } = null!;
        public string? NombreTitular { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? NombreEjecutivo { get; set; }
        public string? CargoEjecutivo { get; set; }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de requerimientos.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltrosRequerimientos(
        ReportesDbContext context,
        FiltrosRequerimientosConfig filtros)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(filtros.FechaDesdeStr) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.DetalleRequerimientos.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaRequerimientos(query, fechaDesde, fechaHasta);
        query = AplicarFiltroEstadosRequerimientos(query, filtros.Estados);
        query = AplicarFiltroTiposSolicitudRequerimientos(query, filtros.TiposSolicitud);
        query = AplicarFiltroSponsorsRequerimientos(query, filtros.Sponsors);
        query = AplicarFiltroUsuarioRequerimientos(query, filtros.Usuario, filtros.TipoUsuario);
        query = AplicarFiltrosDinamicosRequerimientos(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Obtiene datos adicionales (titular, producto, plan, ejecutivo) mediante JOINs directos en SQL
    /// Si un cliente tiene múltiples contratos, toma el más reciente (por FECHA_COBERTURA_DESDE)
    /// </summary>
    private async Task<List<RequerimientoConDatosAdicionales>> ObtenerDatosAdicionalesAsync(
        ReportesDbContext context,
        List<DetalleRequerimiento> requerimientos,
        CancellationToken cancellationToken)
    {
        if (requerimientos.Count == 0)
            return new List<RequerimientoConDatosAdicionales>();

        // Obtener IDs únicos de clientes y sponsors
        var idsClientes = requerimientos
            .Where(r => r.IdSolicitante.HasValue && r.IdSponsor.HasValue)
            .Select(r => new { IdCliente = r.IdSolicitante!.Value, IdSponsor = r.IdSponsor!.Value })
            .Distinct()
            .ToList();

        if (idsClientes.Count == 0)
        {
            // Si no hay IDs válidos, retornar solo los requerimientos sin datos adicionales
            return requerimientos.Select(r => new RequerimientoConDatosAdicionales
            {
                Requerimiento = r
            }).ToList();
        }

        // Extraer IDs individuales para que EF Core pueda traducir la consulta
        var idsClienteList = idsClientes.Select(id => id.IdCliente).Distinct().ToList();
        var idsSponsorList = idsClientes.Select(id => id.IdSponsor).Distinct().ToList();

        // Crear un HashSet para búsqueda rápida de pares válidos
        var paresValidos = new HashSet<(int IdCliente, short IdSponsor)>(
            idsClientes.Select(id => (id.IdCliente, id.IdSponsor))
        );

        // Subconsulta para obtener las fechas máximas por grupo (cliente, sponsor)
        var fechasMaximasSubquery = from hc in context.HechosContratos.AsNoTracking()
                                    where hc.IdCliente != null && hc.IdSponsor != null && hc.FechaCoberturaDesde != null
                                    && idsClienteList.Contains(hc.IdCliente.Value)
                                    && idsSponsorList.Contains(hc.IdSponsor.Value)
                                    group hc by new { hc.IdCliente, hc.IdSponsor } into g
                                    select new
                                    {
                                        g.Key.IdCliente,
                                        g.Key.IdSponsor,
                                        FechaMaxima = g.Max(x => x.FechaCoberturaDesde!.Value)
                                    };

        // Obtener contratos que coinciden con las fechas máximas usando subconsulta anidada
        // Esto permite que EF Core traduzca todo a SQL sin necesidad de materializar primero
        var contratosMasRecientes = await (
            from hc in context.HechosContratos.AsNoTracking()
            where hc.IdCliente != null && hc.IdSponsor != null && hc.FechaCoberturaDesde != null
            && idsClienteList.Contains(hc.IdCliente.Value)
            && idsSponsorList.Contains(hc.IdSponsor.Value)
            && fechasMaximasSubquery.Any(fm => 
                fm.IdCliente == hc.IdCliente && 
                fm.IdSponsor == hc.IdSponsor && 
                fm.FechaMaxima == hc.FechaCoberturaDesde.Value)
            select hc
        ).ToListAsync(cancellationToken);

        // Filtrar en memoria los que coinciden con los pares válidos (por si acaso)
        contratosMasRecientes = contratosMasRecientes
            .Where(hc => paresValidos.Contains((hc.IdCliente!.Value, hc.IdSponsor!.Value)))
            .GroupBy(hc => new { hc.IdCliente, hc.IdSponsor })
            .Select(g => g.OrderByDescending(x => x.FechaCoberturaDesde!.Value).First())
            .ToList();

        // Obtener IDs de vendedores únicos
        var idsVendedores = contratosMasRecientes
            .Where(hc => hc.IdVendedor.HasValue)
            .Select(hc => hc.IdVendedor!.Value)
            .Distinct()
            .ToList();

        // Obtener información de ejecutivos mediante JOIN directo
        var ejecutivosDict = new Dictionary<short, DimEjecutivo>();
        if (idsVendedores.Count > 0)
        {
            var ejecutivos = await (
                from ej in context.DimEjecutivos.AsNoTracking()
                where ej.IdVendedor != null && idsVendedores.Contains(ej.IdVendedor.Value)
                select ej
            ).ToListAsync(cancellationToken);

            foreach (var ej in ejecutivos)
            {
                if (ej.IdVendedor.HasValue)
                    ejecutivosDict[ej.IdVendedor.Value] = ej;
            }
        }

        // Crear diccionario de contratos por cliente y sponsor
        var contratosPorCliente = contratosMasRecientes
            .GroupBy(hc => new { IdCliente = hc.IdCliente!.Value, IdSponsor = hc.IdSponsor!.Value })
            .ToDictionary(
                g => new { IdCliente = g.Key.IdCliente, IdSponsor = g.Key.IdSponsor },
                g => g.First() // Tomar el primero si hay múltiples con la misma fecha máxima
            );

        // Construir resultados con datos adicionales
        return requerimientos.Select(req =>
        {
            var contrato = req.IdSolicitante.HasValue && req.IdSponsor.HasValue
                ? contratosPorCliente.GetValueOrDefault(
                    new { IdCliente = req.IdSolicitante.Value, IdSponsor = req.IdSponsor.Value })
                : null;

            DimEjecutivo? ejecutivo = null;
            if (contrato?.IdVendedor.HasValue == true)
            {
                ejecutivosDict.TryGetValue(contrato.IdVendedor.Value, out ejecutivo);
            }

            return new RequerimientoConDatosAdicionales
            {
                Requerimiento = req,
                NombreTitular = contrato?.NombreTitular,
                Producto = contrato?.Producto,
                Plan = contrato?.Plan,
                NombreEjecutivo = contrato?.NombreVendedor,
                CargoEjecutivo = ejecutivo?.CargoEjecutivo
            };
        }).ToList();
    }

    /// <summary>
    /// [DIAGNÓSTICO] Prueba cada tabla/columna del flujo para aislar el error "String to Int16".
    /// </summary>
    public async Task<object> EjecutarDiagnosticoCastAsync(CancellationToken cancellationToken = default)
    {
        var resultados = new List<object>();
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // 1) DetalleRequerimientos - columnas short
        try
        {
            _ = await context.DetalleRequerimientos.AsNoTracking()
                .Select(r => r.IdGestorSolicitud).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "DetalleRequerimientos", Columna = "IdGestorSolicitud", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "DetalleRequerimientos", Columna = "IdGestorSolicitud", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.DetalleRequerimientos.AsNoTracking()
                .Select(r => r.IdSponsor).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "DetalleRequerimientos", Columna = "IdSponsor", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "DetalleRequerimientos", Columna = "IdSponsor", Estado = "ERROR", Mensaje = ex.Message });
        }

        // 2) HechosContratos - columnas short
        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdVendedor).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdVendedor", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdVendedor", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdSponsor).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdSponsor", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdSponsor", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdPrimerPago).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdPrimerPago (ID_PRIMER_PAGO)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdPrimerPago (ID_PRIMER_PAGO)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdSucursal).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdSucursal (ID_SUCURSAL)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdSucursal (ID_SUCURSAL)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.NacionalidadTitular).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "NacionalidadTitular (NACIONALIDAD_TITULAR)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "NacionalidadTitular (NACIONALIDAD_TITULAR)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdFormaPago).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdFormaPago (ID_FORMA_PAGO)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdFormaPago (ID_FORMA_PAGO)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdTipoCuenta).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdTipoCuenta (ID_TIPO_CUENTA)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdTipoCuenta (ID_TIPO_CUENTA)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.EstadoDigitalizacion).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "EstadoDigitalizacion (ESTADO_DIGITALIZACION)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "EstadoDigitalizacion (ESTADO_DIGITALIZACION)", Estado = "ERROR", Mensaje = ex.Message });
        }

        try
        {
            _ = await context.HechosContratos.AsNoTracking()
                .Select(h => h.IdGrupoProducto).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdGrupoProducto (ID_GRUPO_PRODUCTO)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "IdGrupoProducto (ID_GRUPO_PRODUCTO)", Estado = "ERROR", Mensaje = ex.Message });
        }

        // HechosContratos - entidad completa
        try
        {
            _ = await context.HechosContratos.AsNoTracking().Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "HechosContratos", Columna = "(entidad completa)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "HechosContratos", Columna = "(entidad completa)", Estado = "ERROR", Mensaje = ex.Message });
        }

        // 4) DimEjecutivos - IdVendedor
        try
        {
            _ = await context.DimEjecutivos.AsNoTracking()
                .Select(e => e.IdVendedor).Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "DimEjecutivos", Columna = "IdVendedor", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "DimEjecutivos", Columna = "IdVendedor", Estado = "ERROR", Mensaje = ex.Message });
        }

        // 5) DimEjecutivos - entidad completa
        try
        {
            _ = await context.DimEjecutivos.AsNoTracking().Take(10).ToListAsync(cancellationToken);
            resultados.Add(new { Tabla = "DimEjecutivos", Columna = "(entidad completa)", Estado = "OK" });
        }
        catch (Exception ex)
        {
            resultados.Add(new { Tabla = "DimEjecutivos", Columna = "(entidad completa)", Estado = "ERROR", Mensaje = ex.Message });
        }

        var hayErrores = resultados.Exists(r =>
        {
            var t = r.GetType();
            var prop = t.GetProperty("Estado");
            return prop?.GetValue(r)?.ToString() == "ERROR";
        });
        return new
        {
            Diagnostico = "Requerimientos - aislamiento de columna String->Int16",
            Resultados = resultados,
            Resumen = hayErrores ? "Se encontraron errores. Revisar la columna indicada." : "Todas las pruebas OK."
        };
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FechaNotificacionRequerimiento entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroFechaRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        if (fechaDesde.HasValue)
        {
            return query.Where(r => r.FechaNotificacionRequerimiento != null && r.FechaNotificacionRequerimiento >= fechaDesde.Value && r.FechaNotificacionRequerimiento < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(r => r.FechaNotificacionRequerimiento != null && r.FechaNotificacionRequerimiento < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por estados (IDs); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroEstadosRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? estados)
    {
        if (estados == null || estados.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(estados);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdEstado != null && idsValidos.Contains(r.IdEstado.Value));
    }

    /// <summary>
    /// Filtra por tipos de solicitud (IDs); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroTiposSolicitudRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? tiposSolicitud)
    {
        if (tiposSolicitud == null || tiposSolicitud.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(tiposSolicitud);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdTipoEvento != null && idsValidos.Contains(r.IdTipoEvento.Value));
    }

    /// <summary>
    /// Filtra por sponsors; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroSponsorsRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;
        
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
            
        return query.Where(r => r.IdSponsor != null && idsValidos.Contains(r.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por usuario (nombre o identificación del solicitante).
    /// Si TipoUsuario es "nombre", filtra por NOMBRE_SOLICITANTE.
    /// Si TipoUsuario es "identificacion", filtra por IDENTIFICACION_SOLICITANTE.
    /// Si TipoUsuario es null o vacío, intenta detectar automáticamente:
    /// - Si el valor es numérico → identificación
    /// - Si no → nombre
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltroUsuarioRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        string? usuario,
        string? tipoUsuario)
    {
        if (string.IsNullOrWhiteSpace(usuario))
            return query;

        var usuarioNormalizado = usuario.Trim();
        var tipoUsuarioNormalizado = tipoUsuario?.Trim().ToLowerInvariant();

        // Determinar si filtrar por nombre o identificación
        bool filtrarPorNombre;
        bool filtrarPorIdentificacion;

        if (string.IsNullOrWhiteSpace(tipoUsuarioNormalizado))
        {
            // Detección automática: si es numérico → identificación, si no → nombre
            filtrarPorIdentificacion = usuarioNormalizado.All(char.IsDigit);
            filtrarPorNombre = !filtrarPorIdentificacion;
        }
        else
        {
            // Tipo explícito
            filtrarPorNombre = tipoUsuarioNormalizado == "nombre";
            filtrarPorIdentificacion = tipoUsuarioNormalizado == "identificacion" || tipoUsuarioNormalizado == "identificación";
        }

        if (filtrarPorNombre)
        {
            return query.Where(r => r.NombreSolicitante != null && 
                r.NombreSolicitante.Contains(usuarioNormalizado));
        }
        else if (filtrarPorIdentificacion)
        {
            return query.Where(r => r.IdentificacionSolicitante != null && 
                r.IdentificacionSolicitante.Contains(usuarioNormalizado));
        }

        return query;
    }

    /// <summary>
    /// Parsea una lista de strings a short; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON (patrón LIKE por cada clave del diccionario).
    /// </summary>
    private static IQueryable<DetalleRequerimiento> AplicarFiltrosDinamicosRequerimientos(
        IQueryable<DetalleRequerimiento> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(r => r.IdJson != null && EF.Functions.Like(r.IdJson, pattern));
            }
        }

        return query;
    }

    /// <summary>
    /// Mapea los resultados con datos adicionales al DTO del reporte
    /// </summary>
    private List<ReporteRequerimientosItemDto> MapearAReporteRequerimientosItemDto(
        List<RequerimientoConDatosAdicionales> resultados)
    {
        return resultados.Select(r =>
        {
            var dtoBase = _mapper.Map<ReporteRequerimientosItemDto>(r.Requerimiento);
            
            // Crear nuevo DTO con los campos adicionales
            return new ReporteRequerimientosItemDto(
                Solicitud: dtoBase.Solicitud,
                TipoSolicitud: dtoBase.TipoSolicitud,
                Estado: dtoBase.Estado,
                IdEstado: dtoBase.IdEstado,
                IdTipoEvento: dtoBase.IdTipoEvento,
                IdSolicitante: dtoBase.IdSolicitante,
                IdentificacionSolicitante: dtoBase.IdentificacionSolicitante,
                NombreSolicitante: dtoBase.NombreSolicitante,
                TelefonoSolicitante: dtoBase.TelefonoSolicitante,
                RelacionTitular: dtoBase.RelacionTitular,
                IdSponsor: dtoBase.IdSponsor,
                Sponsor: dtoBase.Sponsor,
                FechaNotificacionRequerimiento: dtoBase.FechaNotificacionRequerimiento,
                IdGestorSolicitud: dtoBase.IdGestorSolicitud,
                GestorSolicitud: dtoBase.GestorSolicitud,
                Observacion: dtoBase.Observacion,
                ObservacionFechaUsuario: dtoBase.ObservacionFechaUsuario,
                NombreTitular: r.NombreTitular,
                Producto: r.Producto,
                Plan: r.Plan,
                NombreEjecutivo: r.NombreEjecutivo,
                CargoEjecutivo: r.CargoEjecutivo
            );
        }).ToList();
    }
}
