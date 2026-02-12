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
    }

    /// <summary>
    /// Proyecta un JoinResult a DatosMaterializados desde una expresión LINQ.
    /// Este método se usa dentro de expresiones LINQ que EF Core traduce a SQL.
    /// IMPORTANTE: Las expresiones deben mantenerse completamente inline para que EF Core pueda traducirlas a SQL.
    /// Los métodos helper organizan el código pero las expresiones se mantienen inline en el método principal.
    /// </summary>
    internal static DatosMaterializados ProyectarJoinResultADatosMaterializados(TotalRepositorio.JoinResult x)
    {
        return new DatosMaterializados
        {
            // Datos del cliente (cli) - ver MapearDatosCliente para la lógica
            TipoIdentificacion = x.cli != null ? x.cli.TipoIdentificacion : null,
            Identificacion = x.cli != null ? x.cli.Identificacion : null,
            NombresApellidos = x.cli != null ? x.cli.NombresApellidos : null,
            Nacionalidad = x.cli != null ? x.cli.Nacionalidad : null,

            // Datos del ejecutivo (eje) - ver MapearDatosEjecutivo para la lógica
            CedulaEjecutivo = x.eje != null ? x.eje.CedulaEjecutivo : null,
            EjecutivoSponsor = x.eje != null ? x.eje.EjecutivoSponsor : null,
            CargoEjecutivo = x.eje != null ? x.eje.CargoEjecutivo : null,

            // Datos de pagos (pag) - ver MapearDatosPagos para la lógica
            // IMPORTANTE: MetricaPago es keyless, usar operador condicional ?. para evitar NullReferenceException
            CuotasCobradas = x.pag?.CuotasCobradas ?? 0,
            CuotasDevueltas = x.pag?.CuotasDevueltas ?? 0,
            FechaRealPrimerPago = x.pag?.FechaRealPrimerPago,
            FechaRealUltimoPago = x.pag?.FechaRealUltimoPago,

            // Datos de servicios (serv) - ver MapearDatosServicios para la lógica
            // IMPORTANTE: MetricaServicio es keyless, usar operador condicional ?. para evitar NullReferenceException
            Citas = x.serv?.Citas ?? 0,
            Quejas = x.serv?.Quejas ?? 0,

            // Datos del titular (tit) - ver MapearDatosTitular para la lógica
            CedulaTitularPagador = x.tit != null ? x.tit.CedulaTitularPagador : null,
            TitularPagador = x.tit != null ? x.tit.TitularPagador : null,

            // Datos del producto (pro) - ver MapearDatosProducto para la lógica
            Producto = x.pro != null ? x.pro.Producto : null,
            PlanProducto = x.pro != null ? x.pro.PlanProducto : null,
            FechaActivacionPlan = x.pro != null ? x.pro.FechaActivacionPlan : null,
            IdGrupoProducto = x.pro != null ? x.pro.IdGrupoProducto : null,
            CmpNombreGrupoProducto = x.pro != null ? x.pro.CmpNombreGrupoProducto : null,

            // Datos de devoluciones (dev) - ver MapearDatosDevoluciones para la lógica
            // IMPORTANTE: MetricaDevolucion es keyless, usar operador condicional ?. para evitar NullReferenceException
            ValoresDevueltos = x.dev?.ValoresDevueltos,
            UltimaFechaDevolucion = x.dev?.UltimaFechaDevolucion,

            // Datos de hechos (hechos) - ver MapearDatosHechos para la lógica
            NumeroCertificado = x.hechos.NumeroCertificado,
            FormaPago = x.hechos.FormaPago,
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
            IdPlanProducto = x.hechos.IdPlanProducto,
            IdVendedor = x.hechos.IdVendedor,
            FechaDigitalizacion = x.hechos.FechaDigitalizacion,
            DescripcionJson = x.hechos.DescripcionJson
        };
    }

    /// <summary>
    /// Mapea los datos del cliente desde DimCliente.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (string? TipoIdentificacion, string? Identificacion, string? NombresApellidos, string? Nacionalidad) MapearDatosCliente(Reportes.Infraestructura.Entidades.DimCliente? cli)
    {
        return (
            TipoIdentificacion: cli != null ? cli.TipoIdentificacion : null,
            Identificacion: cli != null ? cli.Identificacion : null,
            NombresApellidos: cli != null ? cli.NombresApellidos : null,
            Nacionalidad: cli != null ? cli.Nacionalidad : null
        );
    }

    /// <summary>
    /// Mapea los datos del ejecutivo desde DimEjecutivo.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (string? CedulaEjecutivo, string? EjecutivoSponsor, string? CargoEjecutivo) MapearDatosEjecutivo(Reportes.Infraestructura.Entidades.DimEjecutivo? eje)
    {
        return (
            CedulaEjecutivo: eje != null ? eje.CedulaEjecutivo : null,
            EjecutivoSponsor: eje != null ? eje.EjecutivoSponsor : null,
            CargoEjecutivo: eje != null ? eje.CargoEjecutivo : null
        );
    }

    /// <summary>
    /// Mapea los datos de pagos desde MetricaPago.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (long CuotasCobradas, long CuotasDevueltas, DateTime? FechaRealPrimerPago, DateTime? FechaRealUltimoPago) MapearDatosPagos(Reportes.Infraestructura.Entidades.MetricaPago? pag)
    {
        return (
            CuotasCobradas: pag != null ? (pag.CuotasCobradas ?? 0) : 0,
            CuotasDevueltas: pag != null ? (pag.CuotasDevueltas ?? 0) : 0,
            FechaRealPrimerPago: pag != null ? pag.FechaRealPrimerPago : null,
            FechaRealUltimoPago: pag != null ? pag.FechaRealUltimoPago : null
        );
    }

    /// <summary>
    /// Mapea los datos de servicios desde MetricaServicio.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (long Citas, long Quejas) MapearDatosServicios(Reportes.Infraestructura.Entidades.MetricaServicio? serv)
    {
        return (
            Citas: serv != null ? (serv.Citas ?? 0) : 0,
            Quejas: serv != null ? (serv.Quejas ?? 0) : 0
        );
    }

    /// <summary>
    /// Mapea los datos del titular desde DimTitular.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (string? CedulaTitularPagador, string? TitularPagador) MapearDatosTitular(Reportes.Infraestructura.Entidades.DimTitular? tit)
    {
        return (
            CedulaTitularPagador: tit != null ? tit.CedulaTitularPagador : null,
            TitularPagador: tit != null ? tit.TitularPagador : null
        );
    }

    /// <summary>
    /// Mapea los datos del producto desde DimProducto.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (string? Producto, string? PlanProducto, DateTime? FechaActivacionPlan, int? IdGrupoProducto, string? CmpNombreGrupoProducto) MapearDatosProducto(Reportes.Infraestructura.Entidades.DimProducto? pro)
    {
        return (
            Producto: pro != null ? pro.Producto : null,
            PlanProducto: pro != null ? pro.PlanProducto : null,
            FechaActivacionPlan: pro != null ? pro.FechaActivacionPlan : null,
            IdGrupoProducto: pro != null ? pro.IdGrupoProducto : null,
            CmpNombreGrupoProducto: pro != null ? pro.CmpNombreGrupoProducto : null
        );
    }

    /// <summary>
    /// Mapea los datos de devoluciones desde MetricaDevolucion.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (decimal? ValoresDevueltos, DateTime? UltimaFechaDevolucion) MapearDatosDevoluciones(Reportes.Infraestructura.Entidades.MetricaDevolucion? dev)
    {
        return (
            ValoresDevueltos: dev != null ? dev.ValoresDevueltos : null,
            UltimaFechaDevolucion: dev != null ? dev.UltimaFechaDevolucion : null
        );
    }

    /// <summary>
    /// Mapea los datos de hechos desde HechoContratoProyectado.
    /// IMPORTANTE: Este método mantiene las expresiones inline para que EF Core pueda traducirlas a SQL.
    /// </summary>
    private static (
        string? NumeroCertificado,
        string? FormaPago,
        short? IdSucursal,
        string? Sucursal,
        DateTime? FechaCoberturaDesde,
        string? Estado,
        DateTime? FechaCoberturaHasta,
        DateTime? FechaCancelacion,
        string? MotivoCancelacion,
        string? TipoVenta,
        string? Sponsor,
        DateTime? CmpFechaVenta,
        short? IdSponsor,
        int? IdProducto,
        int? IdPlanProducto,
        short? IdVendedor,
        DateTime? FechaDigitalizacion,
        string? DescripcionJson) MapearDatosHechos(TotalRepositorio.HechoContratoProyectado hechos)
    {
        return (
            NumeroCertificado: hechos.NumeroCertificado,
            FormaPago: hechos.FormaPago,
            IdSucursal: hechos.IdSucursal,
            Sucursal: hechos.Sucursal,
            FechaCoberturaDesde: hechos.FechaCoberturaDesde,
            Estado: hechos.Estado,
            FechaCoberturaHasta: hechos.FechaCoberturaHasta,
            FechaCancelacion: hechos.FechaCancelacion,
            MotivoCancelacion: hechos.MotivoCancelacion,
            TipoVenta: hechos.TipoVenta,
            Sponsor: hechos.Sponsor,
            CmpFechaVenta: hechos.CmpFechaVenta,
            IdSponsor: hechos.IdSponsor,
            IdProducto: hechos.IdProducto,
            IdPlanProducto: hechos.IdPlanProducto,
            IdVendedor: hechos.IdVendedor,
            FechaDigitalizacion: hechos.FechaDigitalizacion,
            DescripcionJson: hechos.DescripcionJson
        );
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
            Producto = x.Producto,
            PlanProducto = x.PlanProducto,
            FechaActivacionPlan = FormatearFecha(x.FechaActivacionPlan),
            FechaDigitalizacion = Formato.DateTimeToString(x.FechaDigitalizacion),
            ValoresDevueltos = x.ValoresDevueltos,
            UltimaFechaDevolucion = FormatearFecha(x.UltimaFechaDevolucion),
            DescripcionJson = x.DescripcionJson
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
