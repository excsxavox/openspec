namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Par id/código de perfil Nexsa dentro de la huella de caché por lista mensual de incentivos por puntos.
/// </summary>
public sealed record IncentivosPuntosListaMesHuellaPerfil(Guid IdPerfil, string? CodigoPerfil);
