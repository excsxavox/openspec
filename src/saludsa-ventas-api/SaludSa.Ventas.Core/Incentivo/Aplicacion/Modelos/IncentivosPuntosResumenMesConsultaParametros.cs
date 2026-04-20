using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Parámetros para resolver zonificación y pares usuario-lugar en el resumen mensual de incentivos por puntos.
/// </summary>
public sealed record ParametrosResolverZonificacionResumenMes(
    Guid IdCompania,
    ConsultarIncentivosPuntosSolicitudDto Solicitud,
    List<Guid> IdsLugar,
    DateTime InicioMesInforme,
    DateTime FinMesInformeExcl,
    HashSet<Guid>? IdsPerfilFiltro,
    bool DebeAgregarEquipoGerente);

/// <summary>
/// Lista, ventas procesadas y datos base del postprocesamiento del resumen mensual de incentivos por puntos.
/// </summary>
public sealed record PostProcesarListaResumenMesContexto(
    List<IncentivosPuntosResumenMesFilaDto> Lista,
    List<IncentivosPuntosVentaProcesada> Procesadas,
    Guid IdCompania,
    ConsultarIncentivosPuntosSolicitudDto Solicitud,
    IncentivosPuntosContextoParametros Contexto,
    DateTime InicioMesInforme);

/// <summary>
/// Filtros de gerente y perfil para el postprocesamiento del resumen mensual de incentivos por puntos.
/// </summary>
public sealed record PostProcesarListaResumenMesFiltrosGerente(
    bool DebeAgregarEquipoGerente,
    List<Guid> IdsGerentesAlcanceInforme,
    IReadOnlyList<ZonificacionVentaEntidad>? ZonificacionesAgregadoGerente,
    HashSet<Guid>? IdsPerfilFiltro);

/// <summary>
/// Parámetros para el postprocesamiento de la lista de resumen mensual de incentivos por puntos.
/// </summary>
public sealed record PostProcesarListaResumenMesParametros(
    PostProcesarListaResumenMesContexto ContextoLista,
    PostProcesarListaResumenMesFiltrosGerente FiltrosGerente);
