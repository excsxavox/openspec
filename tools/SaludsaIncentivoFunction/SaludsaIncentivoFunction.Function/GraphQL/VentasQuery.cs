using HotChocolate;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Function.GraphQL;

/// <summary>
/// Query raíz de GraphQL para el dominio de Ventas.
/// HotChocolate resuelve [Service] desde el contenedor de DI del request.
/// </summary>
public class VentasQuery
{
    /// <summary>
    /// Resumen de ventas agrupado por año, mes y vendedor.
    /// Filtros opcionales: idVendedores (WHERE IN) e idLugares (WHERE IN).
    /// </summary>
    [GraphQLDescription("Resumen de ventas agrupado por año, mes y vendedor.")]
    public async Task<IEnumerable<VentaResumenInfo>> GetVentasResumen(
        [Service] IConsultarVentasResumenUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive). Ej: 2024-10-01T00:00:00Z")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive). Ej: 2024-12-01T00:00:00Z")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional). WHERE IdVendedor IN (idVendedores).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional). WHERE IdLugar IN (idLugares).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista de parámetros de incentivo para filtrar (opcional).")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil del usuario (COMISIONA, GERENTE). Enviado por el API principal.")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes. Enviada por el API cuando el request incluye Gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente. Construido por el API cuando Gerentes no es null ni vacío.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Resumen de ventas Hunter: por vendedor, cantidades Plan Titular Solo, Plan Titular+Familia y total.
    /// Los IdPlan se envían en parametros (IdPlanTitularSolo, IdPlanTitularFamilia).
    /// </summary>
    [GraphQLDescription("Resumen de ventas Hunter por tipo de plan (Titular Solo / Titular+Familia).")]
    public async Task<IEnumerable<VentaResumenHunterInfo>> GetVentasResumenHunter(
        [Service] IConsultarVentasResumenHunterUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista de parámetros: IdPlanTitularSolo, IdPlanTitularFamilia (Valor = id plan).")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil del usuario (COMISIONA, GERENTE). Enviado por el API principal.")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes. Enviada por el API cuando el request incluye Gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente. Construido por el API cuando Gerentes no es null ni vacío.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional: por vendedor (COMISIONA) o por gerente de agencia (GERENTE). Total de puntos en el período (sin agrupación por mes).
    /// Si GERENTE: una fila por gerente con promedio puntos asesores de la agencia + puntos del gerente (internacional.md 113-117). Parametros: Parametro = plan_id, Valor = puntos.
    /// </summary>
    [GraphQLDescription("Detalle de incentivos Internacional: por vendedor o por gerente (según codigoPerfil); total de puntos en el período.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> GetDetalleIncentivosInternacional(
        [Service] IConsultarDetalleIncentivosInternacionalUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos. Se hace match por IdPlan y se suma Valor.")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil del usuario (COMISIONA, GERENTE). Enviado por el API principal.")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes. Enviada por el API cuando el request incluye Gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente. Construido por el API cuando Gerentes no es null ni vacío.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional por persona y plan: una fila por (IdVendedor, IdPlan) para reporte DetalleIncentivosInternacionalPorPersona.
    /// </summary>
    [GraphQLDescription("Detalle Internacional por persona y plan: métricas y puntos por plan para pantalla y suma a regla.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> GetDetalleIncentivosInternacionalPorPlan(
        [Service] IConsultarDetalleIncentivosInternacionalPorPlanUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos.")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE).")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));
        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);
        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional por persona ya agrupado: un registro por idVendedor/idGerente
    /// con detallePorPlan, totalPuntosGanados, totalPuntosDigitalizados (y numeroVendedores si es gerente).
    /// El orquestador solo llama a la regla una vez por registro.
    /// </summary>
    [GraphQLDescription("Detalle Internacional por persona agrupado: un ítem por persona con detallePorPlan y totales.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPersonaInfo>> GetDetalleIncentivosInternacionalPorPersona(
        [Service] IConsultarDetalleIncentivosInternacionalPorPersonaUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos.")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE).")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));
        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);
        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Hunter: por vendedor (con/sin presupuesto) o por gerente (número de vendedores).
    /// Misma lógica de ventas que ResumenHunter; codigoPerfil y gerentesVendedores determinan la forma de agregación.
    /// </summary>
    [GraphQLDescription("Detalle de incentivos Hunter: por vendedor (con/sin presupuesto) o por gerente (número de vendedores).")]
    public async Task<IEnumerable<DetalleIncentivosHunterInfo>> GetDetalleIncentivosHunter(
        [Service] IConsultarDetalleHunterUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista de parámetros: IdPlanTitularSolo, IdPlanTitularFamilia (Valor = id plan).")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE). Si GERENTE, se retorna por gerente con numeroVendedores.")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes. Enviada por el API cuando el request incluye Gerentes.")] List<Guid>? idGerentes = null,
        [GraphQLDescription("Por cada gerente, lista de vendedores bajo ese gerente. Construido por el API cuando Gerentes no es null ni vacío.")] List<GerenteVendedoresInput>? gerentesVendedores = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra));

        var gerentesVendedoresDominio = MapGerentesVendedores(gerentesVendedores);

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes, gerentesVendedoresDominio);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Mapea la lista de input GraphQL a entidades de dominio para el filtro.
    /// </summary>
    private static IEnumerable<GerenteVendedoresFiltro>? MapGerentesVendedores(List<GerenteVendedoresInput>? gerentesVendedores)
    {
        if (gerentesVendedores == null || gerentesVendedores.Count == 0)
            return null;

        return gerentesVendedores
            .Where(g => g.IdGerente != Guid.Empty)
            .Select(g => new GerenteVendedoresFiltro(g.IdGerente, g.Vendedores));
    }
}
