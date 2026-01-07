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

        if (string.IsNullOrWhiteSpace(fila.CodPerfil))
            errores.Add($"Fila {fila.NumeroFila}: El campo COD PERFIL* es requerido");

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
        if (fila.TipoIdentificacion?.ToUpper() == "CEDULA" || 
            fila.TipoIdentificacion?.ToUpper() == "CÉDULA")
        {
            if (fila.Identificacion.Length != DigitosCedulaEcuador)
            {
                errores.Add($"Fila {fila.NumeroFila}: La CÉDULA debe tener {DigitosCedulaEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
            }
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
            if (_emailsPorFila.TryGetValue(emailNormalizado, out var filasConEmail))
            {
                if (filasConEmail.Count > 1)
                {
                    var otrasFilas = filasConEmail.Where(f => f != fila.NumeroFila).ToList();
                    errores.Add($"Fila {fila.NumeroFila}: El EMAIL '{fila.Email}' está duplicado en las filas: {string.Join(", ", otrasFilas)}");
                }
            }
        }

        // Validar cédula duplicada
        if (!string.IsNullOrWhiteSpace(fila.Identificacion))
        {
            var identificacionNormalizada = fila.Identificacion.Trim();
            if (_cedulasPorFila.TryGetValue(identificacionNormalizada, out var filasConCedula))
            {
                if (filasConCedula.Count > 1)
                {
                    var otrasFilas = filasConCedula.Where(f => f != fila.NumeroFila).ToList();
                    errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN '{fila.Identificacion}' está duplicada en las filas: {string.Join(", ", otrasFilas)}");
                }
            }
        }
    }
}

/// <summary>
/// Valida códigos contra catálogos (placeholder - implementar según necesidad)
/// </summary>
public class ValidacionCatalogosHandler : ValidacionHandlerBase
{
    // TODO: Inyectar servicios de catálogos para validar
    // private readonly ICatalogoService _catalogoService;

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        // Validar COD PERFIL contra catálogo
        // if (!await _catalogoService.ExistePerfil(fila.CodPerfil))
        //     errores.Add($"Fila {fila.NumeroFila}: El COD PERFIL '{fila.CodPerfil}' no existe en el catálogo");

        // Validar JERARQUÍA contra catálogo
        // if (!await _catalogoService.ExisteJerarquia(fila.Jerarquia))
        //     errores.Add($"Fila {fila.NumeroFila}: La JERARQUÍA '{fila.Jerarquia}' no existe en el catálogo");

        // Validar ZONIFICACIÓN contra catálogo
        // if (!await _catalogoService.ExisteZonificacion(fila.CodZonificacionNivel1))
        //     errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{fila.CodZonificacionNivel1}' no existe en el catálogo");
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