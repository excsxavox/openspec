using HotChocolate;
using SaludSa.IncentivoFunction.Application.Diagnostico;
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
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);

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
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional: por vendedor (COMISIONA/VENDEDOR) o por gerente de agencia (GERENTE en codigoPerfil). Total de puntos en el período (sin agrupación por mes).
    /// Si GERENTE: solo filas de gerente (no la lista de asesores); promedio puntos asesores mismo lugar + puntos del gerente; <c>numeroVendedores</c> = cantidad de asesores en el denominador.
    /// </summary>
    [GraphQLDescription("Detalle de incentivos Internacional: por vendedor o por gerente (según codigoPerfil); total de puntos en el período.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> GetDetalleIncentivosInternacional(
        [Service] IConsultarDetalleIncentivosInternacionalUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos por venta; upgrades: mismo plan con TipoParametro = UPGRADE e IdVentasPadre en venta.")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil del usuario (COMISIONA, GERENTE). Enviado por el API principal.")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes. Enviada por el API cuando el request incluye Gerentes.")] List<Guid>? idGerentes = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle Internacional agrupado por mes calendario: misma lógica de puntos que el detalle agregado (cuota, digitalización, upgrade),
    /// con imputación al mes de <c>FechaVenta</c> o de <c>CmpFechaPagada</c> según el tramo. Para informes con columnas por mes.
    /// </summary>
    [GraphQLDescription("Detalle Internacional por mes: puntos con lógica nueva (cuota/digitalización/upgrade), una fila por año-mes-vendedor o gerente.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorMesInfo>> GetDetalleIncentivosInternacionalPorMes(
        [Service] IConsultarDetalleIncentivosInternacionalPorMesUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos; upgrades: TipoParametro = UPGRADE.")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE).")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes.")] List<Guid>? idGerentes = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);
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
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos por venta; para upgrades usar el mismo plan con TipoParametro = UPGRADE y Valor = puntos por upgrade (IdVentasPadre no nulo).")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE).")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes.")] List<Guid>? idGerentes = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);
        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }

    /// <summary>
    /// Detalle de incentivos Internacional por persona ya agrupado: un registro por idVendedor/idGerente
    /// con detallePorPlan, totalPuntosGanados, totalPuntosDigitalizados (y numeroVendedores si es gerente).
    /// Con perfil GERENTE y un idGerente: <c>detallePorPlan</c> son solo ventas del gerente; <c>detallePorPlanVentasLugaresGerencia</c> agrega por lugares donde fue gerente.
    /// El orquestador solo llama a la regla una vez por registro.
    /// Contrato: como máximo un id en <c>idVendedores</c> o como máximo uno en <c>idGerentes</c> (sin <c>gerentesVendedores</c> en GraphQL).
    /// </summary>
    [GraphQLDescription("Detalle Internacional por persona: detallePorPlan y totales; si GERENTE con un idGerente, además detallePorPlanVentasLugaresGerencia (ventas en sus lugares de gerencia). Máx. un vendedor o un gerente.")]
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPersonaInfo>> GetDetalleIncentivosInternacionalPorPersona(
        [Service] IConsultarDetalleIncentivosInternacionalPorPersonaUseCase useCase,
        [GraphQLDescription("Identificador de la compañía (Guid).")] Guid idCompania,
        [GraphQLDescription("Inicio del período (inclusive).")] DateTime fechaInicio,
        [GraphQLDescription("Fin del período (exclusive).")] DateTime fechaFin,
        [GraphQLDescription("Filtrar por lista de vendedores (opcional).")] List<Guid>? idVendedores,
        [GraphQLDescription("Filtrar por lista de lugares (opcional).")] List<Guid>? idLugares,
        [GraphQLDescription("Lista desde BD: Parametro = plan_id (IdPlan), Valor = puntos por venta; upgrades: mismo plan con TipoParametro = UPGRADE (ventas con IdVentasPadre).")] List<ParametroIncentivoInput>? parametros,
        [GraphQLDescription("Código de perfil (COMISIONA, GERENTE).")] string? codigoPerfil = null,
        [GraphQLDescription("Lista de IDs de gerentes.")] List<Guid>? idGerentes = null,
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));
        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);

        if (DetalleInternacionalTrazas.Habilitada)
        {
            Console.WriteLine(
                $"[NEXSA_TRACE] GraphQL detalleIncentivosInternacionalPorPersona parametros={parametros?.Count ?? 0} " +
                $"filtro.Parametros={filtro.Parametros.Count}");
        }

        try
        {
            return await useCase.EjecutarAsync(filtro, cancellationToken);
        }
        catch (Exception ex)
        {
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] GraphQL detallePorPersona.ERROR {ex.GetType().Name}: {ex.Message}\n{ex}");
            throw;
        }
    }

    /// <summary>
    /// Detalle de incentivos Hunter: por vendedor (con/sin presupuesto) o por gerente (número de vendedores).
    /// Misma lógica de ventas que ResumenHunter; codigoPerfil e idGerentes determinan la forma de agregación (equipo vía ZonificacionVenta).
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
        CancellationToken cancellationToken = default)
    {
        var parametrosDominio = parametros?
            .Select(p => new ParametroIncentivoFiltro(p.Valor, p.Parametro, p.TipoParametro, p.CalculoExtra, p.Descripcion));

        var filtro = new FiltroVentasResumen(
            idCompania, fechaInicio, fechaFin,
            idVendedores, idLugares, parametrosDominio,
            codigoPerfil, idGerentes);

        return await useCase.EjecutarAsync(filtro, cancellationToken);
    }
}
