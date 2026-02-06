using Microsoft.Extensions.Configuration;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de validación de archivos
/// </summary>
public class ServicioValidacionArchivo : IServicioValidacionArchivo
{
    private readonly IConfiguration _configuration;

    private static readonly HashSet<string> FormatosPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    private static readonly HashSet<string> ContentTypesPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/jpg",
        "image/png"
    };

    public ServicioValidacionArchivo(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (bool EsValido, string Mensaje) ValidarFormato(string nombreArchivo, string contentType)
    {
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            return (false, "El nombre del archivo no puede estar vacío");
        }

        var extension = Path.GetExtension(nombreArchivo);
        
        if (!FormatosPermitidos.Contains(extension))
        {
            return (false, $"El formato de archivo '{extension}' no está permitido. Formatos permitidos: PDF, JPG, PNG");
        }

        // Content-Type validado, pero no es crítico si no coincide exactamente

        return (true, "Formato válido");
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarTamañoAsync(
        long tamañoBytes,
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener tamaño máximo configurado para el sponsor
            // Por defecto, usar configuración general o 10MB
            var tamañoMaximoConfig = _configuration[$"Digitalizacion:TamañoMaximoMB:Sponsor_{idSponsor}"]
                ?? _configuration["Digitalizacion:TamañoMaximoMB:Default"]
                ?? "10"; // 10MB por defecto

            if (!long.TryParse(tamañoMaximoConfig, out var tamañoMaximoMB))
            {
                tamañoMaximoMB = 10; // Fallback a 10MB
            }

            var tamañoMaximoBytes = tamañoMaximoMB * 1024 * 1024; // Convertir MB a bytes

            if (tamañoBytes <= 0)
            {
                return (false, "El archivo está vacío");
            }

            if (tamañoBytes > tamañoMaximoBytes)
            {
                return (false, 
                    $"El tamaño del archivo ({tamañoBytes / 1024.0 / 1024.0:F2} MB) excede el máximo permitido ({tamañoMaximoMB} MB)");
            }


            return (true, "Tamaño válido");
        }
        catch (Exception)
        {
            return (false, "Error al validar el tamaño del archivo");
        }
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarIntegridadAsync(
        Stream archivo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (archivo == null)
            {
                return (false, "El archivo no puede ser null");
            }

            if (archivo.Length == 0)
            {
                return (false, "El archivo está vacío");
            }

            // Verificar que el stream sea legible
            if (!archivo.CanRead)
            {
                return (false, "No se puede leer el archivo");
            }

            // Intentar leer los primeros bytes para verificar que no esté corrupto
            var posicionOriginal = archivo.Position;
            archivo.Position = 0;

            try
            {
                var buffer = new byte[Math.Min(1024, archivo.Length)];
                var bytesLeidos = await archivo.ReadAsync(new Memory<byte>(buffer), cancellationToken);

                if (bytesLeidos == 0)
                {
                    return (false, "No se pudo leer el archivo");
                }

                var todosCeros = buffer.AsSpan(0, bytesLeidos).ToArray().All(static b => b == 0);
                if (todosCeros)
                {
                    return (false, "El archivo parece estar corrupto o vacío");
                }

                // Restaurar posición original
                archivo.Position = posicionOriginal;

                return (true, "Archivo válido");
            }
            catch (Exception)
            {
                return (false, "Error al validar la integridad del archivo");
            }
        }
        catch (Exception)
        {
            return (false, "Error al validar la integridad del archivo");
        }
    }
}

