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
            dto.CamposDinamicos = camposDinamicos;
            return dto;
        }).ToList();
    }

    /// <summary>
    /// Crea un DTO desde los datos materializados con JSON.
    /// </summary>
    private static ReporteTotalItemDto CrearDtoDesdeDatosConJson(DatosMaterializados x)
    {
        return new ReporteTotalItemDto
        {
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
            FechaRealPrimerPago = x.FechaRealPrimerPago != null ? Formato.DateToString(x.FechaRealPrimerPago) : null,
            FechaRealUltimoPago = x.FechaRealUltimoPago != null ? Formato.DateToString(x.FechaRealUltimoPago) : null,
            Estado = x.Estado,
            Citas = x.Citas,
            Quejas = x.Quejas,
            FechaCoberturaHasta = Formato.DateToString(x.FechaCoberturaHasta),
            FechaCancelacion = Formato.DateToString(x.FechaCancelacion),
            MotivoCancelacion = x.MotivoCancelacion,
            TipoVenta = x.TipoVenta,
            CedulaTitularPagador = x.CedulaTitularPagador,
            TitularPagador = x.TitularPagador,
            Producto = x.Producto,
            PlanProducto = x.PlanProducto,
            FechaActivacionPlan = x.FechaActivacionPlan != null ? Formato.DateToString(x.FechaActivacionPlan) : null,
            FechaDigitalizacion = Formato.DateTimeToString(x.FechaDigitalizacion),
            ValoresDevueltos = x.ValoresDevueltos,
            UltimaFechaDevolucion = x.UltimaFechaDevolucion != null ? Formato.DateToString(x.UltimaFechaDevolucion) : null,
            DescripcionJson = x.DescripcionJson
        };
    }
}
