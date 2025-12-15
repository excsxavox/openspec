using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de totales usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class TotalRepositorio : ITotalRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<TotalRepositorio> _logger;
    private readonly IMapper _mapper;

    public TotalRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<TotalRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<(List<ReporteTotalItemDto> Datos, int TotalRegistros)> ConsultarTotalesAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando totales - Página: {Pagina}, Tamaño: {TamanoPagina}, FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                pagina, tamanoPagina, request.FechaDesde, request.FechaHasta);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Construir consulta con JOINs usando LINQ
            var query = from hechos in context.HechosContratos
                        join cliente in context.DimClientes 
                            on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                        from cli in clienteGroup.DefaultIfEmpty()
                        join ejecutivo in context.DimEjecutivos 
                            on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                        from eje in ejecutivoGroup.DefaultIfEmpty()
                        join agencia in context.DimAgencias 
                            on hechos.IdAgencia equals agencia.IdAgencia into agenciaGroup
                        from age in agenciaGroup.DefaultIfEmpty()
                        join producto in context.DimProductos 
                            on new { hechos.IdProducto, hechos.IdPlanProducto } 
                            equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                            into productoGroup
                        from pro in productoGroup.DefaultIfEmpty()
                        join titular in context.DimTitulares 
                            on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
                        from tit in titularGroup.DefaultIfEmpty()
                        join pagos in context.MetricasPagos 
                            on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
                        from pag in pagosGroup.DefaultIfEmpty()
                        join servicio in context.MetricasServicio 
                            on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
                        from serv in servicioGroup.DefaultIfEmpty()
                        join devolucion in context.MetricasDevolucion 
                            on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
                        from dev in devolucionGroup.DefaultIfEmpty()
                        where hechos.CmpFechaVenta >= fechaDesde && hechos.CmpFechaVenta < fechaHasta.AddDays(1)
                        select new
                        {
                            // Datos Identificación
                            TipoIdentificacion = cli.CmpTipoIdentificacion,
                            Identificacion = cli.CmpIdentificacion,
                            NombresApellidos = cli.CmpNombreCompleto,
                            NumeroCertificado = hechos.CmpNCertificado,
                            Nacionalidad = cli.Pais,
                            
                            // Datos Comerciales
                            Agencia = age.NombreAgencia,
                            CedulaEjecutivo = eje.CmpIdentificacionUsuario,
                            EjecutivoSponsor = eje.CmpNickUsuario,
                            CargoEjecutivo = eje.CmpPerfil,
                            
                            // Métricas Financieras
                            CuotasCobradas = pag.CuotasCobradas ?? 0,
                            CuotasDevueltas = pag.CuotasDevueltas ?? 0,
                            FechaCoberturaDesde = hechos.FechaVigencia,
                            FechaRealPrimerPago = pag.FechaPrimerPago,
                            FechaRealUltimoPago = pag.FechaUltimoPago,
                            
                            // Estados y Fechas
                            Estado = hechos.EstadoDescripcion,
                            Citas = serv.TotalCitas ?? 0,
                            Quejas = serv.TotalQuejas ?? 0,
                            FechaCoberturaHasta = hechos.FechaHasta,
                            FechaCancelacion = hechos.CmpFechaCancelacion,
                            MotivoCancelacion = hechos.MotivoCancelacion,
                            
                            // Información Adicional
                            TipoVenta = hechos.TipoVenta,
                            CedulaTitularPagador = tit.TitularIdentificacion,
                            TitularPagador = tit.TitularNombre,
                            Producto = pro.CmpProducto,
                            PlanProducto = pro.CmpPlanProducto,
                            FechaActivacionPlan = pro.CmpFechaInicioVentas,
                            
                            // Otros
                            FechaDigitalizacion = hechos.FechaDigitalizacion,
                            ValoresDevueltos = dev.ValoresDevueltos,
                            UltimaFechaDevolucion = dev.UltimaFechaDevolucion
                        };

            // Contar total antes de paginación
            var totalRegistros = await query.CountAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(x => x.FechaCoberturaDesde)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            // Mapear a DTO usando AutoMapper
            var datos = resultados.Select(r => new ReporteTotalItemDto(
                TipoIdentificacion: r.TipoIdentificacion,
                Identificacion: r.Identificacion,
                NombresApellidos: r.NombresApellidos,
                NumeroCertificado: r.NumeroCertificado,
                Nacionalidad: r.Nacionalidad,
                Agencia: r.Agencia,
                CedulaEjecutivo: r.CedulaEjecutivo,
                EjecutivoSponsor: r.EjecutivoSponsor,
                CargoEjecutivo: r.CargoEjecutivo,
                CuotasCobradas: r.CuotasCobradas,
                CuotasDevueltas: r.CuotasDevueltas,
                FechaCoberturaDesde: Formato.DateTimeToString(r.FechaCoberturaDesde),
                FechaRealPrimerPago: Formato.DateToString(r.FechaRealPrimerPago),
                FechaRealUltimoPago: Formato.DateToString(r.FechaRealUltimoPago),
                Estado: r.Estado,
                Citas: r.Citas,
                Quejas: r.Quejas,
                FechaCoberturaHasta: Formato.DateToString(r.FechaCoberturaHasta),
                FechaCancelacion: Formato.DateTimeToString(r.FechaCancelacion),
                MotivoCancelacion: r.MotivoCancelacion,
                TipoVenta: r.TipoVenta,
                CedulaTitularPagador: r.CedulaTitularPagador,
                TitularPagador: r.TitularPagador,
                Producto: r.Producto,
                PlanProducto: r.PlanProducto,
                FechaActivacionPlan: Formato.DateToString(r.FechaActivacionPlan),
                FechaDigitalizacion: Formato.DateTimeToString(r.FechaDigitalizacion),
                ValoresDevueltos: r.ValoresDevueltos,
                UltimaFechaDevolucion: Formato.DateToString(r.UltimaFechaDevolucion)
            )).ToList();

            _logger.LogInformation("Consulta completada. Registros encontrados: {Total}", totalRegistros);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar totales: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando totales para exportar - FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                request.FechaDesde, request.FechaHasta);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Construir consulta con JOINs usando LINQ (igual que en ConsultarTotalesAsync pero sin paginación)
            var query = from hechos in context.HechosContratos
                        join cliente in context.DimClientes 
                            on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                        from cli in clienteGroup.DefaultIfEmpty()
                        join ejecutivo in context.DimEjecutivos 
                            on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                        from eje in ejecutivoGroup.DefaultIfEmpty()
                        join agencia in context.DimAgencias 
                            on hechos.IdAgencia equals agencia.IdAgencia into agenciaGroup
                        from age in agenciaGroup.DefaultIfEmpty()
                        join producto in context.DimProductos 
                            on new { hechos.IdProducto, hechos.IdPlanProducto } 
                            equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                            into productoGroup
                        from pro in productoGroup.DefaultIfEmpty()
                        join titular in context.DimTitulares 
                            on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
                        from tit in titularGroup.DefaultIfEmpty()
                        join pagos in context.MetricasPagos 
                            on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
                        from pag in pagosGroup.DefaultIfEmpty()
                        join servicio in context.MetricasServicio 
                            on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
                        from serv in servicioGroup.DefaultIfEmpty()
                        join devolucion in context.MetricasDevolucion 
                            on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
                        from dev in devolucionGroup.DefaultIfEmpty()
                        where hechos.CmpFechaVenta >= fechaDesde && hechos.CmpFechaVenta < fechaHasta.AddDays(1)
                        select new
                        {
                            // Datos Identificación
                            TipoIdentificacion = cli.CmpTipoIdentificacion,
                            Identificacion = cli.CmpIdentificacion,
                            NombresApellidos = cli.CmpNombreCompleto,
                            NumeroCertificado = hechos.CmpNCertificado,
                            Nacionalidad = cli.Pais,
                            
                            // Datos Comerciales
                            Agencia = age.NombreAgencia,
                            CedulaEjecutivo = eje.CmpIdentificacionUsuario,
                            EjecutivoSponsor = eje.CmpNickUsuario,
                            CargoEjecutivo = eje.CmpPerfil,
                            
                            // Métricas Financieras
                            CuotasCobradas = pag.CuotasCobradas ?? 0,
                            CuotasDevueltas = pag.CuotasDevueltas ?? 0,
                            FechaCoberturaDesde = hechos.FechaVigencia,
                            FechaRealPrimerPago = pag.FechaPrimerPago,
                            FechaRealUltimoPago = pag.FechaUltimoPago,
                            
                            // Estados y Fechas
                            Estado = hechos.EstadoDescripcion,
                            Citas = serv.TotalCitas ?? 0,
                            Quejas = serv.TotalQuejas ?? 0,
                            FechaCoberturaHasta = hechos.FechaHasta,
                            FechaCancelacion = hechos.CmpFechaCancelacion,
                            MotivoCancelacion = hechos.MotivoCancelacion,
                            
                            // Información Adicional
                            TipoVenta = hechos.TipoVenta,
                            CedulaTitularPagador = tit.TitularIdentificacion,
                            TitularPagador = tit.TitularNombre,
                            Producto = pro.CmpProducto,
                            PlanProducto = pro.CmpPlanProducto,
                            FechaActivacionPlan = pro.CmpFechaInicioVentas,
                            
                            // Otros
                            FechaDigitalizacion = hechos.FechaDigitalizacion,
                            ValoresDevueltos = dev.ValoresDevueltos,
                            UltimaFechaDevolucion = dev.UltimaFechaDevolucion
                        };

            // Obtener todos los datos (sin paginación para exportación)
            var resultados = await query
                .OrderByDescending(x => x.FechaCoberturaDesde)
                .ToListAsync(cancellationToken);

            // Mapear a DTO
            var datos = resultados.Select(r => new ReporteTotalItemDto(
                TipoIdentificacion: r.TipoIdentificacion,
                Identificacion: r.Identificacion,
                NombresApellidos: r.NombresApellidos,
                NumeroCertificado: r.NumeroCertificado,
                Nacionalidad: r.Nacionalidad,
                Agencia: r.Agencia,
                CedulaEjecutivo: r.CedulaEjecutivo,
                EjecutivoSponsor: r.EjecutivoSponsor,
                CargoEjecutivo: r.CargoEjecutivo,
                CuotasCobradas: r.CuotasCobradas,
                CuotasDevueltas: r.CuotasDevueltas,
                FechaCoberturaDesde: Formato.DateTimeToString(r.FechaCoberturaDesde),
                FechaRealPrimerPago: Formato.DateToString(r.FechaRealPrimerPago),
                FechaRealUltimoPago: Formato.DateToString(r.FechaRealUltimoPago),
                Estado: r.Estado,
                Citas: r.Citas,
                Quejas: r.Quejas,
                FechaCoberturaHasta: Formato.DateToString(r.FechaCoberturaHasta),
                FechaCancelacion: Formato.DateTimeToString(r.FechaCancelacion),
                MotivoCancelacion: r.MotivoCancelacion,
                TipoVenta: r.TipoVenta,
                CedulaTitularPagador: r.CedulaTitularPagador,
                TitularPagador: r.TitularPagador,
                Producto: r.Producto,
                PlanProducto: r.PlanProducto,
                FechaActivacionPlan: Formato.DateToString(r.FechaActivacionPlan),
                FechaDigitalizacion: Formato.DateTimeToString(r.FechaDigitalizacion),
                ValoresDevueltos: r.ValoresDevueltos,
                UltimaFechaDevolucion: Formato.DateToString(r.UltimaFechaDevolucion)
            )).ToList();

            _logger.LogInformation("Consulta para exportar completada. Registros encontrados: {Total}", datos.Count);

            return datos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar totales para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }
}

