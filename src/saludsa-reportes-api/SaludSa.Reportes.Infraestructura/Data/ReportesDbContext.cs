using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Data;

/// <summary>
/// DbContext para consultas a Microsoft Fabric usando Entity Framework Core
/// </summary>
public class ReportesDbContext : DbContext
{
    // Entidades para Reporte de Ventas
    public DbSet<DetalleVenta> DetalleVentas { get; set; }
    public DbSet<MetricaVentaEjecutivo> MetricasVentasEjecutivo { get; set; }

    // Entidades para Reporte de Cancelaciones
    public DbSet<HechoCancelacion> HechosCancelaciones { get; set; }
    public DbSet<CancelacionAutomatica> CancelacionesAutomaticas { get; set; }
    public DbSet<CancelacionRetenida> CancelacionesRetenidas { get; set; }

    // Entidades para Reporte Total
    public DbSet<HechoContrato> HechosContratos { get; set; }
    public DbSet<HechoContratoPago> HechosContratosPagos { get; set; }
    public DbSet<DimCliente> DimClientes { get; set; }
    public DbSet<DimEjecutivo> DimEjecutivos { get; set; }
    public DbSet<DimAgencia> DimAgencias { get; set; }
    public DbSet<DimProducto> DimProductos { get; set; }
    public DbSet<DimTitular> DimTitulares { get; set; }
    public DbSet<MetricaPago> MetricasPagos { get; set; }
    public DbSet<MetricaServicio> MetricasServicio { get; set; }
    public DbSet<MetricaDevolucion> MetricasDevolucion { get; set; }

    // Entidades para Reporte de Cuotas Cobradas
    public DbSet<CuotaCobrada> CuotasCobradas { get; set; }

    // Entidades para Reporte de Movimiento de Agencias
    public DbSet<MovimientoAgencia> MovimientosAgencias { get; set; }

    // Entidades para Reporte de Alertas - Reventas
    public DbSet<AlertaVentaRepetida> AlertasVentasRepetidas { get; set; }

    // Entidades para Reporte de Alertas - Cancelaciones Cuota 01
    public DbSet<AlertaCancelacionCuota01> AlertasCancelacionesCuota01 { get; set; }

    // Entidades para Reporte de Alertas - Cancelaciones Asesor
    public DbSet<AlertaCancelacionAsesor> AlertasCancelacionesAsesor { get; set; }

    // Entidades para Reporte de Alertas - Devoluciones
    public DbSet<AlertaDevolucion> AlertasDevoluciones { get; set; }

    // Entidad para tabla cross-database sl_asb_cliente_plan_producto (LAKEHOUSE_NEXSA)
    public DbSet<ClientePlanProducto> ClientesPlanProducto { get; set; }

    // Entidades LAKEHOUSE_NEXSA para reporte de cancelaciones por vendedor
    public DbSet<PlanDetalle> PlanesDetalle { get; set; }
    public DbSet<PlanProducto> PlanesProducto { get; set; }
    public DbSet<Producto> Productos { get; set; }
    public DbSet<GrupoProducto> GruposProducto { get; set; }
    public DbSet<Empresa> Empresas { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<ZonaSucursal> ZonasSucursal { get; set; }
    public DbSet<ZonificacionJson> ZonificacionesJson { get; set; }

    // Entidades para Reporte de Siniestros
    public DbSet<DetalleSiniestro> DetalleSiniestros { get; set; }

    // Entidades para Reporte de Digitalización
    public DbSet<DetalleDigitalizacion> DetalleDigitalizaciones { get; set; }

    // Entidades para Reporte de Requerimientos
    public DbSet<DetalleRequerimiento> DetalleRequerimientos { get; set; }

    // Entidades para detalle de pagos (sl_rp_detalle_pagos)
    public DbSet<DetallePago> DetallePagos { get; set; }

    /// <summary>Tabla sl_rp_liquidacion_detalle_pago_producto (totales del reporte detalle de pagos).</summary>
    public DbSet<LiquidacionDetallePagoProducto> LiquidacionDetallePagoProducto { get; set; }

    /// <summary>Tabla sl_rp_detalle_pagos_por_producto (reporte Detalle de Pagos Grupales).</summary>
    public DbSet<DetallePagosPorProducto> DetallePagosPorProducto { get; set; }

    // Resultado del query de Liquidación Resumen (keyless, solo FromSqlRaw)
    public DbSet<LiquidacionResumenRow> LiquidacionResumen { get; set; }

    // Resultado del query de Liquidación Mensual por Producto (keyless, solo FromSqlRaw)
    public DbSet<LiquidacionMensualProductoRow> LiquidacionMensualProducto { get; set; }

    // Resultado del query de Liquidación Distribución de Primas (keyless, para resultados de GroupBy)
    public DbSet<LiquidacionDistribucionPrimasRow> LiquidacionDistribucionPrimas { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_distribucion_primas (consulta vía LINQ/EF)
    public DbSet<LiquidacionDistribucionPrima> LiquidacionDistribucionPrimasBase { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_totales_cabecera (consulta vía LINQ/EF con GroupBy)
    public DbSet<LiquidacionTotalesCabecera> LiquidacionTotalesCabecera { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_totales_prima (consulta vía LINQ/EF con GroupBy)
    public DbSet<LiquidacionTotalesPrima> LiquidacionTotalesPrima { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose (consulta vía LINQ/EF con GroupBy)
    public DbSet<LiquidacionPagosMensualesPrimerPagoDesglose> LiquidacionPagosMensualesPrimerPagoDesglose { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose (consulta vía LINQ/EF con GroupBy; PRIMER_PAGO = 0)
    public DbSet<LiquidacionPagosMensualesSegundoPagoDesglose> LiquidacionPagosMensualesSegundoPagoDesglose { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_cobros_no_realizados_desgloce (cobros no realizados; periodo = mes con fin min(último día, hoy))
    public DbSet<LiquidacionCobrosNoRealizadosDesgloce> LiquidacionCobrosNoRealizadosDesgloce { get; set; }

    // Entidad para la tabla sl_rp_liquidacion_cabecera_sub_detalle_diario (cabecera sub detalle diario; filtro por FECHA_VIGENCIA)
    public DbSet<LiquidacionCabeceraSubDetalleDiario> LiquidacionCabeceraSubDetalleDiario { get; set; }

    // Resultado del reporte componentes de tarifa y primas (solo FromSqlRaw)
    public DbSet<TarifaPlanProductoComponentesPrimasRow> TarifaPlanProductoComponentesPrimasResultado { get; set; }

    // Claves de agrupación del mismo reporte (exportación por lotes; solo FromSqlRaw)
    public DbSet<TarifaPlanProductoComponentesPrimasClaveRow> TarifaPlanProductoComponentesPrimasClavesExportacion { get; set; }

    // Resultado agregado cobros no realizados desglose (solo FromSqlRaw)
    public DbSet<LiquidacionCobrosNoRealizadosDesgloseAgregadoRow> LiquidacionCobrosNoRealizadosDesgloseAgregado { get; set; }

    private const string ColumnaIdJson = "ID_JSON";
    private const string ColumnaDescripcionJson = "DESCRIPCION_JSON";
    private const string ColumnaCuotasCobradas = "CUOTAS_COBRADAS";
    private const string ColumnaIdSponsor = "ID_SPONSOR";
    private const string ColumnaIdSucursal = "ID_SUCURSAL";
    private const string ColumnaIdProducto = "ID_PRODUCTO";
    private const string ColumnaIdPlanProducto = "ID_PLAN_PRODUCTO";
    private const string ColumnaIdGrupoProducto = "ID_GRUPO_PRODUCTO";
    private const string ColumnaNumCitas = "NUM_CITAS";
    private const string TipoNvarcharMax = "nvarchar(max)";
    private const string TipoBigint = "bigint";
    private const string TipoSmallint = "smallint";
    private const string TipoInt = "int";
    private const string TipoDatetime2 = "datetime2";
    private const string TipoDate = "date";
    private const string ColumnaFechaCarga = "FECHA_CARGA";
    private const string ColumnaIdPlan = "ID_PLAN";
    private const string ColumnaIdEmpresa = "ID_EMPRESA";
    private const string ColumnaIdPlanDetalle = "ID_PLAN_DETALLE";
    /// <summary>
    /// Nombre de la columna de fecha de digitalización en sl_rp_digitalizacion (FECHA_FIGITALIZACION en el esquema real).
    /// </summary>
    private const string ColumnaFechaDigitalizacion = "FECHA_DIGITALIZACION";

    /// <summary>
    /// Nombre de la propiedad shadow usada como clave cuando el DbContext está en modo InMemory para entidades keyless.
    /// </summary>
    private const string ClaveShadowParaInMemory = "_testKey";

    // Nombre de la tabla de siniestros
    private const string NombreTablaDetalleSiniestros = "sl_rp_siniestros_2";

    /// <summary>
    /// Conversor para columnas que Fabric devuelve como string (ej. ESTADO_DIGITALIZACION).
    /// Si el valor es numérico se parsea a short; si no, se retorna null.
    /// </summary>
    private static readonly ValueConverter<short?, string?> ConversorShortDesdeString = new(
        v => v.HasValue ? v.Value.ToString() : null,
        v => StringAShortNullable(v));

    private static short? StringAShortNullable(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        return short.TryParse(v, out var val) ? (short?)val : null;
    }

    /// <summary>
    /// Conversor para fechas que en Fabric/Synapse pueden materializarse como cadena (evita cast String → DateTime al leer).
    /// </summary>
    private static readonly ValueConverter<DateTime?, string?> ConversorDateTimeNullableDesdeString = new(
        v => FabricDateTimeConversionHelper.DateTimeNullableAString(v),
        v => FabricDateTimeConversionHelper.StringADateTimeNullable(v));

    /// <summary>
    /// Igual que <see cref="ConversorDateTimeNullableDesdeString"/> al leer; al escribir/parameterizar usa solo <c>yyyy-MM-dd</c>
    /// en <see cref="LiquidacionDetallePagoProducto.CmpFechaPagada"/> (reporte Detalle de Pagos).
    /// </summary>
    private static readonly ValueConverter<DateTime?, string?> ConversorCmpFechaPagadaDetallePagosFabric = new(
        v => FabricDateTimeConversionHelper.DateTimeNullableACadenaSoloFechaCalendario(v),
        v => FabricDateTimeConversionHelper.StringADateTimeNullable(v));

    /// <summary>
    /// Conversor para columnas que en el modelo son <see cref="short"/> pero Fabric/SQL materializan como <see cref="int"/> (evita cast Int32 → Int16).
    /// </summary>
    private static readonly ValueConverter<short?, int?> ConversorShortNullableDesdeInt = new(
        v => v.HasValue ? (int)v.Value : null,
        v => IntNullableAShortNullable(v));

    private static short? IntNullableAShortNullable(int? v)
    {
        if (!v.HasValue)
            return null;
        var i = v.Value;
        if (i < short.MinValue || i > short.MaxValue)
            return null;
        return (short)i;
    }

    public ReportesDbContext(DbContextOptions<ReportesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureVentasYCancelaciones(modelBuilder);
        ConfigureReporteTotal(modelBuilder);
        ConfigureCuotasCobradas(modelBuilder);
        ConfigureMovimientoYAlertas(modelBuilder);
        ConfigureSiniestrosDigitalizacionYRequerimientos(modelBuilder);
        ConfigureLiquidacionesYPagos(modelBuilder);
    }

    private static void ConfigureVentasYCancelaciones(ModelBuilder modelBuilder)
    {
        // Configurar la entidad DetalleVenta (Reporte de Ventas)
        modelBuilder.Entity<DetalleVenta>(entity =>
        {
            entity.ToTable("sl_rp_detalle_ventas");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            entity.Property(e => e.FechaPrimerPago)
                .HasColumnName("FECHA_PRIMER_PAGO")
                .HasColumnType(TipoDate);

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad HechoCancelacion (Reporte de Cancelaciones - tabla antigua)
        modelBuilder.Entity<HechoCancelacion>(entity =>
        {
            entity.ToTable("sl_rp_hechos_cancelaciones");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas (reporte LINQ)
        modelBuilder.Entity<CancelacionAutomatica>(entity =>
        {
            entity.ToTable("sl_rp_cancelaciones_automaticas");
            entity.HasNoKey();

            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<CancelacionRetenida>(entity =>
        {
            entity.ToTable("sl_rp_cancelaciones_retenidas");
            entity.HasNoKey();

            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });
    }

    private void ConfigureReporteTotal(ModelBuilder modelBuilder)
    {
        // Configurar entidades para Reporte Total (todas sin clave primaria)
        modelBuilder.Entity<HechoContrato>(entity =>
        {
            entity.ToTable("sl_rp_hechos_contratos");
            entity.HasNoKey();

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // NACIONALIDAD_TITULAR: texto en Fabric (nombre o código); se mapea tal cual para reportes/Excel.
            entity.Property(e => e.NacionalidadTitular)
                .HasColumnName("NACIONALIDAD_TITULAR")
                .HasColumnType("nvarchar(100)");
            entity.Property(e => e.EstadoDigitalizacion)
                .HasColumnName("ESTADO_DIGITALIZACION")
                .HasColumnType("nvarchar(100)")
                .HasConversion(ConversorShortDesdeString);
        });

        modelBuilder.Entity<HechoContratoPago>(entity =>
        {
            entity.ToTable("sl_rp_hechos_contratos_pagos");
            entity.HasNoKey();
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
            entity.Property(e => e.NacionalidadTitular)
                .HasColumnName("NACIONALIDAD_TITULAR")
                .HasColumnType("nvarchar(8000)");
        });

        modelBuilder.Entity<DimCliente>(entity =>
        {
            entity.ToTable("sl_rp_dim_clientes");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }
        });

        modelBuilder.Entity<DimEjecutivo>(entity =>
        {
            entity.ToTable("sl_rp_dim_ejecutivos");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }
        });

        modelBuilder.Entity<DimAgencia>(entity =>
        {
            entity.ToTable("sl_rp_dim_agencias");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }
        });

        modelBuilder.Entity<DimProducto>(entity =>
        {
            entity.ToTable("sl_rp_dim_producto");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }
        });

        modelBuilder.Entity<DimTitular>(entity =>
        {
            entity.ToTable("sl_rp_dim_titulares");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }
        });

        modelBuilder.Entity<MetricaPago>(entity =>
        {
            entity.ToTable("sl_rp_metricas_pagos");
            entity.HasNoKey();
        });

        modelBuilder.Entity<MetricaServicio>(entity =>
        {
            entity.ToTable("sl_rp_metricas_servicio");
            entity.HasNoKey();
        });

        modelBuilder.Entity<MetricaDevolucion>(entity =>
        {
            entity.ToTable("sl_rp_metricas_devolucion");
            entity.HasNoKey();
        });
    }

    private void ConfigureCuotasCobradas(ModelBuilder modelBuilder)
    {
        // Configurar la entidad CuotaCobrada (Reporte de Cuotas Cobradas)
        modelBuilder.Entity<CuotaCobrada>(entity =>
        {
            entity.ToTable("sl_rp_cuotas_cobradas");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey();
            }

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_SUCURSAL como smallint
            entity.Property(e => e.IdSucursal)
                .HasColumnName(ColumnaIdSucursal)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna NUM_CITAS como bigint
            entity.Property(e => e.NumCitas)
                .HasColumnName(ColumnaNumCitas)
                .HasColumnType(TipoBigint);

            // Configuración explícita del tipo de columna CUOTAS_COBRADAS como bigint
            entity.Property(e => e.CuotasCobradas)
                .HasColumnName(ColumnaCuotasCobradas)
                .HasColumnType(TipoBigint);

            // Configuración explícita del tipo de columna ID_PRODUCTO como int
            entity.Property(e => e.IdProducto)
                .HasColumnName(ColumnaIdProducto)
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_PLAN_PRODUCTO como int
            entity.Property(e => e.IdPlanProducto)
                .HasColumnName(ColumnaIdPlanProducto)
                .HasColumnType(TipoInt);

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna FECHA_CARGA como datetime2
            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);

            // Configuración explícita de los campos date
            entity.Property(e => e.FechaCoberturaDesde)
                .HasColumnName("FECHA_COBERTURA_DESDE")
                .HasColumnType(TipoDate);

            entity.Property(e => e.FechaCoberturaHasta)
                .HasColumnName("FECHA_COBERTURA_HASTA")
                .HasColumnType(TipoDate);

            entity.Property(e => e.FechaPrimerPago)
                .HasColumnName("FECHA_PRIMER_PAGO")
                .HasColumnType(TipoDate);

            entity.Property(e => e.FechaUltimoPago)
                .HasColumnName("FECHA_ULTIMO_PAGO")
                .HasColumnType(TipoDate);

            // Configuración explícita de campos de texto para asegurar que se lean correctamente
            entity.Property(e => e.Sponsor)
                .HasColumnName("SPONSOR");

            entity.Property(e => e.Sucursal)
                .HasColumnName("SUCURSAL");

            entity.Property(e => e.IdentificacionTitular)
                .HasColumnName("IDENTIFICACION_TITULAR");

            entity.Property(e => e.NombreTitular)
                .HasColumnName("NOMBRE_TITULAR");

            entity.Property(e => e.IdentificacionVendedor)
                .HasColumnName("IDENTIFICACION_VENDEDOR");

            entity.Property(e => e.NombreVendedor)
                .HasColumnName("NOMBRE_VENDEDOR");

            entity.Property(e => e.MotivoCancelacion)
                .HasColumnName("MOTIVO_CANCELACION");

            entity.Property(e => e.IdentificacionContratante)
                .HasColumnName("IDENTIFICACION_CONTRATANTE");

            entity.Property(e => e.NombreContratante)
                .HasColumnName("NOMBRE_CONTRATANTE");

            entity.Property(e => e.CmpProducto)
                .HasColumnName("CMP_PRODUCTO");

            entity.Property(e => e.Plan)
                .HasColumnName("PLAN");

            entity.Property(e => e.CmpNombreGrupoProducto)
                .HasColumnName("CMP_NOMBRE_GRUPO_PRODUCTO");

            entity.Property(e => e.FechaVigencia)
                .HasColumnName("FECHA_VIGENCIA")
                .HasColumnType(TipoDate);
        });
    }

    private void ConfigureMovimientoYAlertas(ModelBuilder modelBuilder)
    {
        // Configurar la entidad MetricaVentaEjecutivo (vista/tabla pre-agregada)
        modelBuilder.Entity<MetricaVentaEjecutivo>(entity =>
        {
            entity.ToTable("sl_rp_metricas_ventas_ejecutivo");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey(); // La tabla/vista no tiene clave primaria definida
            }

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad MovimientoAgencia (Reporte de Movimiento de Agencias)
        modelBuilder.Entity<MovimientoAgencia>(entity =>
        {
            entity.ToTable("sl_rp_movimiento_agencias");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey(); // La tabla no tiene clave primaria definida
            }

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad AlertaVentaRepetida (Reporte de Alertas - Reventas)
        modelBuilder.Entity<AlertaVentaRepetida>(entity =>
        {
            entity.ToTable("sl_rp_alertas_ventas_repetidas");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_PLAN como int
            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna CUOTAS_COBRADAS como bigint
            entity.Property(e => e.CuotasCobradas)
                .HasColumnName(ColumnaCuotasCobradas)
                .HasColumnType(TipoBigint);

            // Configuración explícita del tipo de columna FECHA_VENTA como date
            entity.Property(e => e.FechaVenta)
                .HasColumnName("FECHA_VENTA")
                .HasColumnType(TipoDate);

            // Configuración explícita del tipo de columna FECHA_CANCELACION como datetime2
            entity.Property(e => e.FechaCancelacion)
                .HasColumnName("FECHA_CANCELACION")
                .HasColumnType(TipoDatetime2);

            // Configuración explícita del tipo de columna FECHA_CARGA como datetime2
            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);
        });

        // Configurar la entidad AlertaCancelacionCuota01 (Reporte de Alertas - Cancelaciones Cuota 01)
        modelBuilder.Entity<AlertaCancelacionCuota01>(entity =>
        {
            entity.ToTable("sl_rp_alertas_cancelaciones_cuotas");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_PLAN como int
            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_SUCURSAL como smallint
            entity.Property(e => e.IdSucursal)
                .HasColumnName(ColumnaIdSucursal)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna CUOTAS_COBRADAS como bigint
            entity.Property(e => e.CuotasCobradas)
                .HasColumnName(ColumnaCuotasCobradas)
                .HasColumnType(TipoBigint);

            // Configuración explícita del tipo de columna FECHA_VENTA como date
            entity.Property(e => e.FechaVenta)
                .HasColumnName("FECHA_VENTA")
                .HasColumnType(TipoDate);

            // Configuración explícita del tipo de columna FECHA_CANCELACION como date
            entity.Property(e => e.FechaCancelacion)
                .HasColumnName("FECHA_CANCELACION")
                .HasColumnType(TipoDate);

            // Configuración explícita del tipo de columna FECHA_CARGA como datetime2
            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);
        });

        // Configurar la entidad AlertaCancelacionAsesor (Reporte de Alertas - Cancelaciones Asesor, datos a nivel fila)
        modelBuilder.Entity<AlertaCancelacionAsesor>(entity =>
        {
            entity.ToTable("sl_rp_alertas_cancelaciones_asesor");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdVendedor)
                .HasColumnName("ID_VENDEDOR")
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdSucursal)
                .HasColumnName(ColumnaIdSucursal)
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.FechaVigencia)
                .HasColumnName("FECHA_VIGENCIA")
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.CategoriaCancelacion)
                .HasColumnName("CATEGORIA_CANCELACION")
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.IdClientePlanProducto)
                .HasColumnName("ID_CLIENTE_PLAN_PRODUCTO")
                .HasColumnType(TipoInt);
        });

        // Configurar la entidad AlertaDevolucion (Reporte de Alertas - Devoluciones)
        modelBuilder.Entity<AlertaDevolucion>(entity =>
        {
            entity.ToTable("sl_rp_alertas_devoluciones");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_TITULAR como int
            entity.Property(e => e.IdTitular)
                .HasColumnName("ID_TITULAR")
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna VALORES_DEVUELTOS como decimal
            entity.Property(e => e.ValoresDevueltos)
                .HasColumnName("VALORES_DEVUELTOS")
                .HasColumnType("decimal(18,2)");

            // Configuración explícita del tipo de columna FECHA_CANCELACION como datetime2
            entity.Property(e => e.FechaCancelacion)
                .HasColumnName("FECHA_CANCELACION")
                .HasColumnType(TipoDatetime2);

            // Configuración explícita del tipo de columna ID_VENDEDOR como smallint
            entity.Property(e => e.IdVendedor)
                .HasColumnName("ID_VENDEDOR")
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_SUCURSAL como smallint
            entity.Property(e => e.IdSucursal)
                .HasColumnName(ColumnaIdSucursal)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_PLAN como int
            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_CLIENTE_PLAN_PRODUCTO como int
            entity.Property(e => e.IdClientePlanProducto)
                .HasColumnName("ID_CLIENTE_PLAN_PRODUCTO")
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna FECHA_CARGA como datetime2
            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);
        });

        // Configurar la entidad ClientePlanProducto (tabla cross-database en LAKEHOUSE_NEXSA)
        modelBuilder.Entity<ClientePlanProducto>(entity =>
        {
            entity.ToTable("sl_asb_cliente_plan_producto", "dbo");
            entity.HasNoKey();
        });

        ConfigureEntidadesLakehouseCancelacionesVendedor(modelBuilder);
    }

    /// <summary>
    /// Configura las entidades LAKEHOUSE_NEXSA para el reporte de cancelaciones por vendedor.
    /// </summary>
    private static void ConfigureEntidadesLakehouseCancelacionesVendedor(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlanDetalle>(entity =>
        {
            entity.ToTable("sl_asb_plan_detalle", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdPlanDetalle).HasColumnName(ColumnaIdPlanDetalle).HasColumnType(TipoInt);
            entity.Property(e => e.IdPlanProducto).HasColumnName(ColumnaIdPlanProducto).HasColumnType(TipoInt);
        });

        modelBuilder.Entity<PlanProducto>(entity =>
        {
            entity.ToTable("sl_asb_plan_producto", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdPlanProducto).HasColumnName(ColumnaIdPlanProducto).HasColumnType(TipoInt);
            entity.Property(e => e.IdProducto).HasColumnName(ColumnaIdProducto).HasColumnType(TipoInt);
            entity.Property(e => e.CmpPlanProducto).HasColumnName("CMP_PLAN_PRODUCTO").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.ToTable("sl_asb_producto", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdProducto).HasColumnName(ColumnaIdProducto).HasColumnType(TipoInt);
            entity.Property(e => e.IdEmpresa).HasColumnName(ColumnaIdEmpresa).HasColumnType(TipoSmallint);
            entity.Property(e => e.IdGrupoProducto).HasColumnName(ColumnaIdGrupoProducto).HasColumnType(TipoSmallint);
            entity.Property(e => e.CmpProducto).HasColumnName("CMP_PRODUCTO").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<GrupoProducto>(entity =>
        {
            entity.ToTable("sl_asb_grupo_producto", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdGrupoProducto).HasColumnName(ColumnaIdGrupoProducto).HasColumnType(TipoSmallint);
            entity.Property(e => e.CmpNombreGrupoProducto).HasColumnName("CMP_NOMBRE_GRUPO_PRODUCTO").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<Empresa>(entity =>
        {
            entity.ToTable("sl_asb_empresa", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdEmpresa).HasColumnName(ColumnaIdEmpresa).HasColumnType(TipoSmallint);
            entity.Property(e => e.CmpNombreEmpresa).HasColumnName("CMP_NOMBRE_EMPRESA").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("sl_sad_usuario", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdUsuario).HasColumnName("ID_USUARIO").HasColumnType(TipoSmallint);
            entity.Property(e => e.CmpIdentificacionUsuario).HasColumnName("CMP_IDENTIFICACION_USUARIO").HasColumnType(TipoNvarcharMax);
            entity.Property(e => e.CmpNickUsuario).HasColumnName("CMP_NICK_USUARIO").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<ZonaSucursal>(entity =>
        {
            entity.ToTable("sl_svo_zona_sucursal", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdZonaSucursal).HasColumnName("ID_ZONA_SUCURSAL").HasColumnType(TipoSmallint);
            entity.Property(e => e.CmpZonaSucursal).HasColumnName("CMP_ZONA_SUCURSAL").HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<ZonificacionJson>(entity =>
        {
            entity.ToTable("sl_zonificacion_json", "dbo");
            entity.HasNoKey();
            entity.Property(e => e.IdZonaSucursalHoja).HasColumnName("ID_ZONA_SUCURSAL_HOJA").HasColumnType(TipoSmallint);
            entity.Property(e => e.IdEmpresa).HasColumnName(ColumnaIdEmpresa).HasColumnType(TipoSmallint);
            entity.Property(e => e.ZonificacionJsonCol).HasColumnName("ZONIFICACION_JSON").HasColumnType(TipoNvarcharMax);
            entity.Property(e => e.ZonificacionDescripcionJson).HasColumnName("ZONIFICACION_DESCRIPCION_JSON").HasColumnType(TipoNvarcharMax);
        });
    }

    private void ConfigureSiniestrosDigitalizacionYRequerimientos(ModelBuilder modelBuilder)
    {
        // Configurar la entidad DetalleSiniestro (Reporte de Siniestros)
        modelBuilder.Entity<DetalleSiniestro>(entity =>
        {
            entity.ToTable(NombreTablaDetalleSiniestros);
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey(); // La tabla no tiene clave primaria definida
            }

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna POLIZA como int
            entity.Property(e => e.Poliza)
                .HasColumnName("POLIZA")
                .HasColumnType(TipoInt);

            // Configuración explícita de campos datetime2
            entity.Property(e => e.FechaNotificacionSiniestro)
                .HasColumnName("FECHA_NOTIFICACION_SINIESTRO")
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.FechaEntregaDocumentos)
                .HasColumnName("FECHA_ENTREGA_DOCUMENTOS")
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);

            // Configuración explícita de campos date
            entity.Property(e => e.FechaSiniestro)
                .HasColumnName("FECHA_SINIESTRO")
                .HasColumnType(TipoDate);

            entity.Property(e => e.FechaUltimoPago)
                .HasColumnName("FECHA_ULTIMO_PAGO")
                .HasColumnType(TipoDate);

            entity.Property(e => e.IdEstadoSiniestro)
                .HasColumnName("ID_ESTADO_SINIESTRO");

            entity.Property(e => e.FechaIngresoReclamo)
                .HasColumnName("FECHA_INGRESO_RECLAMO")
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.NombreAseguradora)
                .HasColumnName("NOMBRE_ASEGURADORA");
        });

        // Configurar la entidad DetalleDigitalizacion (Reporte de Digitalización)
        modelBuilder.Entity<DetalleDigitalizacion>(entity =>
        {
            entity.ToTable("sl_rp_digitalizacion");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey(); // La tabla no tiene clave primaria definida
            }

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración explícita del tipo de columna ID_SPONSOR como smallint
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_SUCURSAL como smallint
            entity.Property(e => e.IdSucursal)
                .HasColumnName(ColumnaIdSucursal)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_PRODUCTO como int (tabla sl_rp_digitalizacion)
            entity.Property(e => e.IdProducto)
                .HasColumnName(ColumnaIdProducto)
                .HasColumnType(TipoInt);

            // Configuración explícita del tipo de columna ID_GRUPO_PRODUCTO como smallint (tabla sl_rp_digitalizacion)
            entity.Property(e => e.IdGrupoProducto)
                .HasColumnName(ColumnaIdGrupoProducto)
                .HasColumnType(TipoSmallint);

            // Configuración explícita del tipo de columna ID_PLAN como int
            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            // Configuración explícita de campos datetime2
            entity.Property(e => e.FechaDigitalizacion)
                .HasColumnName(ColumnaFechaDigitalizacion)
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.FechaVenta)
                .HasColumnName("FECHA_COBERTURA_DESDE")
                .HasColumnType(TipoDate);

            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);

            // Configuración de campos de vendedor
            entity.Property(e => e.IdVendedor)
                .HasColumnName("ID_VENDEDOR")
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdentificacionVendedor)
                .HasColumnName("IDENTIFICACION_VENDEDOR")
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.NombreVendedor)
                .HasColumnName("NOMBRE_VENDEDOR")
                .HasColumnType(TipoNvarcharMax);

            // Configuración de campos de documentos digitalizados
            entity.Property(e => e.DocumentoDigitalizado)
                .HasColumnName("DOCUMENTO_DIGITALIZADO")
                .HasColumnType(TipoNvarcharMax);

            entity.Property(e => e.NumeroDocumento)
                .HasColumnName("NUMERO_DOCUMENTO")
                .HasColumnType("bigint");

            // Configuración de campos adicionales según esquema Fabric
            entity.Property(e => e.TieneCodigoBarras)
                .HasColumnName("TIENE_CODIGO_BARRAS")
                .HasColumnType(TipoInt);

            entity.Property(e => e.DigitalizaArchivo)
                .HasColumnName("DIGITALIZA_ARCHIVO")
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.TipoEmpresa)
                .HasColumnName("TIPO_EMPRESA")
                .HasColumnType(TipoInt);
        });

        // Configurar la entidad DetalleRequerimiento (Reporte de Requerimientos)
        modelBuilder.Entity<DetalleRequerimiento>(entity =>
        {
            entity.ToTable("sl_rp_requerimientos");
            if (Database.IsInMemory())
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            }
            else
            {
                entity.HasNoKey(); // La tabla no tiene clave primaria definida
            }

            // Configuración explícita de tipos numéricos según estructura real de la tabla
            entity.Property(e => e.Solicitud)
                .HasColumnName("SOLICITUD")
                .HasColumnType(TipoInt);

            entity.Property(e => e.IdEstado)
                .HasColumnName("ID_ESTADO")
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdTipoEvento)
                .HasColumnName("ID_TIPO_EVENTO")
                .HasColumnType(TipoSmallint);

            // ID_SPONSOR = smallint, ID_GESTOR_SOLICITUD = smallint; GESTOR_SOLICITUD = varchar (nombre)
            entity.Property(e => e.IdSponsor)
                .HasColumnName(ColumnaIdSponsor)
                .HasColumnType(TipoSmallint);

            entity.Property(e => e.IdGestorSolicitud)
                .HasColumnName("ID_GESTOR_SOLICITUD")
                .HasColumnType(TipoSmallint);

            // Columnas agregadas para el reporte
            entity.Property(e => e.IdCliente)
                .HasColumnName("ID_CLIENTE")
                .HasColumnType(TipoInt);

            entity.Property(e => e.IdPlan)
                .HasColumnName(ColumnaIdPlan)
                .HasColumnType(TipoInt);

            entity.Property(e => e.IdProducto)
                .HasColumnName(ColumnaIdProducto)
                .HasColumnType(TipoInt);

            // sl_rp_requerimientos no tiene ID_JSON ni DESCRIPCION_JSON; IdJson y DescripcionJson están [NotMapped]

            // Configuración explícita de campos datetime2
            entity.Property(e => e.FechaNotificacionRequerimiento)
                .HasColumnName("FECHA_NOTIFICACION_REQUERIMIENTO")
                .HasColumnType(TipoDatetime2);

            entity.Property(e => e.FechaCarga)
                .HasColumnName(ColumnaFechaCarga)
                .HasColumnType(TipoDatetime2);
        });
    }

    private static void ConfigureLiquidacionesYPagos(ModelBuilder modelBuilder)
    {
        // Configurar la entidad DetallePago (tabla sl_rp_detalle_pagos)
        modelBuilder.Entity<DetallePago>(entity =>
        {
            entity.ToTable("sl_rp_detalle_pagos");
            entity.HasNoKey();
        });

        // sl_rp_liquidacion_detalle_pago_producto: Fabric/SQL puede materializar fechas como cadena; el conversor evita fallos al leer.
        // CmpFechaPagada: parámetros nvarchar solo fecha (N'yyyy-MM-dd'), como en DECLARE manuales del reporte Detalle de Pagos.
        modelBuilder.Entity<LiquidacionDetallePagoProducto>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_detalle_pago_producto");
            entity.HasNoKey();
            entity.Property(e => e.CmpFechaPagada).HasConversion(ConversorCmpFechaPagadaDetallePagosFabric);
            entity.Property(e => e.FechaVigencia).HasConversion(ConversorDateTimeNullableDesdeString);
            entity.Property(e => e.PrimerPago).HasConversion(ConversorDateTimeNullableDesdeString);
            entity.Property(e => e.IdSponsor).HasConversion(ConversorShortNullableDesdeInt);
            entity.Property(e => e.IdSucursal).HasConversion(ConversorShortNullableDesdeInt);
        });

        // sl_rp_detalle_pagos_por_producto: fechas pueden venir como varchar desde Fabric
        modelBuilder.Entity<DetallePagosPorProducto>(entity =>
        {
            entity.ToTable("sl_rp_detalle_pagos_por_producto");
            entity.HasNoKey();
            entity.Property(e => e.FechaVenta).HasConversion(ConversorDateTimeNullableDesdeString);
            entity.Property(e => e.FechaCancelacion).HasConversion(ConversorDateTimeNullableDesdeString);
            entity.Property(e => e.IdEmpresa).HasConversion(ConversorShortNullableDesdeInt);
        });

        // Configurar la entidad LiquidacionResumenRow (keyless, solo para FromSqlRaw)
        modelBuilder.Entity<LiquidacionResumenRow>(entity =>
        {
            entity.HasNoKey();
        });

        // Configurar la entidad LiquidacionMensualProductoRow (tabla sl_rp_liquidacion_mensual_producto; consulta vía LINQ/EF)
        modelBuilder.Entity<LiquidacionMensualProductoRow>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_mensual_producto");
            entity.HasNoKey();
        });

        // Configurar la entidad LiquidacionDistribucionPrimasRow (keyless, para resultados de GroupBy)
        modelBuilder.Entity<LiquidacionDistribucionPrimasRow>(entity =>
        {
            entity.HasNoKey();
        });

        // Configurar la entidad LiquidacionDistribucionPrima (tabla sl_rp_liquidacion_distribucion_primas; consulta vía LINQ/EF)
        modelBuilder.Entity<LiquidacionDistribucionPrima>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_distribucion_primas");
            entity.HasNoKey();
        });

        // Configurar la entidad LiquidacionTotalesCabecera (tabla sl_rp_liquidacion_totales_cabecera; consulta vía LINQ/EF con GroupBy)
        modelBuilder.Entity<LiquidacionTotalesCabecera>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_totales_cabecera");
            entity.HasNoKey();
        });

        // Configurar la entidad LiquidacionTotalesPrima (tabla sl_rp_liquidacion_totales_prima; consulta vía LINQ/EF con GroupBy)
        modelBuilder.Entity<LiquidacionTotalesPrima>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_totales_prima");
            entity.HasNoKey();
        });

        // Herencia TPC: una tabla por tipo concreto; columnas comunes en LiquidacionDesgloseFacturacionComun.
        modelBuilder.Entity<LiquidacionDesgloseFacturacionComun>()
            .UseTpcMappingStrategy()
            .HasNoKey();

        // Keyless solo en la raíz (LiquidacionDesgloseFacturacionComun); los tipos derivados heredan el mismo criterio.
        // Configurar la entidad LiquidacionPagosMensualesPrimerPagoDesglose (tabla sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose; consulta vía LINQ/EF con GroupBy)
        modelBuilder.Entity<LiquidacionPagosMensualesPrimerPagoDesglose>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose");
        });

        // Configurar la entidad LiquidacionPagosMensualesSegundoPagoDesglose (tabla sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose; consulta vía LINQ/EF con GroupBy; PRIMER_PAGO = 0)
        modelBuilder.Entity<LiquidacionPagosMensualesSegundoPagoDesglose>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose");
        });

        // Configurar la entidad LiquidacionCobrosNoRealizadosDesgloce (tabla sl_rp_liquidacion_cobros_no_realizados_desgloce)
        modelBuilder.Entity<LiquidacionCobrosNoRealizadosDesgloce>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_cobros_no_realizados_desgloce");
        });

        // Configurar la entidad LiquidacionCabeceraSubDetalleDiario (tabla sl_rp_liquidacion_cabecera_sub_detalle_diario)
        modelBuilder.Entity<LiquidacionCabeceraSubDetalleDiario>(entity =>
        {
            entity.ToTable("sl_rp_liquidacion_cabecera_sub_detalle_diario");
            entity.HasNoKey();
        });

        // Resultado SQL del reporte tarifa plan producto / componentes primas (keyless)
        modelBuilder.Entity<TarifaPlanProductoComponentesPrimasRow>(entity =>
        {
            entity.HasNoKey();
        });

        modelBuilder.Entity<TarifaPlanProductoComponentesPrimasClaveRow>(entity =>
        {
            entity.HasNoKey();
        });

        // Resultado SQL agregado cobros no realizados desglose (keyless)
        modelBuilder.Entity<LiquidacionCobrosNoRealizadosDesgloseAgregadoRow>(entity =>
        {
            entity.HasNoKey();
        });
    }
}
