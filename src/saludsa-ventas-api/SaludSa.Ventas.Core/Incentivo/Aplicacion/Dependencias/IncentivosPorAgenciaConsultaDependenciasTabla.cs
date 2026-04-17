using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Dependencias;

/// <summary>
/// Dependencias de cadena de tabla, período de ventas y parametrización para
/// <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso.ConsultarIncentivosPorAgenciaCasoDeUso"/> (agrupación S107: máximo 7 parámetros por constructor).
/// </summary>
public sealed class IncentivosPorAgenciaConsultaDependenciasTabla
{
    /// <summary>
    /// Eslabones de construcción de tabla registrados en infraestructura.
    /// </summary>
    public IEnumerable<IIncentivosPorAgenciaTablaManejador> ManejadoresTabla { get; }

    /// <summary>
    /// Consulta ventas + primera cuota CUB agrupadas por mes.
    /// </summary>
    public IVentasPeriodoServicio VentasPeriodoServicio { get; }

    /// <summary>
    /// Resolución de compañía, lugares y relleno del contexto CUB.
    /// </summary>
    public IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio PrecargaVentasPrimeraCuotaCub { get; }

    /// <summary>
    /// Lectura de parámetros de incentivo para metas y reglas de la tabla.
    /// </summary>
    public IParametrizacionIncentivoRepositorio ParametrizacionIncentivoRepositorio { get; }

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="IncentivosPorAgenciaConsultaDependenciasTabla"/>.
    /// </summary>
    /// <param name="manejadoresTabla">Manejadores de la cadena de responsabilidad de la tabla.</param>
    /// <param name="ventasPeriodoServicio">Servicio de ventas por período.</param>
    /// <param name="precargaVentasPrimeraCuotaCub">Precarga CUB y ventas.</param>
    /// <param name="parametrizacionIncentivoRepositorio">Repositorio de parametrización.</param>
    public IncentivosPorAgenciaConsultaDependenciasTabla(
        IEnumerable<IIncentivosPorAgenciaTablaManejador> manejadoresTabla,
        IVentasPeriodoServicio ventasPeriodoServicio,
        IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio precargaVentasPrimeraCuotaCub,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio)
    {
        ManejadoresTabla = manejadoresTabla ?? throw new ArgumentNullException(nameof(manejadoresTabla));
        VentasPeriodoServicio = ventasPeriodoServicio
            ?? throw new ArgumentNullException(nameof(ventasPeriodoServicio));
        PrecargaVentasPrimeraCuotaCub = precargaVentasPrimeraCuotaCub
            ?? throw new ArgumentNullException(nameof(precargaVentasPrimeraCuotaCub));
        ParametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
    }
}
