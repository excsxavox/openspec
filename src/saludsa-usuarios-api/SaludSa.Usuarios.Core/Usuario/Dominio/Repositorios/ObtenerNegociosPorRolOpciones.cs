namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Opciones para consulta paginada de negocios por rol
/// </summary>
public record ObtenerNegociosPorRolOpciones(
    Guid IdTenantRaiz,
    Guid IdCodigoRol,
    int NumeroPagina,
    int TamanoPagina,
    string? NombreCompania = null  // Opcional - Filtro por nombre de compañía (RazonSocial)
);
