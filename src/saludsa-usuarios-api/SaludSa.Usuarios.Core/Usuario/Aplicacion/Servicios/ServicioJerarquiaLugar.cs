using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;

/// <summary>
/// Implementación del servicio de aplicación para construir jerarquía de lugares
/// </summary>
public class ServicioJerarquiaLugar : IServicioJerarquiaLugar
{
    private readonly ILugarRepositorio _lugarRepositorio;

    public ServicioJerarquiaLugar(ILugarRepositorio lugarRepositorio)
    {
        _lugarRepositorio = lugarRepositorio;
    }

    public async Task<List<ILugarComponente>> ConstruirJerarquiaPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        // Obtener todas las lugares raíz de la compañía
        var lugaresRaiz = await _lugarRepositorio.ObtenerRaicesPorCompaniaAsync(idCompania, cancellationToken);

        if (lugaresRaiz.Count == 0)
        {
            return new List<ILugarComponente>();
        }

        // Obtener todas las lugares de la compañía para construir el árbol completo
        var todosLosLugares = await _lugarRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);

        // Construir la jerarquía para cada raíz
        var resultado = new List<ILugarComponente>();

        foreach (var lugarRaiz in lugaresRaiz)
        {
            var componenteRaiz = await ConstruirComponenteDesdeLugarAsync(lugarRaiz, todosLosLugares, cancellationToken);
            resultado.Add(componenteRaiz);
        }

        return resultado;
    }

    public async Task<ILugarComponente> ConstruirJerarquiaDesdeLugarAsync(Guid idLugarRaiz, CancellationToken cancellationToken = default)
    {
        var lugarRaiz = await _lugarRepositorio.ObtenerPorIdAsync(idLugarRaiz, cancellationToken);
        
        if (lugarRaiz == null)
        {
            throw new InvalidOperationException($"No se encontró el lugar con ID: {idLugarRaiz}");
        }

        if (!lugarRaiz.Activo)
        {
            throw new InvalidOperationException($"El lugar con ID {idLugarRaiz} no está activo");
        }

        // Obtener todas las lugares de la compañía para construir el árbol completo
        var todosLosLugares = await _lugarRepositorio.ObtenerPorCompaniaAsync(lugarRaiz.IdCompania, cancellationToken);

        return await ConstruirComponenteDesdeLugarAsync(lugarRaiz, todosLosLugares, cancellationToken);
    }

    private static async Task<ILugarComponente> ConstruirComponenteDesdeLugarAsync(
        Lugar lugar,
        List<Lugar> todosLosLugares,
        CancellationToken cancellationToken)
    {
        // Obtener los hijos directos de este lugar
        var hijosDirectos = todosLosLugares
            .Where(l => l.IdLugarPadre == lugar.IdLugar && l.Activo)
            .OrderBy(l => l.NombreLugar)
            .ToList();

        // Si no tiene hijos, es una hoja
        if (hijosDirectos.Count == 0)
        {
            return new LugarHoja(
                lugar.IdLugar,
                lugar.IdCompania,
                lugar.IdZona,
                lugar.IdLugarPadre,
                lugar.CodigoLugar,
                lugar.NombreLugar,
                lugar.Activo,
                lugar.IdAffinity);
        }

        // Si tiene hijos, es un composite
        var composite = new LugarComposite(
            lugar.IdLugar,
            lugar.IdCompania,
            lugar.IdZona,
            lugar.IdLugarPadre,
            lugar.CodigoLugar,
            lugar.NombreLugar,
            lugar.Activo,
            lugar.IdAffinity);

        // Construir recursivamente los hijos
        foreach (var hijo in hijosDirectos)
        {
            var componenteHijo = await ConstruirComponenteDesdeLugarAsync(hijo, todosLosLugares, cancellationToken);
            composite.AgregarHijo(componenteHijo);
        }

        return composite;
    }
}
