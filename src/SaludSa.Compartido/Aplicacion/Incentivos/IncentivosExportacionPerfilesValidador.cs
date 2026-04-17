using System.Globalization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Compartido.Aplicacion.Incentivos;

/// <summary>
/// Validación en borde del contrato <c>perfiles</c> para exportaciones e incentivos (lista no vacía, GUIDs válidos, códigos de rol permitidos).
/// </summary>
public static class IncentivosExportacionPerfilesValidador
{
    private const string CodigoVendedor = "VENDEDOR";
    private const string CodigoGerente = "GERENTE";
    private const string CodigoComisiona = "COMISIONA";
    private const char SeparadorRolComisiona = ',';

    /// <summary>
    /// Mensaje cuando falta el arreglo o está vacío.
    /// </summary>
    public const string MensajeContratoPerfilesRequerido =
        "Debe enviar 'perfiles': lista no vacía de objetos con 'idPerfil' (GUID Nexsa distinto de vacío) y 'codigoPerfil' " +
        "(VENDEDOR o GERENTE, o el mismo rol con COMISIONA, por ejemplo VENDEDOR,COMISIONA o GERENTE,COMISIONA).";

    /// <summary>
    /// Indica si la colección cumple el contrato; si no, devuelve un mensaje descriptivo (HTTP 400 / gRPC InvalidArgument).
    /// </summary>
    public static string? ObtenerMensajeErrorSiInvalido(IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfiles)
    {
        if (perfiles is null || perfiles.Count == 0)
            return MensajeContratoPerfilesRequerido;

        for (var i = 0; i < perfiles.Count; i++)
        {
            var item = perfiles[i];
            if (item.IdPerfil == Guid.Empty)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "En 'perfiles'[{0}]: 'idPerfil' debe ser un GUID distinto de vacío.",
                    i);
            }

            var codigo = item.CodigoPerfil?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(codigo))
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "En 'perfiles'[{0}]: 'codigoPerfil' es obligatorio.",
                    i);
            }

            if (!EsCodigoPerfilPermitido(codigo))
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "En 'perfiles'[{0}]: 'codigoPerfil' debe ser VENDEDOR, GERENTE, VENDEDOR,COMISIONA o GERENTE,COMISIONA (COMISIONA no es válido solo).",
                    i);
            }
        }

        return null;
    }

    /// <summary>
    /// Lanza <see cref="ArgumentException"/> si la colección no cumple el contrato.
    /// </summary>
    public static void AsegurarValidosOThrow(IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfiles)
    {
        var mensaje = ObtenerMensajeErrorSiInvalido(perfiles);
        if (mensaje is not null)
            throw new ArgumentException(mensaje);
    }

    private static bool EsCodigoPerfilPermitido(string codigo)
    {
        if (codigo.Equals(CodigoVendedor, StringComparison.Ordinal) ||
            codigo.Equals(CodigoGerente, StringComparison.Ordinal))
            return true;

        var idx = codigo.IndexOf(SeparadorRolComisiona, StringComparison.Ordinal);
        if (idx <= 0 || idx >= codigo.Length - 1)
            return false;

        var baseRol = codigo[..idx].Trim();
        var sufijo = codigo[(idx + 1)..].Trim();
        if (!sufijo.Equals(CodigoComisiona, StringComparison.Ordinal))
            return false;

        return baseRol.Equals(CodigoVendedor, StringComparison.Ordinal) ||
               baseRol.Equals(CodigoGerente, StringComparison.Ordinal);
    }
}
