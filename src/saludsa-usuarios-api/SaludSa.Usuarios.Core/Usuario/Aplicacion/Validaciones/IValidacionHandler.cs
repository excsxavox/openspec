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
/// </summary>
public class ValidacionCamposRequeridosHandler : ValidacionHandlerBase
{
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

        if (string.IsNullOrWhiteSpace(fila.Jerarquia))
            errores.Add($"Fila {fila.NumeroFila}: El campo JERARQUÍA* es requerido");

        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
            errores.Add($"Fila {fila.NumeroFila}: El campo COD. ZONIFICACIÓN NIVEL 1* es requerido");
    }
}

/// <summary>
/// Valida el número de dígitos de la cédula
/// </summary>
public class ValidacionDigitosCedulaHandler : ValidacionHandlerBase
{
    private const int DigitosCedulaEcuador = 10;

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            return; // Ya se validó en el handler anterior

        // Validar que sea numérico
        if (!fila.Identificacion.All(char.IsDigit))
        {
            errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN debe contener solo números");
            return;
        }

        // Validar número de dígitos según tipo de identificación
        if ((fila.TipoIdentificacion?.ToUpper() == "CEDULA" || 
             fila.TipoIdentificacion?.ToUpper() == "CÉDULA") &&
            fila.Identificacion.Length != DigitosCedulaEcuador)
        {
            errores.Add($"Fila {fila.NumeroFila}: La CÉDULA debe tener {DigitosCedulaEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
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
/// Valida que la JERARQUÍA exista en las zonas disponibles de la compañía
/// </summary>
public class ValidacionJerarquiaZonaHandler : ValidacionHandlerBase
{
    private readonly HashSet<string> _tiposZonaDisponibles;
    private readonly HashSet<string> _nombresZonaDisponibles;

    public ValidacionJerarquiaZonaHandler(
        HashSet<string> tiposZonaDisponibles,
        HashSet<string> nombresZonaDisponibles)
    {
        _tiposZonaDisponibles = tiposZonaDisponibles ?? throw new ArgumentNullException(nameof(tiposZonaDisponibles));
        _nombresZonaDisponibles = nombresZonaDisponibles ?? throw new ArgumentNullException(nameof(nombresZonaDisponibles));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Jerarquia))
            return; // Ya se validó en el handler de campos requeridos

        var jerarquiaNormalizada = fila.Jerarquia.Trim();

        // Validar contra tipos de zona y nombres de zona disponibles
        var existeTipoZona = _tiposZonaDisponibles.Contains(jerarquiaNormalizada, StringComparer.OrdinalIgnoreCase);
        var existeNombreZona = _nombresZonaDisponibles.Contains(jerarquiaNormalizada, StringComparer.OrdinalIgnoreCase);

        if (!existeTipoZona && !existeNombreZona)
        {
            var tiposDisponibles = string.Join(", ", _tiposZonaDisponibles.Take(10));
            var nombresDisponibles = string.Join(", ", _nombresZonaDisponibles.Take(10));
            errores.Add($"Fila {fila.NumeroFila}: La JERARQUÍA '{fila.Jerarquia}' no existe en las zonas disponibles de la compañía. " +
                       $"Tipos disponibles: {tiposDisponibles}... Nombres disponibles: {nombresDisponibles}...");
        }
    }
}

/// <summary>
/// Valida que los códigos de zonificación formen una jerarquía válida de lugares
/// y que sean obligatorios según el nivel de la jerarquía seleccionada
/// NIVEL 1 = lugar raíz (sin padre), NIVEL 2 = hijo de NIVEL 1, etc.
/// </summary>
public class ValidacionZonificacionLugaresHandler : ValidacionHandlerBase
{
    private static readonly int[] NivelesSolo4 = { 4 };
    private static readonly int[] Niveles3Y4 = { 3, 4 };
    private static readonly int[] Niveles2A4 = { 2, 3, 4 };

    private readonly Dictionary<string, JerarquiaLugarDto> _lugaresPorCodigo;
    private readonly Dictionary<string, int> _nivelesPorTipoZona;
    private readonly Dictionary<string, int> _nivelesPorNombreZona;

    public ValidacionZonificacionLugaresHandler(
        Dictionary<string, JerarquiaLugarDto> lugaresPorCodigo,
        Dictionary<string, int> nivelesPorTipoZona,
        Dictionary<string, int> nivelesPorNombreZona)
    {
        _lugaresPorCodigo = lugaresPorCodigo ?? throw new ArgumentNullException(nameof(lugaresPorCodigo));
        _nivelesPorTipoZona = nivelesPorTipoZona ?? throw new ArgumentNullException(nameof(nivelesPorTipoZona));
        _nivelesPorNombreZona = nivelesPorNombreZona ?? throw new ArgumentNullException(nameof(nivelesPorNombreZona));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Jerarquia))
            return; // Ya se validó en el handler de campos requeridos

        var nivel = ObtenerNivelJerarquia(fila.Jerarquia);
        if (!nivel.HasValue)
            return; // Esta validación ya se hizo en ValidacionJerarquiaZonaHandler

        var lugarNivel1 = ValidarNivel1(fila, errores);
        if (lugarNivel1 == null)
            return; // Si falla NIVEL 1, no tiene sentido validar los demás

        ProcesarValidacionNiveles(fila, nivel.Value, lugarNivel1, errores);
    }

    private void ProcesarValidacionNiveles(FilaCargaMasivaDto fila, int nivel, JerarquiaLugarDto lugarNivel1, List<string> errores)
    {
        if (nivel < 1)
        {
            ValidarNivelesNoRequeridos(fila, nivel, Niveles2A4, errores);
            return;
        }

        var lugarNivel2 = ValidarNivel2(fila, lugarNivel1, errores);
        if (lugarNivel2 == null)
            return; // Si falla NIVEL 2, no tiene sentido validar los demás

        ProcesarNivelesSuperiores(fila, nivel, lugarNivel2, errores);
    }

    private void ProcesarNivelesSuperiores(FilaCargaMasivaDto fila, int nivel, JerarquiaLugarDto lugarNivel2, List<string> errores)
    {
        if (nivel < 2)
        {
            ValidarNivelesNoRequeridos(fila, nivel, Niveles3Y4, errores);
            return;
        }

        var lugarNivel3 = ValidarNivel3(fila, lugarNivel2, errores);
        if (lugarNivel3 == null)
            return; // Si falla NIVEL 3, no tiene sentido validar NIVEL 4

        if (nivel >= 3)
        {
            ValidarNivel4(fila, lugarNivel3, errores);
        }
        else
        {
            ValidarNivelesNoRequeridos(fila, nivel, NivelesSolo4, errores);
        }
    }

    private int? ObtenerNivelJerarquia(string jerarquia)
    {
        var jerarquiaNormalizada = jerarquia.Trim();
        
        if (_nivelesPorTipoZona.TryGetValue(jerarquiaNormalizada, out var nivelTipo))
            return nivelTipo;
        
        if (_nivelesPorNombreZona.TryGetValue(jerarquiaNormalizada, out var nivelNombre))
            return nivelNombre;
        
        return null;
    }

    private JerarquiaLugarDto? ValidarNivel1(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 es obligatorio para la jerarquía '{fila.Jerarquia}'.");
            return null;
        }

        var codigoNivel1 = fila.CodZonificacionNivel1.Trim();
        
        if (!_lugaresPorCodigo.TryGetValue(codigoNivel1, out var lugarNivel1))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{codigoNivel1}' no existe en los lugares disponibles de la compañía.");
            return null;
        }

        if (lugarNivel1.IdLugarPadre.HasValue)
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{codigoNivel1}' debe ser un lugar raíz (sin padre), pero tiene padre.");
            return null;
        }

        return lugarNivel1;
    }

    private JerarquiaLugarDto? ValidarNivel2(FilaCargaMasivaDto fila, JerarquiaLugarDto lugarPadre, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel2))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 es obligatorio para la jerarquía '{fila.Jerarquia}'.");
            return null;
        }

        var codigoNivel2 = fila.CodZonificacionNivel2.Trim();
        
        if (!_lugaresPorCodigo.TryGetValue(codigoNivel2, out var lugarNivel2))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 '{codigoNivel2}' no existe en los lugares disponibles de la compañía.");
            return null;
        }

        if (!lugarNivel2.IdLugarPadre.HasValue || lugarNivel2.IdLugarPadre.Value != lugarPadre.IdLugar)
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 '{codigoNivel2}' debe ser hijo directo de '{fila.CodZonificacionNivel1}' (NIVEL 1).");
            return null;
        }

        return lugarNivel2;
    }

    private JerarquiaLugarDto? ValidarNivel3(FilaCargaMasivaDto fila, JerarquiaLugarDto lugarPadre, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel3))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 es obligatorio para la jerarquía '{fila.Jerarquia}'.");
            return null;
        }

        var codigoNivel3 = fila.CodZonificacionNivel3.Trim();
        
        if (!_lugaresPorCodigo.TryGetValue(codigoNivel3, out var lugarNivel3))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 '{codigoNivel3}' no existe en los lugares disponibles de la compañía.");
            return null;
        }

        if (!lugarNivel3.IdLugarPadre.HasValue || lugarNivel3.IdLugarPadre.Value != lugarPadre.IdLugar)
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 '{codigoNivel3}' debe ser hijo directo de '{fila.CodZonificacionNivel2}' (NIVEL 2).");
            return null;
        }

        return lugarNivel3;
    }

    private void ValidarNivel4(FilaCargaMasivaDto fila, JerarquiaLugarDto lugarPadre, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 es obligatorio para la jerarquía '{fila.Jerarquia}'.");
            return;
        }

        var codigoNivel4 = fila.CodZonificacionNivel4.Trim();
        
        if (!_lugaresPorCodigo.TryGetValue(codigoNivel4, out var lugarNivel4))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 '{codigoNivel4}' no existe en los lugares disponibles de la compañía.");
            return;
        }

        if (!lugarNivel4.IdLugarPadre.HasValue || lugarNivel4.IdLugarPadre.Value != lugarPadre.IdLugar)
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 '{codigoNivel4}' debe ser hijo directo de '{fila.CodZonificacionNivel3}' (NIVEL 3).");
        }
    }

    private static void ValidarNivelesNoRequeridos(FilaCargaMasivaDto fila, int nivel, int[] nivelesNoRequeridos, List<string> errores)
    {
        foreach (var nivelNoRequerido in nivelesNoRequeridos)
        {
            var codigo = nivelNoRequerido switch
            {
                2 => fila.CodZonificacionNivel2,
                3 => fila.CodZonificacionNivel3,
                4 => fila.CodZonificacionNivel4,
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(codigo))
            {
                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL {nivelNoRequerido} no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            }
        }
    }
}