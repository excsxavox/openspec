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
        // Validar IDPERFIL contra catálogo
        // if (!await _catalogoService.ExistePerfil(fila.IdPerfil))
        //     errores.Add($"Fila {fila.NumeroFila}: El IDPERFIL '{fila.IdPerfil}' no existe en el catálogo");

        // Validar JERARQUÍA contra catálogo
        // if (!await _catalogoService.ExisteJerarquia(fila.Jerarquia))
        //     errores.Add($"Fila {fila.NumeroFila}: La JERARQUÍA '{fila.Jerarquia}' no existe en el catálogo");

        // Validar ZONIFICACIÓN contra catálogo
        // if (!await _catalogoService.ExisteZonificacion(fila.CodZonificacionNivel1))
        //     errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{fila.CodZonificacionNivel1}' no existe en el catálogo");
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

        // Obtener el nivel de la jerarquía seleccionada
        var jerarquiaNormalizada = fila.Jerarquia.Trim();
        int? nivelJerarquia = null;

        if (_nivelesPorTipoZona.TryGetValue(jerarquiaNormalizada, out var nivelTipo))
        {
            nivelJerarquia = nivelTipo;
        }
        else if (_nivelesPorNombreZona.TryGetValue(jerarquiaNormalizada, out var nivelNombre))
        {
            nivelJerarquia = nivelNombre;
        }

        if (!nivelJerarquia.HasValue)
        {
            // Si no se encuentra el nivel, no podemos validar la obligatoriedad
            // Esta validación ya se hizo en ValidacionJerarquiaZonaHandler
            return;
        }

        int nivel = nivelJerarquia.Value;

        // Según el nivel, determinar qué códigos de zonificación son obligatorios
        // Nivel 0 = solo NIVEL 1 obligatorio
        // Nivel 1 = NIVEL 1 y NIVEL 2 obligatorios
        // Nivel 2 = NIVEL 1, NIVEL 2 y NIVEL 3 obligatorios
        // Nivel 3 = NIVEL 1, NIVEL 2, NIVEL 3 y NIVEL 4 obligatorios

        // Validar NIVEL 1: Siempre obligatorio
        if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel1))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 es obligatorio para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            return; // Si falta NIVEL 1, no tiene sentido validar los demás
        }

        var codigoNivel1 = fila.CodZonificacionNivel1.Trim();
        
        if (!_lugaresPorCodigo.TryGetValue(codigoNivel1, out var lugarNivel1))
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{codigoNivel1}' no existe en los lugares disponibles de la compañía.");
            return;
        }

        // Verificar que sea raíz (sin padre)
        if (lugarNivel1.IdLugarPadre.HasValue)
        {
            errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 1 '{codigoNivel1}' debe ser un lugar raíz (sin padre), pero tiene padre.");
            return;
        }

        // Validar NIVEL 2: Obligatorio si nivel >= 1
        if (nivel >= 1)
        {
            if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel2))
            {
                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 es obligatorio para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            }
            else
            {
                var codigoNivel2 = fila.CodZonificacionNivel2.Trim();
                
                if (!_lugaresPorCodigo.TryGetValue(codigoNivel2, out var lugarNivel2))
                {
                    errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 '{codigoNivel2}' no existe en los lugares disponibles de la compañía.");
                }
                else
                {
                    // Verificar que sea hijo directo de NIVEL 1
                    if (!lugarNivel2.IdLugarPadre.HasValue || lugarNivel2.IdLugarPadre.Value != lugarNivel1.IdLugar)
                    {
                        errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 '{codigoNivel2}' debe ser hijo directo de '{codigoNivel1}' (NIVEL 1).");
                    }
                    else
                    {
                        // Validar NIVEL 3: Obligatorio si nivel >= 2
                        if (nivel >= 2)
                        {
                            if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel3))
                            {
                                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 es obligatorio para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
                            }
                            else
                            {
                                var codigoNivel3 = fila.CodZonificacionNivel3.Trim();
                                
                                if (!_lugaresPorCodigo.TryGetValue(codigoNivel3, out var lugarNivel3))
                                {
                                    errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 '{codigoNivel3}' no existe en los lugares disponibles de la compañía.");
                                }
                                else
                                {
                                    // Verificar que sea hijo directo de NIVEL 2
                                    if (!lugarNivel3.IdLugarPadre.HasValue || lugarNivel3.IdLugarPadre.Value != lugarNivel2.IdLugar)
                                    {
                                        errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 '{codigoNivel3}' debe ser hijo directo de '{codigoNivel2}' (NIVEL 2).");
                                    }
                                    else
                                    {
                                        // Validar NIVEL 4: Obligatorio si nivel >= 3
                                        if (nivel >= 3)
                                        {
                                            if (string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
                                            {
                                                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 es obligatorio para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
                                            }
                                            else
                                            {
                                                var codigoNivel4 = fila.CodZonificacionNivel4.Trim();
                                                
                                                if (!_lugaresPorCodigo.TryGetValue(codigoNivel4, out var lugarNivel4))
                                                {
                                                    errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 '{codigoNivel4}' no existe en los lugares disponibles de la compañía.");
                                                }
                                                else
                                                {
                                                    // Verificar que sea hijo directo de NIVEL 3
                                                    if (!lugarNivel4.IdLugarPadre.HasValue || lugarNivel4.IdLugarPadre.Value != lugarNivel3.IdLugar)
                                                    {
                                                        errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 '{codigoNivel4}' debe ser hijo directo de '{codigoNivel3}' (NIVEL 3).");
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            // Si nivel < 3, NIVEL 4 debe estar vacío
                                            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
                                            {
                                                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Si nivel < 2, NIVEL 3 y NIVEL 4 deben estar vacíos
                            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel3))
                            {
                                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
                            }
                            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
                            {
                                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
                            }
                        }
                    }
                }
            }
        }
        else
        {
            // Si nivel < 1, NIVEL 2, NIVEL 3 y NIVEL 4 deben estar vacíos
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel2))
            {
                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 2 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            }
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel3))
            {
                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 3 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            }
            if (!string.IsNullOrWhiteSpace(fila.CodZonificacionNivel4))
            {
                errores.Add($"Fila {fila.NumeroFila}: El COD. ZONIFICACIÓN NIVEL 4 no debe estar presente para la jerarquía '{fila.Jerarquia}' (nivel {nivel}).");
            }
        }
    }
}