using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Repositorios;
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
        public string? TipoIdentificacion { get; set; }
        public string? Identificacion { get; set; }
        public string? NombresApellidos { get; set; }
        public string? NumeroCertificado { get; set; }
        public string? Nacionalidad { get; set; }
        public string? FormaPago { get; set; }
        public string? CedulaEjecutivo { get; set; }
        public string? EjecutivoSponsor { get; set; }
        public string? CargoEjecutivo { get; set; }
        public long? CuotasCobradas { get; set; }
        public long? CuotasDevueltas { get; set; }
        public DateTime? FechaCoberturaDesde { get; set; }
        public DateTime? FechaRealPrimerPago { get; set; }
        public DateTime? FechaRealUltimoPago { get; set; }
        public string? Estado { get; set; }
        public long? Citas { get; set; }
        public long? Quejas { get; set; }
        public DateTime? FechaCoberturaHasta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? MotivoCancelacion { get; set; }
        public string? TipoVenta { get; set; }
        public string? CedulaTitularPagador { get; set; }
        public string? TitularPagador { get; set; }
        public string? Producto { get; set; }
        public string? PlanProducto { get; set; }
        public DateTime? FechaActivacionPlan { get; set; }
        public DateTime? FechaDigitalizacion { get; set; }
        public decimal? ValoresDevueltos { get; set; }
        public DateTime? UltimaFechaDevolucion { get; set; }
        public string? DescripcionJson { get; set; }
    }

    /// <summary>
    /// Proyecta un JoinResult a DatosMaterializados, reduciendo la complejidad cognitiva.
    /// </summary>
    internal static DatosMaterializados ProyectarJoinResultADatosMaterializados(TotalRepositorio.JoinResult x)
    {
        return new DatosMaterializados
        {
            // Datos Identificación
            TipoIdentificacion = x.cli?.TipoIdentificacion,
            Identificacion = x.cli?.Identificacion,
            NombresApellidos = x.cli?.NombresApellidos,
            NumeroCertificado = x.hechos.NumeroCertificado,
            Nacionalidad = x.cli?.Nacionalidad,
            FormaPago = x.hechos.FormaPago,
            // Datos Comerciales
            CedulaEjecutivo = x.eje?.CedulaEjecutivo,
            EjecutivoSponsor = x.eje?.EjecutivoSponsor,
            CargoEjecutivo = x.eje?.CargoEjecutivo,
            // Métricas Financieras
            CuotasCobradas = x.pag?.CuotasCobradas,
            CuotasDevueltas = x.pag?.CuotasDevueltas,
            FechaCoberturaDesde = x.hechos.FechaCoberturaDesde,
            FechaRealPrimerPago = x.pag?.FechaRealPrimerPago,
            FechaRealUltimoPago = x.pag?.FechaRealUltimoPago,
            // Estados y Fechas
            Estado = x.hechos.Estado,
            Citas = x.serv?.Citas,
            Quejas = x.serv?.Quejas,
            FechaCoberturaHasta = x.hechos.FechaCoberturaHasta,
            FechaCancelacion = x.hechos.FechaCancelacion,
            MotivoCancelacion = x.hechos.MotivoCancelacion,
            // Información Adicional
            TipoVenta = x.hechos.TipoVenta,
            CedulaTitularPagador = x.tit?.CedulaTitularPagador,
            TitularPagador = x.tit?.TitularPagador,
            Producto = x.pro?.Producto,
            PlanProducto = x.pro?.PlanProducto,
            FechaActivacionPlan = x.pro?.FechaActivacionPlan,
            // Otros
            FechaDigitalizacion = x.hechos.FechaDigitalizacion,
            ValoresDevueltos = x.dev?.ValoresDevueltos,
            UltimaFechaDevolucion = x.dev?.UltimaFechaDevolucion,
            DescripcionJson = x.hechos.DescripcionJson
        };
    }

    /// <summary>
    /// Convierte los datos materializados a DTOs, procesando campos dinámicos.
    /// </summary>
    internal static List<ReporteTotalItemDto> ConvertirDatosConJsonADtos(List<DatosMaterializados> datosConJson)
    {
        return datosConJson.Select(x =>
        {
            var dto = CrearDtoDesdeDatosConJson(x);
            var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(dto.DescripcionJson, null);
            return dto with { CamposDinamicos = camposDinamicos };
        }).ToList();
    }

    /// <summary>
    /// Crea un DTO desde los datos materializados con JSON.
    /// </summary>
    private static ReporteTotalItemDto CrearDtoDesdeDatosConJson(DatosMaterializados x)
    {
        return new ReporteTotalItemDto(
            x.TipoIdentificacion,
            x.Identificacion,
            x.NombresApellidos,
            x.NumeroCertificado,
            x.Nacionalidad,
            x.FormaPago,
            x.CedulaEjecutivo,
            x.EjecutivoSponsor,
            x.CargoEjecutivo,
            x.CuotasCobradas,
            x.CuotasDevueltas,
            Formato.DateToString(x.FechaCoberturaDesde),
            x.FechaRealPrimerPago != null ? Formato.DateToString(x.FechaRealPrimerPago) : null,
            x.FechaRealUltimoPago != null ? Formato.DateToString(x.FechaRealUltimoPago) : null,
            x.Estado,
            x.Citas,
            x.Quejas,
            Formato.DateToString(x.FechaCoberturaHasta),
            Formato.DateToString(x.FechaCancelacion),
            x.MotivoCancelacion,
            x.TipoVenta,
            x.CedulaTitularPagador,
            x.TitularPagador,
            x.Producto,
            x.PlanProducto,
            x.FechaActivacionPlan != null ? Formato.DateToString(x.FechaActivacionPlan) : null,
            Formato.DateTimeToString(x.FechaDigitalizacion),
            x.ValoresDevueltos,
            x.UltimaFechaDevolucion != null ? Formato.DateToString(x.UltimaFechaDevolucion) : null
        ) with { DescripcionJson = x.DescripcionJson };
    }
}
