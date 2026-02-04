using System.Text.RegularExpressions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Interface para handlers de validación (Chain of Responsibility)
/// </summary>
public interface IValidacionHandler
{
    /// <summary>
    /// Establece el siguiente handler en la cadena
    /// </summary>
    IValidacionHandler SetNext(IValidacionHandler handler);

    /// <summary>
    /// Valida la fila y pasa al siguiente handler si es válida
    /// </summary>
    ResultadoValidacionFila Validar(FilaCargaMasivaDto fila, List<string> erroresAcumulados);
}

/// <summary>
/// Handler base abstracto para validaciones
/// </summary>
public abstract class ValidacionHandlerBase : IValidacionHandler
{
    private IValidacionHandler? _nextHandler;

    public IValidacionHandler SetNext(IValidacionHandler handler)
    {
        _nextHandler = handler;
        return handler;
    }

    public virtual ResultadoValidacionFila Validar(FilaCargaMasivaDto fila, List<string> erroresAcumulados)
    {
        var errores = new List<string>(erroresAcumulados);

        // Ejecutar validación específica del handler
        ValidarEspecifico(fila, errores);

        // Si hay errores, retornar inmediatamente
        if (errores.Count > erroresAcumulados.Count)
        {
            return new ResultadoValidacionFila(fila.NumeroFila, false, errores);
        }

        // Pasar al siguiente handler si existe
        if (_nextHandler != null)
        {
            return _nextHandler.Validar(fila, errores);
        }

        // Si no hay más handlers y no hay errores, la fila es válida
        return new ResultadoValidacionFila(fila.NumeroFila, true, errores);
    }

    /// <summary>
    /// Método abstracto que cada handler debe implementar
    /// </summary>
    protected abstract void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores);
}

/// <summary>
/// Valida que los campos requeridos no estén vacíos
/// Los campos de jerarquía y zonificación son opcionales si la compañía no tiene zonas/lugares asignados
/// </summary>
public class ValidacionCamposRequeridosHandler : ValidacionHandlerBase
{
    private readonly bool _tieneZonasDisponibles;
    private readonly bool _tieneLugaresDisponibles;

    /// <summary>
    /// Constructor que permite indicar si hay zonas y lugares disponibles para la compañía
    /// </summary>
    /// <param name="tieneZonasDisponibles">Indica si la compañía tiene zonas asignadas</param>
    /// <param name="tieneLugaresDisponibles">Indica si la compañía tiene lugares asignados</param>
    public ValidacionCamposRequeridosHandler(
        bool tieneZonasDisponibles = false,
        bool tieneLugaresDisponibles = false)
    {
        _tieneZonasDisponibles = tieneZonasDisponibles;
        _tieneLugaresDisponibles = tieneLugaresDisponibles;
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Nombres))
            errores.Add($"Fila {fila.NumeroFila}: El campo NOMBRES* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Apellidos))
            errores.Add($"Fila {fila.NumeroFila}: El campo APELLIDOS* es requerido");

        if (string.IsNullOrWhiteSpace(fila.TipoIdentificacion))
            errores.Add($"Fila {fila.NumeroFila}: El campo TIPO IDENTIFICACIÓN* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            errores.Add($"Fila {fila.NumeroFila}: El campo IDENTIFICACIÓN* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Email))
            errores.Add($"Fila {fila.NumeroFila}: El campo EMAIL* es requerido");

        if (!fila.IdPerfil.HasValue || fila.IdPerfil.Value == Guid.Empty)
            errores.Add($"Fila {fila.NumeroFila}: El campo IDPERFIL* es requerido");

        // Solo validar jerarquía si la compañía tiene zonas asignadas
        if (_tieneZonasDisponibles && (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty))
        {
            errores.Add($"Fila {fila.NumeroFila}: El campo ID JERARQUÍA* es requerido porque la compañía tiene zonas asignadas");
        }

        // Solo validar zonificación si la compañía tiene lugares asignados
        if (_tieneLugaresDisponibles && (fila.IdsLugares == null || fila.IdsLugares.Count == 0))
        {
            errores.Add($"Fila {fila.NumeroFila}: Al menos un campo de ZONIFICACIÓN* (ID de lugar) es requerido porque la compañía tiene lugares asignados");
        }
    }
}

/// <summary>
/// Valida que no se ingresen caracteres especiales en Nombres, Apellidos, Identificación (PAS) y Código de usuario.
/// Nombres y Apellidos: solo letras (incl. tildes y ñ), espacios, guión y apóstrofe.
/// Identificación (pasaporte): solo letras y números.
/// Código de usuario: solo letras, números, guión bajo y guión.
/// </summary>
public partial class ValidacionCaracteresEspecialesHandler : ValidacionHandlerBase
{
    /// <summary>Letras (Unicode), espacios, guión, apóstrofe. Sin números ni símbolos.</summary>
    [GeneratedRegex(@"^[\p{L}\s\-']+$", RegexOptions.Compiled)]
    private static partial Regex SoloLetrasEspaciosGuionApostrofe();

    /// <summary>Solo letras y números (pasaporte).</summary>
    [GeneratedRegex(@"^[a-zA-Z0-9]+$", RegexOptions.Compiled)]
    private static partial Regex SoloLetrasYNumeros();

    /// <summary>Alfanumérico, guión bajo y guión (código de usuario).</summary>
    [GeneratedRegex(@"^[a-zA-Z0-9_\-]*$", RegexOptions.Compiled)]
    private static partial Regex SoloAlfanumericoGuion();

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!string.IsNullOrWhiteSpace(fila.Nombres) && !SoloLetrasEspaciosGuionApostrofe().IsMatch(fila.Nombres.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: NOMBRES no debe contener caracteres especiales ni números. Solo letras, espacios, guión (-) y apóstrofe (').");
        }

        if (!string.IsNullOrWhiteSpace(fila.Apellidos) && !SoloLetrasEspaciosGuionApostrofe().IsMatch(fila.Apellidos.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: APELLIDOS no debe contener caracteres especiales ni números. Solo letras, espacios, guión (-) y apóstrofe (').");
        }

        var tipoIdentificacion = fila.TipoIdentificacion?.Trim().ToUpperInvariant() ?? string.Empty;
        var esPasaporte = tipoIdentificacion == "PASAPORTE" || tipoIdentificacion == "PAS";
        if (esPasaporte && !string.IsNullOrWhiteSpace(fila.Identificacion) && !SoloLetrasYNumeros().IsMatch(fila.Identificacion.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: IDENTIFICACIÓN (pasaporte) no debe contener caracteres especiales. Solo letras y números.");
        }

        if (!string.IsNullOrWhiteSpace(fila.CodUsuario) && !SoloAlfanumericoGuion().IsMatch(fila.CodUsuario.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: CÓDIGO DE USUARIO no debe contener caracteres especiales. Solo letras, números, guión (-) y guión bajo (_).");
        }
    }
}

/// <summary>
/// Valida el número de dígitos de la identificación según el tipo: cédula (10 dígitos) y RUC (13 dígitos).
/// </summary>
public class ValidacionDigitosCedulaHandler : ValidacionHandlerBase
{
    private const int DigitosCedulaEcuador = 10;
    private const int DigitosRucEcuador = 13;

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            return; // Ya se validó en el handler anterior

        var tipoNormalizado = fila.TipoIdentificacion?.Trim().ToUpperInvariant() ?? string.Empty;
        var esCedula = tipoNormalizado == "CEDULA" || tipoNormalizado == "CÉDULA" || tipoNormalizado == "CED";
        var esRuc = tipoNormalizado == "RUC";

        // Cédula y RUC deben contener solo números
        if ((esCedula || esRuc) && !fila.Identificacion.All(char.IsDigit))
        {
            errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN debe contener solo números para {(esCedula ? "CÉDULA" : "RUC")}.");
            return;
        }

        if (esCedula && fila.Identificacion.Length != DigitosCedulaEcuador)
        {
            errores.Add($"Fila {fila.NumeroFila}: La CÉDULA debe tener {DigitosCedulaEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
            return;
        }

        if (esRuc && fila.Identificacion.Length != DigitosRucEcuador)
        {
            errores.Add($"Fila {fila.NumeroFila}: El RUC debe tener {DigitosRucEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
        }
    }
}

/// <summary>
/// Valida el formato del email
/// </summary>
public class ValidacionEmailHandler : ValidacionHandlerBase
{
    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Email))
            return; // Ya se validó en el handler anterior

        try
        {
            var email = new System.Net.Mail.MailAddress(fila.Email);
            if (email.Address != fila.Email)
            {
                errores.Add($"Fila {fila.NumeroFila}: El formato del EMAIL no es válido: {fila.Email}");
            }
        }
        catch
        {
            errores.Add($"Fila {fila.NumeroFila}: El formato del EMAIL no es válido: {fila.Email}");
        }
    }
}
/// <summary>
/// Valida duplicados de email y cédula dentro del archivo Excel
/// </summary>
public class ValidacionDuplicadosHandler : ValidacionHandlerBase
{
    private readonly Dictionary<string, List<int>> _emailsPorFila;
    private readonly Dictionary<string, List<int>> _cedulasPorFila;

    public ValidacionDuplicadosHandler(
        Dictionary<string, List<int>> emailsPorFila,
        Dictionary<string, List<int>> cedulasPorFila)
    {
        _emailsPorFila = emailsPorFila ?? throw new ArgumentNullException(nameof(emailsPorFila));
        _cedulasPorFila = cedulasPorFila ?? throw new ArgumentNullException(nameof(cedulasPorFila));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        // Validar email duplicado
        if (!string.IsNullOrWhiteSpace(fila.Email))
        {
            var emailNormalizado = fila.Email.Trim().ToLowerInvariant();
            if (_emailsPorFila.TryGetValue(emailNormalizado, out var filasConEmail) && filasConEmail.Count > 1)
            {
                var otrasFilas = filasConEmail.Where(f => f != fila.NumeroFila).ToList();
                errores.Add($"Fila {fila.NumeroFila}: El EMAIL '{fila.Email}' está duplicado en las filas: {string.Join(", ", otrasFilas)}");
            }
        }

        // Validar cédula duplicada
        if (!string.IsNullOrWhiteSpace(fila.Identificacion))
        {
            var identificacionNormalizada = fila.Identificacion.Trim();
            if (_cedulasPorFila.TryGetValue(identificacionNormalizada, out var filasConCedula) && filasConCedula.Count > 1)
            {
                var otrasFilas = filasConCedula.Where(f => f != fila.NumeroFila).ToList();
                errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN '{fila.Identificacion}' está duplicada en las filas: {string.Join(", ", otrasFilas)}");
            }
        }
    }
}

/// <summary>
/// Valida códigos contra catálogos (placeholder - implementar según necesidad)
/// </summary>
public class ValidacionCatalogosHandler : ValidacionHandlerBase
{
    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        // Pendiente de implementación según necesidad
    }
}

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

/// <summary>
/// Valida que el ID JERARQUÍA exista en las zonas disponibles de la compañía
/// </summary>
public class ValidacionJerarquiaZonaHandler : ValidacionHandlerBase
{
    private readonly Dictionary<Guid, int> _nivelesPorIdZona; // Diccionario de ID de zona -> nivel

    public ValidacionJerarquiaZonaHandler(
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        _nivelesPorIdZona = nivelesPorIdZona ?? throw new ArgumentNullException(nameof(nivelesPorIdZona));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty)
            return; // Ya se validó en el handler de campos requeridos

        // Validar que el ID de zona existe en las zonas disponibles
        if (!_nivelesPorIdZona.ContainsKey(fila.IdJerarquia.Value))
        {
            errores.Add($"Fila {fila.NumeroFila}: El ID JERARQUÍA '{fila.IdJerarquia.Value}' no existe en las zonas disponibles de la compañía.");
        }
    }
}

/// <summary>
/// Valida que la zonificación enviada corresponda exactamente a la jerarquía seleccionada:
/// Si JERARQUÍA = región: debe enviar exactamente 1 campo (COD. REGIÓN).
/// Si JERARQUÍA = zona: debe enviar 2 campos (COD. REGIÓN + COD. ZONA).
/// Si JERARQUÍA = agencia: debe enviar 3 campos (COD. REGIÓN + COD. ZONA + COD. AGENCIA).
/// Y así para todos los niveles. Valida que cada ID exista en la compañía y que formen cadena padre-hijo.
/// </summary>
public class ValidacionZonificacionLugaresHandler : ValidacionHandlerBase
{
    private readonly Dictionary<Guid, JerarquiaLugarDto> _lugaresPorId;
    private readonly Dictionary<Guid, int> _nivelesPorIdZona;

    public ValidacionZonificacionLugaresHandler(
        Dictionary<Guid, JerarquiaLugarDto> lugaresPorId,
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        _lugaresPorId = lugaresPorId ?? throw new ArgumentNullException(nameof(lugaresPorId));
        _nivelesPorIdZona = nivelesPorIdZona ?? throw new ArgumentNullException(nameof(nivelesPorIdZona));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty)
            return; // Ya se validó en el handler de campos requeridos

        if (fila.IdsLugares == null || fila.IdsLugares.Count == 0)
            return; // Ya se validó en el handler de campos requeridos

        var nivel = ObtenerNivelJerarquia(fila.IdJerarquia.Value);
        if (!nivel.HasValue)
            return; // Esta validación ya se hizo en ValidacionJerarquiaZonaHandler

        // La zonificación debe corresponder exactamente a la jerarquía seleccionada:
        // REGIÓN = 1 campo (COD. REGIÓN), ZONA = 2 campos (COD. REGIÓN + COD. ZONA), AGENCIA = 3, etc.
        var nivelesRequeridos = nivel.Value;
        if (fila.IdsLugares.Count != nivelesRequeridos)
        {
            errores.Add($"Fila {fila.NumeroFila}: Según la jerarquía seleccionada debe enviar exactamente {nivelesRequeridos} campo(s) de zonificación (ej: REGIÓN=1, ZONA=2, AGENCIA=3). Encontrado: {fila.IdsLugares.Count}.");
            return;
        }

        // Validar que los IDs formen la cadena padre-hijo correspondiente a la zonificación
        ValidarJerarquiaLugaresDinamica(fila, nivelesRequeridos, errores);
    }

    private int? ObtenerNivelJerarquia(Guid idJerarquia)
    {
        if (_nivelesPorIdZona.TryGetValue(idJerarquia, out var nivel))
            return nivel;

        return null;
    }

    /// <summary>
    /// Valida la jerarquía de lugares: primer nivel = raíz, cada siguiente = hijo del anterior (zonificación correspondiente a la jerarquía).
    /// </summary>
    private void ValidarJerarquiaLugaresDinamica(FilaCargaMasivaDto fila, int nivelesRequeridos, List<string> errores)
    {
        JerarquiaLugarDto? lugarPadre = null;

        for (int i = 0; i < nivelesRequeridos && i < fila.IdsLugares.Count; i++)
        {
            var idLugar = fila.IdsLugares[i];
            var numeroNivel = i + 1;

            // Validar que el lugar existe por GUID
            if (!_lugaresPorId.TryGetValue(idLugar, out var lugarActual))
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' no existe en los lugares disponibles de la compañía.");
                return; // No tiene sentido continuar si el lugar no existe
            }

            // Validar que el primer nivel sea un lugar raíz (sin padre)
            if (i == 0 && lugarActual.IdLugarPadre.HasValue)
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' debe ser un lugar raíz (sin padre), pero tiene padre.");
                return;
            }
            
            // Validar que cada nivel siguiente sea hijo del anterior
            if (i > 0 && (!lugarActual.IdLugarPadre.HasValue || lugarActual.IdLugarPadre.Value != lugarPadre!.IdLugar))
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' debe ser hijo directo del ID de lugar ZONIFICACIÓN NIVEL {i} '{fila.IdsLugares[i - 1]}'.");
                return;
            }

            lugarPadre = lugarActual;
        }
    }
}