namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Conteo de filas ventas + primera cuota CUB agrupadas por zona (tras filtro por criterios de zona del periodo).
/// </summary>
/// <param name="IdZona">Identificador de zona en Usuarios; <see cref="Guid.Empty"/> si el lugar no tiene zona resuelta.</param>
/// <param name="NombreZona">Etiqueta para UI (ruta jerárquica o nombre).</param>
/// <param name="Cantidad">Número de filas CUB en esa zona.</param>
public record VentasPrimeraCuotaCubPorZonaConteoLectura(Guid IdZona, string? NombreZona, int Cantidad);
