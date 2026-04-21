using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Aplicacion.Contratos;

/// <summary>
/// Elemento de la colección <c>perfiles</c> en exportaciones e incentivos (HTTP y gRPC): identificador Nexsa y código de rol base.
/// </summary>
public sealed class PerfilIncentivoExportacionEntrada
{
    /// <summary>
    /// Identificador del perfil Nexsa.
    /// </summary>
    [JsonPropertyName("idPerfil")]
    public Guid IdPerfil { get; set; }

    /// <summary>
    /// Rol base <c>VENDEDOR</c> o <c>GERENTE</c>, o el mismo rol seguido de <c>|COMISIONA</c> (p. ej. <c>VENDEDOR|COMISIONA</c>).
    /// </summary>
    [JsonPropertyName("codigoPerfil")]
    public string? CodigoPerfil { get; set; }
}
