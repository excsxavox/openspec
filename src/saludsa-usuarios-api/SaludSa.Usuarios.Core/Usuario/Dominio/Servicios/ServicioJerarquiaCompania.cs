using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Implementación del servicio de dominio para construir jerarquía de compañías
/// La jerarquía se construye directamente desde CompaniaNegocio sin necesidad de JerarquiaRol
/// </summary>
public class ServicioJerarquiaCompania : IServicioJerarquiaCompania
{
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ServicioJerarquiaCompania(
        ICompaniaRepositorio companiaRepositorio,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaRepositorio = companiaRepositorio;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
    }

    public async Task<ICompaniaComponente> ConstruirJerarquiaAsync(Guid idCompaniaRaiz, CancellationToken cancellationToken = default)
    {
        // NOTA: El parámetro idCompaniaRaiz es realmente un IdTenant
        // Cargar toda la jerarquía de una vez para evitar el problema N+1
        var jerarquiaCompleta = await _companiaNegocioRepositorio.ObtenerJerarquiaCompletaAsync(idCompaniaRaiz, cancellationToken);
        
        if (!jerarquiaCompleta.TryGetValue(idCompaniaRaiz, out var raizData))
        {
            throw new InvalidOperationException($"No se encontró la relación de negocio (tenant) con ID: {idCompaniaRaiz}");
        }

        var (negocioRaiz, companiaRaiz) = raizData;

        // Obtener los hijos directos del tenant raíz
        var hijosDirectos = jerarquiaCompleta.Values
            .Where(kvp => kvp.Negocio.IdCompaniaRelacionada == idCompaniaRaiz)
            .ToList();

        if (hijosDirectos.Count == 0)
        {
            // Si no tiene negocios relacionados, es una hoja
            return new CompaniaHoja(companiaRaiz.IdCompania, companiaRaiz.CodigoCompania, companiaRaiz.RazonSocial);
        }

        // Crear el composite raíz
        var raizComposite = new CompaniaComposite(
            companiaRaiz.IdCompania,
            companiaRaiz.CodigoCompania,
            companiaRaiz.RazonSocial);

        // Construir la jerarquía en memoria usando los datos ya cargados
        var tenantsProcesados = new HashSet<Guid> { idCompaniaRaiz };
        
        foreach (var hijoData in hijosDirectos)
        {
            ConstruirJerarquiaDesdeTenantEnMemoria(
                hijoData.Negocio.IdTenant,
                raizComposite,
                jerarquiaCompleta,
                tenantsProcesados);
        }

        return raizComposite;
    }

    private void ConstruirJerarquiaDesdeTenantEnMemoria(
        Guid idTenant,
        CompaniaComposite padreComposite,
        Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)> jerarquiaCompleta,
        HashSet<Guid> tenantsProcesados)
    {
        // Evitar ciclos infinitos
        if (tenantsProcesados.Contains(idTenant))
        {
            return;
        }

        tenantsProcesados.Add(idTenant);

        if (!jerarquiaCompleta.TryGetValue(idTenant, out var datos))
        {
            return;
        }

        var (negocio, compania) = datos;

        // Buscar los hijos directos de este tenant en los datos ya cargados
        var hijosDirectos = jerarquiaCompleta.Values
            .Where(kvp => kvp.Negocio.IdCompaniaRelacionada == idTenant)
            .ToList();

        if (hijosDirectos.Count > 0)
        {
            // Crear un composite para la compañía
            var hijoComposite = new CompaniaComposite(
                compania.IdCompania,
                compania.CodigoCompania,
                compania.RazonSocial);

            padreComposite.AgregarHijo(hijoComposite);

            // Construir recursivamente desde los tenants relacionados (en memoria)
            foreach (var hijoData in hijosDirectos)
            {
                ConstruirJerarquiaDesdeTenantEnMemoria(
                    hijoData.Negocio.IdTenant,
                    hijoComposite,
                    jerarquiaCompleta,
                    tenantsProcesados);
            }
        }
        else
        {
            // Es una hoja
            var hoja = new CompaniaHoja(
                compania.IdCompania,
                compania.CodigoCompania,
                compania.RazonSocial);
            padreComposite.AgregarHijo(hoja);
        }
    }
}

