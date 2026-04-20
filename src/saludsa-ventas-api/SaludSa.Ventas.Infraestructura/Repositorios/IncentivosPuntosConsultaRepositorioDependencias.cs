using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Dependencias agrupadas para <see cref="IncentivosPuntosConsultaRepositorio"/> (constructor con menos parámetros).
/// </summary>
/// <param name="ZonificacionVentaRepositorio">Repositorio de zonificación de ventas.</param>
/// <param name="ParametrizacionIncentivoRepositorio">Repositorio de parametrización de incentivos.</param>
/// <param name="IncentivosVentasRepositorio">Repositorio de ventas asociadas a incentivos.</param>
/// <param name="ServicioUsuarios">Servicio de usuarios (gRPC).</param>
/// <param name="ServicioCatalogos">Servicio de catálogos.</param>
/// <param name="CalcularIncentivoReglaCliente">Cliente del motor de reglas de incentivos.</param>
/// <param name="ObtenerNombresPerfilesPorIds">Resolución batch de nombres de perfil por identificador.</param>
/// <param name="PresupuestoIncentivosConsulta">Consulta de presupuesto de incentivos.</param>
public sealed record IncentivosPuntosConsultaRepositorioDependencias(
    IZonificacionVentaRepositorio ZonificacionVentaRepositorio,
    IParametrizacionIncentivoRepositorio ParametrizacionIncentivoRepositorio,
    IIncentivosVentasRepositorio IncentivosVentasRepositorio,
    IServicioUsuarios ServicioUsuarios,
    IServicioCatalogos ServicioCatalogos,
    ICalcularIncentivoReglaCliente CalcularIncentivoReglaCliente,
    IObtenerNombresPerfilesPorIds ObtenerNombresPerfilesPorIds,
    IPresupuestoIncentivosConsultaRepositorio PresupuestoIncentivosConsulta);
