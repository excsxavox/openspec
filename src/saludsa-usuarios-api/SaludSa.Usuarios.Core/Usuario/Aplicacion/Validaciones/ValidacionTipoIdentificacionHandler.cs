using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida que el TIPO IDENTIFICACIÓN exista en el catálogo de tipos de identificación
/// </summary>
public class ValidacionTipoIdentificacionHandler : ValidacionHandlerBase
{
    private readonly HashSet<string> _tiposIdentificacionValidos;

    public ValidacionTipoIdentificacionHandler(HashSet<string> tiposIdentificacionValidos)
    {
        _tiposIdentificacionValidos = tiposIdentificacionValidos ?? throw new ArgumentNullException(nameof(tiposIdentificacionValidos));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.TipoIdentificacion))
            return; // Ya se validó en el handler de campos requeridos

        var tipoNormalizado = fila.TipoIdentificacion.Trim().ToUpperInvariant();

        // Normalizar a código estándar (CED, PAS, RUC)
        var codigoIdentificacion = tipoNormalizado switch
        {
            "CEDULA" or "CÉDULA" or "CED" => "CED",
            "PASAPORTE" or "PAS" => "PAS",
            "RUC" => "RUC",
            _ => tipoNormalizado // Si no coincide con ningún patrón, usar el valor original
        };

        if (!_tiposIdentificacionValidos.Contains(codigoIdentificacion, StringComparer.OrdinalIgnoreCase))
        {
            var tiposDisponibles = string.Join(", ", _tiposIdentificacionValidos.Take(10));
            errores.Add($"Fila {fila.NumeroFila}: El TIPO IDENTIFICACIÓN '{fila.TipoIdentificacion}' no es válido. " +
                       $"Tipos disponibles: {tiposDisponibles}...");
        }
    }
}
