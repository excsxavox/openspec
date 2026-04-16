using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Helper para proyección de datos en TotalRepositorio.
/// Reduce la complejidad cognitiva y elimina duplicación de código.
/// </summary>
internal static class TotalRepositorioProyeccionHelper
{
    /// <summary>
    /// Tipo interno para datos materializados antes de convertir a DTOs.
    /// </summary>
    internal sealed class DatosMaterializados
    {
        public int? IdClientePlanProducto { get; set; }
        public string? TipoIdentificacion { get; set; }
        public string? Identificacion { get; set; }
        public string? NombresApellidos { get; set; }
        public string? NumeroCertificado { get; set; }
        public string? Nacionalidad { get; set; }
        public string? FormaPago { get; set; }
        public short? IdSucursal { get; set; }
        public string? Sucursal { get; set; }
        public string? CedulaEjecutivo { get; set; }
        public string? EjecutivoSponsor { get; set; }
        public string? CargoEjecutivo { get; set; }
        public long CuotasCobradas { get; set; }
        public long CuotasDevueltas { get; set; }
        public DateTime? FechaCoberturaDesde { get; set; }
        public DateTime? FechaRealPrimerPago { get; set; }
        public DateTime? FechaRealUltimoPago { get; set; }
        public string? Estado { get; set; }
        public long Citas { get; set; }
        public long Quejas { get; set; }
        public DateTime? FechaCoberturaHasta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? MotivoCancelacion { get; set; }
        public string? TipoVenta { get; set; }
        public string? CedulaTitularPagador { get; set; }
        public string? TitularPagador { get; set; }
        public string? Producto { get; set; }
        public string? PlanProducto { get; set; }
        public DateTime? FechaActivacionPlan { get; set; }
        public int? IdGrupoProducto { get; set; }
        public string? CmpNombreGrupoProducto { get; set; }
        public string? Sponsor { get; set; }
        public DateTime? CmpFechaVenta { get; set; }
        public short? IdSponsor { get; set; }
        public int? IdProducto { get; set; }
        public int? IdPlanProducto { get; set; }
        public short? IdVendedor { get; set; }
        public DateTime? FechaDigitalizacion { get; set; }
        public decimal? ValoresDevueltos { get; set; }
        public DateTime? UltimaFechaDevolucion { get; set; }
        public string? DescripcionJson { get; set; }
        public string? TipoCuenta { get; set; }
    }

    /// <summary>
    /// Proyecta un JoinResult a DatosMaterializados desde una expresión LINQ.
    /// Esquema SPR_ASB_CONSULTA_SEGUROS_CONSOLIDADO: datos de hechos desnormalizados; nacionalidad = columna <c>NACIONALIDAD_TITULAR</c> (texto en lakehouse).
    /// Este método se usa dentro de expresiones LINQ que EF Core traduce a SQL.
    /// </summary>
    internal static DatosMaterializados ProyectarJoinResultADatosMaterializados(TotalRepositorio.JoinResult x)
    {
        return new DatosMaterializados
        {
            IdClientePlanProducto = x.hechos.IdClientePlanProducto,
            // Datos de identificación (desde hechos desnormalizados)
            TipoIdentificacion = x.hechos.TipoIdentificacion,
            Identificacion = x.hechos.IdentificacionTitular,
            NombresApellidos = x.hechos.NombreTitular,
            Nacionalidad = x.hechos.NacionalidadTitular,

            // Datos del vendedor (desde hechos desnormalizados)
            CedulaEjecutivo = x.hechos.IdentificacionVendedor,
            EjecutivoSponsor = x.hechos.NombreVendedor,
            CargoEjecutivo = x.hechos.CargoVendedor,

            // Datos de pagos (pag)
            CuotasCobradas = x.pag?.CuotasCobradas ?? 0,
            CuotasDevueltas = x.pag?.CuotasDevueltas ?? 0,
            FechaRealPrimerPago = x.pag?.FechaRealPrimerPago,
            FechaRealUltimoPago = x.pag?.FechaRealUltimoPago,

            // Datos de servicios (serv)
            Citas = x.serv?.Citas ?? 0,
            Quejas = x.serv?.Quejas ?? 0,

            // Datos del contratante (desde hechos desnormalizados)
            CedulaTitularPagador = x.hechos.IdentificacionContratante,
            TitularPagador = x.hechos.NombreContratante,

            // Datos del producto/plan (desde hechos desnormalizados)
            Producto = x.hechos.Producto,
            PlanProducto = x.hechos.Plan,
            FechaActivacionPlan = x.hechos.FechaActivacionPlan,
            IdGrupoProducto = x.hechos.IdGrupoProducto.HasValue ? (int?)x.hechos.IdGrupoProducto.Value : null,
            CmpNombreGrupoProducto = x.hechos.GrupoProducto,

            // Datos de devoluciones (dev)
            ValoresDevueltos = x.dev?.ValoresDevueltos,
            UltimaFechaDevolucion = x.dev?.UltimaFechaDevolucion,

            // Datos de hechos
            NumeroCertificado = x.hechos.NumeroCertificado,
            FormaPago = x.hechos.FormaPago ?? string.Empty,
            IdSucursal = x.hechos.IdSucursal,
            Sucursal = x.hechos.Sucursal,
            FechaCoberturaDesde = x.hechos.FechaCoberturaDesde,
            Estado = x.hechos.Estado,
            FechaCoberturaHasta = x.hechos.FechaCoberturaHasta,
            FechaCancelacion = x.hechos.FechaCancelacion,
            MotivoCancelacion = x.hechos.MotivoCancelacion,
            TipoVenta = x.hechos.TipoVenta,
            Sponsor = x.hechos.Sponsor,
            CmpFechaVenta = x.hechos.CmpFechaVenta,
            IdSponsor = x.hechos.IdSponsor,
            IdProducto = x.hechos.IdProducto,
            IdPlanProducto = x.hechos.IdPlan,
            IdVendedor = x.hechos.IdVendedor,
            FechaDigitalizacion = x.hechos.FechaDigitalizacion,
            DescripcionJson = x.hechos.DescripcionJson,
            TipoCuenta = x.hechos.TipoCuenta
        };
    }

    /// <summary>
    /// Convierte los datos materializados a DTOs, procesando campos dinámicos.
    /// IMPORTANTE: Convertir short? a int? DESPUÉS de la materialización (en memoria) para evitar errores de conversión en EF Core.
    /// </summary>
    internal static List<ReporteTotalItemDto> ConvertirDatosConJsonADtos(List<DatosMaterializados> datosConJson)
    {
        return datosConJson.Select(ConvertirADto).ToList();
    }

    /// <summary>
    /// Una fila lógica por registro de hecho tras los <c>LEFT JOIN</c> a métricas.
    /// La clave <b>no</b> usa <c>ID_CLIENTE_PLAN_PRODUCTO</c> (no es confiable como único).
    /// </summary>
    internal static List<DatosMaterializados> DeduplicarMaterializadosPorClaveFilaHecho(List<DatosMaterializados> datos)
    {
        if (datos == null || datos.Count == 0)
            return new List<DatosMaterializados>();

        return datos
            .DistinctBy(static d => (
                d.TipoIdentificacion,
                d.Identificacion,
                d.NumeroCertificado,
                d.FechaCoberturaDesde,
                d.CmpFechaVenta,
                d.IdProducto,
                d.IdPlanProducto,
                d.IdSponsor))
            .ToList();
    }

    /// <summary>
    /// Convierte un registro proyectado a DTO, procesando campos dinámicos.
    /// </summary>
    private static ReporteTotalItemDto ConvertirADto(DatosMaterializados x)
    {
        var dto = CrearDtoBase(x);
        AgregarCamposDinamicos(dto);
        return dto;
    }

    /// <summary>
    /// Crea el DTO base con todos los campos mapeados desde los datos proyectados.
    /// </summary>
    private static ReporteTotalItemDto CrearDtoBase(DatosMaterializados x)
    {
        return new ReporteTotalItemDto
        {
            IdClientePlanProducto = x.IdClientePlanProducto,
            TipoIdentificacion = x.TipoIdentificacion,
            Identificacion = x.Identificacion,
            NombresApellidos = x.NombresApellidos,
            NumeroCertificado = x.NumeroCertificado,
            Nacionalidad = x.Nacionalidad,
            FormaPago = x.FormaPago,
            CedulaEjecutivo = x.CedulaEjecutivo,
            EjecutivoSponsor = x.EjecutivoSponsor,
            CargoEjecutivo = x.CargoEjecutivo,
            CuotasCobradas = x.CuotasCobradas,
            CuotasDevueltas = x.CuotasDevueltas,
            FechaCoberturaDesde = Formato.DateToString(x.FechaCoberturaDesde),
            FechaRealPrimerPago = FormatearFecha(x.FechaRealPrimerPago),
            FechaRealUltimoPago = FormatearFecha(x.FechaRealUltimoPago),
            Estado = x.Estado,
            Citas = x.Citas,
            Quejas = x.Quejas,
            FechaCoberturaHasta = Formato.DateToString(x.FechaCoberturaHasta),
            FechaCancelacion = Formato.DateToString(x.FechaCancelacion),
            MotivoCancelacion = x.MotivoCancelacion,
            TipoVenta = x.TipoVenta,
            CedulaTitularPagador = x.CedulaTitularPagador,
            TitularPagador = x.TitularPagador,
            GrupoProducto = x.CmpNombreGrupoProducto,
            Producto = x.Producto,
            PlanProducto = PlanHelper.NormalizarPlanProducto(x.PlanProducto, x.Producto),
            FechaActivacionPlan = FormatearFecha(x.FechaActivacionPlan),
            FechaDigitalizacion = Formato.DateTimeToString(x.FechaDigitalizacion),
            ValoresDevueltos = x.ValoresDevueltos,
            UltimaFechaDevolucion = FormatearFecha(x.UltimaFechaDevolucion),
            DescripcionJson = x.DescripcionJson,
            TipoCuenta = x.TipoCuenta
        };
    }

    /// <summary>
    /// Agrega los campos dinámicos al DTO parseando el JSON de descripción.
    /// </summary>
    private static void AgregarCamposDinamicos(ReporteTotalItemDto dto)
    {
        var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(dto.DescripcionJson, null);
        dto.CamposDinamicos = camposDinamicos;
    }

    /// <summary>
    /// Formatea una fecha nullable a string, retornando null si la fecha es null.
    /// </summary>
    private static string? FormatearFecha(DateTime? fecha)
    {
        return fecha != null ? Formato.DateToString(fecha) : null;
    }

}
