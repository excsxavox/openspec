using HotChocolate;

namespace SaludSa.IncentivoFunction.Function.GraphQL;

/// <summary>
/// Tipo input de GraphQL para un gerente y la lista de vendedores que comisionan bajo ese gerente.
/// El API principal construye esta lista (vía gRPC a usuarios) y la envía en el contexto cuando el request incluye Gerentes no vacío.
/// </summary>
public class GerenteVendedoresInput
{
    /// <summary>
    /// Identificador del gerente.
    /// </summary>
    [GraphQLDescription("Identificador del gerente (UUID).")]
    public Guid IdGerente { get; set; }

    /// <summary>
    /// Lista de identificadores de vendedores que comisionan bajo ese gerente (mismo lugar + perfil COMISIONA).
    /// </summary>
    [GraphQLDescription("Lista de IDs de vendedores bajo ese gerente (mismo lugar + COMISIONA).")]
    public List<Guid>? Vendedores { get; set; }
}
