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
        // OPTIMIZACIÓN: Usar consulta LINQ recursiva que ya trae toda la jerarquía ordenada por nivel
        // Sin filtro por rol (null) para obtener toda la jerarquía
        var jerarquiaOrdenada = await _companiaNegocioRepositorio.ObtenerJerarquiaCompletaRecursivaAsync(idCompaniaRaiz, null, cancellationToken);
        
        if (jerarquiaOrdenada.Count == 0)
        {
            throw new InvalidOperationException($"No se encontró la relación de negocio (tenant) con ID: {idCompaniaRaiz}");
        }

        // El primer registro es siempre la raíz (nivel 0)
        var raizDto = jerarquiaOrdenada[0];
        
        if (raizDto.Nivel != 0)
        {
            throw new InvalidOperationException($"El primer registro no es la raíz (nivel: {raizDto.Nivel})");
        }

        // Si solo hay un registro (la raíz), es una hoja
        if (jerarquiaOrdenada.Count == 1)
        {
            return new CompaniaHoja(
                raizDto.CompaniaIdCompania,
                raizDto.CodigoCompania ?? string.Empty,
                raizDto.RazonSocial);
        }

        // Crear el composite raíz
        var raizComposite = new CompaniaComposite(
            raizDto.CompaniaIdCompania,
            raizDto.CodigoCompania ?? string.Empty,
            raizDto.RazonSocial);

        // Construir la jerarquía desde los datos ordenados por nivel
        // Usar un diccionario para mapear IdTenant -> Composite/Hoja ya creado
        var componentesPorTenant = new Dictionary<Guid, ICompaniaComponente>
        {
            { raizDto.IdTenant, raizComposite }
        };

        // Procesar los registros en orden (ya vienen ordenados por nivel)
        // Empezar desde el índice 1 porque el índice 0 es la raíz
        for (int i = 1; i < jerarquiaOrdenada.Count; i++)
        {
            var dto = jerarquiaOrdenada[i];
            
            // Crear el componente (hoja o composite)
            ICompaniaComponente componente;
            
            // Verificar si este tenant tiene hijos (si hay algún registro con IdCompaniaRelacionada = este IdTenant)
            bool tieneHijos = jerarquiaOrdenada.Any(r => r.IdCompaniaRelacionada == dto.IdTenant);
            
            if (tieneHijos)
            {
                componente = new CompaniaComposite(
                    dto.CompaniaIdCompania,
                    dto.CodigoCompania ?? string.Empty,
                    dto.RazonSocial);
            }
            else
            {
                componente = new CompaniaHoja(
                    dto.CompaniaIdCompania,
                    dto.CodigoCompania ?? string.Empty,
                    dto.RazonSocial);
            }

            componentesPorTenant[dto.IdTenant] = componente;

            // Agregar al padre correspondiente
            if (dto.IdCompaniaRelacionada.HasValue)
            {
                if (componentesPorTenant.TryGetValue(dto.IdCompaniaRelacionada.Value, out var padre) &&
                    padre is CompaniaComposite compositePadre)
                {
                    compositePadre.AgregarHijo(componente);
                }
            }
        }

        return raizComposite;
    }

}

