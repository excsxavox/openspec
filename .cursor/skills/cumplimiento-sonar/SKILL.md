---
name: cumplimiento-sonar
description: Aplica automáticamente las reglas de SonarQube al generar código. Incluye complejidad ciclomática/cognitiva, logging con ILoggerPort, métodos estáticos, comparaciones de colecciones, constantes, campos no utilizados y manejo de excepciones. Se aplica siempre que se genere o modifique código.
---

# Cumplimiento de Reglas SonarQube

## Instrucciones Generales

**OBLIGATORIO**: Al generar o modificar código, SIEMPRE respetar todas las reglas de SonarQube del proyecto para mantener la calidad y evitar errores en el análisis estático.

## 1. Complejidad Ciclomática y Cognitiva

### Límites Establecidos

- **Complejidad Ciclomática máxima**: 10 por método
- **Complejidad Cognitiva máxima**: 15 por método

### Reglas de Aplicación

1. **Antes de generar código**: Evaluar si la complejidad se mantendrá dentro de los límites
2. **Si excede los límites**: Refactorizar dividiendo en métodos más pequeños y específicos
3. **Preferir early returns**: Usar guard clauses para reducir complejidad
4. **Evitar anidaciones profundas**: Máximo 3 niveles de anidación
5. **Dividir lógica compleja**: Extraer a métodos privados con nombres descriptivos

### Ejemplo de Refactorización

**❌ Incorrecto (complejidad alta):**
```csharp
public void ProcesarUsuario(Usuario usuario)
{
    if (usuario != null)
    {
        if (usuario.EsActivo)
        {
            if (usuario.TienePermisos)
            {
                if (usuario.Correo != null)
                {
                    // lógica compleja...
                }
            }
        }
    }
}
```

**✅ Correcto (complejidad reducida):**
```csharp
public void ProcesarUsuario(Usuario usuario)
{
    if (usuario == null) return;
    if (!usuario.EsActivo) return;
    if (!usuario.TienePermisos) return;
    if (usuario.Correo == null) return;
    
    ProcesarUsuarioValido(usuario);
}

private void ProcesarUsuarioValido(Usuario usuario)
{
    // lógica específica...
}
```

## 2. Logging - Reglas Críticas

### Reglas Estrictas

1. **NUNCA usar `ILogger<T>` o `ILogger` fuera de bloques catch**
2. **Eliminar todos los logs fuera de catch blocks**
3. **En bloques catch, SIEMPRE usar `ILoggerPort _loggerEventGrid`** (no `ILogger<T>`)
4. **SIEMPRE pasar la excepción al logger** en catch blocks
5. **El diccionario es OPCIONAL**: Solo usar `Dictionary<string, string>` cuando se solicite explícitamente o cuando sea necesario agregar contexto adicional
6. **Los placeholders NO deben contener caracteres especiales** (ñ, acentos, etc.) cuando se use diccionario

### Formato Correcto de Logging (Sin Diccionario - Por Defecto)

```csharp
catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);
    throw;
}
```

### Formato Correcto de Logging (Con Diccionario - Solo Cuando se Solicite)

```csharp
catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex, new Dictionary<string, string>
    {
        { "ExceptionType", ex.GetType().Name },
        { "ExceptionMessage", ex.Message },
        { "IdUsuario", usuario.Id.ToString() },
        { "Correo", usuario.Correo }
    });
    throw;
}
```

### Constantes para Mensajes Repetidos

Para evitar S1192 (string literals repetidos), crear clases estáticas anidadas:

```csharp
public class UsuarioServicio
{
    private static class MensajesLogging
    {
        public const string ErrorCrearUsuario = "Error al crear usuario";
        public const string ErrorActualizarUsuario = "Error al actualizar usuario";
        public const string ErrorEliminarUsuario = "Error al eliminar usuario";
    }
    
    // Solo crear ClavesLogging si se va a usar diccionario
    private static class ClavesLogging
    {
        public const string IdUsuario = "IdUsuario";
        public const string Correo = "Correo";
        public const string ExceptionType = "ExceptionType";
        public const string ExceptionMessage = "ExceptionMessage";
    }
    
    // Por defecto: sin diccionario
    catch (Exception ex)
    {
        _loggerEventGrid.Error(MensajesLogging.ErrorCrearUsuario, ex);
        throw;
    }
    
    // Solo cuando se solicite: con diccionario
    catch (Exception ex)
    {
        _loggerEventGrid.Error(MensajesLogging.ErrorCrearUsuario, ex, new Dictionary<string, string>
        {
            { ClavesLogging.ExceptionType, ex.GetType().Name },
            { ClavesLogging.ExceptionMessage, ex.Message },
            { ClavesLogging.IdUsuario, usuario.Id.ToString() }
        });
        throw;
    }
}
```

### Placeholders Sin Caracteres Especiales (Solo si se usa diccionario)

**❌ Incorrecto (si se usa diccionario):**
```csharp
_loggerEventGrid.Error("Error al procesar tamaño", ex, new Dictionary<string, string>
{
    { "Tamaño", valor }  // ❌ Contiene 'ñ'
});
```

**✅ Correcto (si se usa diccionario):**
```csharp
_loggerEventGrid.Error("Error al procesar tamano", ex, new Dictionary<string, string>
{
    { "Tamano", valor }  // ✅ Sin caracteres especiales
});
```

**✅ Preferido (sin diccionario):**
```csharp
_loggerEventGrid.Error("Error al procesar usuario", ex);
```

## 3. Métodos Estáticos (S2325, CA1822)

### Regla

Si un método no accede a campos de instancia ni métodos de instancia, **debe marcarse como `static`**.

### Aplicación

- ✅ Métodos helper que solo usan parámetros
- ✅ Métodos utilitarios sin dependencia de estado
- ✅ Métodos de validación que no usan campos de instancia
- ✅ Métodos privados que solo usan parámetros

### Ejemplo

**❌ Incorrecto:**
```csharp
public class ValidadorCorreo
{
    public bool EsValido(string correo)
    {
        return !string.IsNullOrEmpty(correo) && correo.Contains("@");
    }
}
```

**✅ Correcto:**
```csharp
public class ValidadorCorreo
{
    public static bool EsValido(string correo)
    {
        return !string.IsNullOrEmpty(correo) && correo.Contains("@");
    }
}
```

## 4. Comparaciones de Colecciones (CA1860)

### Reglas

1. **Verificar si tiene elementos**: Usar `.Count > 0` en lugar de `.Any()`
2. **Verificar si está vacía**: Usar `.Count == 0` en lugar de `!.Any()`
3. **Usar `.Any()` solo con condición**: `.Any(x => x.Condicion)`

### Ejemplos

**❌ Incorrecto:**
```csharp
if (usuarios.Any()) { }  // ❌ Usar Count > 0
if (!usuarios.Any()) { } // ❌ Usar Count == 0
```

**✅ Correcto:**
```csharp
if (usuarios.Count > 0) { }           // ✅ Verificar si tiene elementos
if (usuarios.Count == 0) { }          // ✅ Verificar si está vacía
if (usuarios.Any(u => u.EsActivo)) { } // ✅ Verificar con condición
```

## 5. Constantes y Valores Repetidos (S1192, CA1861)

### Reglas

1. **Extraer literales de string repetidos** a constantes privadas o clases estáticas anidadas
2. **Extraer arrays literales** a campos `private static readonly`
3. **Crear clases estáticas anidadas** para agrupar constantes relacionadas
4. **NO aplicar** esta regla a archivos de Migraciones (se generan automáticamente)

### Ejemplo

**❌ Incorrecto:**
```csharp
public void Procesar()
{
    if (estado == "Activo") { }
    if (estado == "Activo") { }
    if (estado == "Activo") { }
}
```

**✅ Correcto:**
```csharp
public class Procesador
{
    private static class Estados
    {
        public const string Activo = "Activo";
        public const string Inactivo = "Inactivo";
    }
    
    public void Procesar()
    {
        if (estado == Estados.Activo) { }
        if (estado == Estados.Activo) { }
        if (estado == Estados.Activo) { }
    }
}
```

### Arrays Literales

**❌ Incorrecto:**
```csharp
public void Validar(string[] valores)
{
    var permitidos = new[] { "valor1", "valor2", "valor3" };
    // ...
}
```

**✅ Correcto:**
```csharp
public class Validador
{
    private static readonly string[] ValoresPermitidos = 
        { "valor1", "valor2", "valor3" };
    
    public void Validar(string[] valores)
    {
        // usar ValoresPermitidos
    }
}
```

## 6. Campos No Utilizados (S4487)

### Regla

**Eliminar campos privados que no se utilizan** en ninguna parte del código.

### Aplicación

- Si un campo se inyecta pero no se usa, evaluar si realmente es necesario
- Si no es necesario, eliminarlo del constructor y de la inyección de dependencias
- Revisar campos privados antes de considerar el código completo

### Ejemplo

**❌ Incorrecto:**
```csharp
public class UsuarioServicio
{
    private readonly IRepositorio _repositorio;
    private readonly ILoggerPort _logger;  // ❌ No se usa
    
    public UsuarioServicio(IRepositorio repositorio, ILoggerPort logger)
    {
        _repositorio = repositorio;
        _logger = logger;  // ❌ Inyectado pero no usado
    }
}
```

**✅ Correcto:**
```csharp
public class UsuarioServicio
{
    private readonly IRepositorio _repositorio;
    
    public UsuarioServicio(IRepositorio repositorio)
    {
        _repositorio = repositorio;
    }
}
```

## 7. Máximo de Parámetros en Métodos y Constructores (S107)

### Regla

**Máximo 7 parámetros** en cualquier método o constructor. Superarlo dificulta la legibilidad y el testing.

### Estrategias para Reducir Parámetros

1. **Agrupar dependencias relacionadas** en una interfaz contenedora (patrón Facade)
2. **Usar records o clases de configuración** para agrupar parámetros de datos
3. **Inyectar interfaces agrupadas** en lugar de múltiples servicios individuales

### Ejemplo

**❌ Incorrecto (9 parámetros):**
```csharp
public class MiCasoDeUso
{
    public MiCasoDeUso(
        IRepositorioA repoA,
        IRepositorioB repoB,
        IServicioC servicioC,
        IServicioD servicioD,
        IServicioE servicioE,
        IServicioF servicioF,
        IServicioG servicioG,
        IServicioH servicioH,
        ILoggerPort logger) // ❌ 9 parámetros
    { }
}
```

**✅ Correcto (agrupar en interfaz contenedora):**
```csharp
public interface IDependenciasServiciosExtra
{
    IServicioE ServicioE { get; }
    IServicioF ServicioF { get; }
    IServicioG ServicioG { get; }
    IServicioH ServicioH { get; }
}

public class MiCasoDeUso
{
    public MiCasoDeUso(
        IRepositorioA repoA,
        IRepositorioB repoB,
        IServicioC servicioC,
        IServicioD servicioD,
        IDependenciasServiciosExtra extras,
        ILoggerPort logger) // ✅ 6 parámetros
    { }
}
```

## 8. Manejo de Excepciones

### Reglas

1. **SIEMPRE pasar la excepción al logger** en catch blocks
2. **NO usar `null` como segundo parámetro** del logger
3. **El diccionario es OPCIONAL**: Solo usar cuando se solicite explícitamente o cuando sea necesario agregar contexto adicional
4. **Pasar la excepción aunque no se use** para mantener el stack trace completo

### Ejemplos

**❌ Incorrecto:**
```csharp
catch (Exception ex)
{
    _loggerEventGrid.Error("Error", null);  // ❌ No pasar null
}
```

**✅ Correcto (Por Defecto - Sin Diccionario):**
```csharp
catch (UsuarioNoEncontradoExcepcion ex)
{
    _loggerEventGrid.Error("Usuario no encontrado", ex);
    throw;
}

catch (Exception ex)
{
    _loggerEventGrid.Error("Error inesperado al procesar usuario", ex);
    throw;
}
```

**✅ Correcto (Solo Cuando se Solicite - Con Diccionario):**
```csharp
catch (UsuarioNoEncontradoExcepcion ex)
{
    _loggerEventGrid.Error("Usuario no encontrado", ex, new Dictionary<string, string>
    {
        { "IdUsuario", idUsuario.ToString() },
        { "ExceptionType", ex.GetType().Name },
        { "ExceptionMessage", ex.Message }
    });
    throw;
}

catch (Exception ex)
{
    _loggerEventGrid.Error("Error inesperado al procesar usuario", ex, new Dictionary<string, string>
    {
        { "IdUsuario", idUsuario.ToString() },
        { "ExceptionType", ex.GetType().Name },
        { "ExceptionMessage", ex.Message },
        { "StackTrace", ex.StackTrace ?? string.Empty }
    });
    throw;
}
```

## Checklist de Cumplimiento SonarQube

Antes de considerar el código completo, verificar:

### Complejidad
- [ ] Complejidad ciclomática ≤ 10
- [ ] Complejidad cognitiva ≤ 15
- [ ] No hay anidaciones profundas (>3 niveles)
- [ ] Se usan early returns cuando es apropiado

### Logging
- [ ] NO se usa `ILogger<T>` fuera de catch blocks
- [ ] En catch blocks se usa `ILoggerPort _loggerEventGrid`
- [ ] La excepción siempre se pasa al logger
- [ ] El diccionario solo se usa cuando se solicita explícitamente
- [ ] Los placeholders no tienen caracteres especiales (solo si se usa diccionario)
- [ ] Los mensajes repetidos están en constantes

### Métodos Estáticos
- [ ] Los métodos que no usan instancia están marcados como `static`
- [ ] Los métodos helper/utilitarios son `static`

### Colecciones
- [ ] Se usa `.Count > 0` en lugar de `.Any()` para verificar elementos
- [ ] Se usa `.Count == 0` en lugar de `!.Any()` para verificar vacío
- [ ] `.Any()` solo se usa con condiciones

### Constantes
- [ ] Los strings literales repetidos están en constantes
- [ ] Los arrays literales están en campos `static readonly`
- [ ] Las constantes están agrupadas en clases estáticas anidadas

### Campos
- [ ] No hay campos privados no utilizados
- [ ] Los campos inyectados se usan realmente

### Parámetros
- [ ] Constructores tienen máximo 7 parámetros
- [ ] Métodos tienen máximo 7 parámetros
- [ ] Dependencias adicionales están agrupadas en interfaces contenedoras

### Excepciones
- [ ] Todas las excepciones se pasan al logger
- [ ] El diccionario solo se usa cuando se solicita explícitamente
- [ ] No se usa `null` como segundo parámetro del logger

## Ejemplos Completos

### Servicio Completo Cumpliendo Todas las Reglas

```csharp
/// <summary>
/// Servicio para operaciones de usuarios
/// </summary>
public class UsuarioServicio
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;
    
    private static class MensajesLogging
    {
        public const string ErrorCrearUsuario = "Error al crear usuario";
        public const string ErrorObtenerUsuario = "Error al obtener usuario";
    }
    
    // ClavesLogging solo se necesita si se va a usar diccionario
    // private static class ClavesLogging { ... }
    
    public UsuarioServicio(
        IUsuarioRepositorio usuarioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _loggerEventGrid = loggerEventGrid;
    }
    
    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    public async Task<UsuarioRespuesta> CrearAsync(CrearUsuarioSolicitud solicitud, CancellationToken cancellationToken)
    {
        if (solicitud == null) throw new ArgumentNullException(nameof(solicitud));
        if (string.IsNullOrEmpty(solicitud.Correo)) throw new ArgumentException("Correo requerido");
        
        try
        {
            var usuario = await _usuarioRepositorio.ObtenerPorCorreoAsync(solicitud.Correo, cancellationToken);
            
            if (usuario != null)
            {
                throw new UsuarioDuplicadoExcepcion(solicitud.Correo);
            }
            
            var nuevoUsuario = MapearAEntidad(solicitud);
            await _usuarioRepositorio.CrearAsync(nuevoUsuario, cancellationToken);
            
            return MapearARespuesta(nuevoUsuario);
        }
        catch (UsuarioDuplicadoExcepcion ex)
        {
            _loggerEventGrid.Error(MensajesLogging.ErrorCrearUsuario, ex);
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajesLogging.ErrorCrearUsuario, ex);
            throw;
        }
    }
    
    private static Usuario MapearAEntidad(CrearUsuarioSolicitud solicitud)
    {
        return new Usuario
        {
            Correo = solicitud.Correo,
            Nombre = solicitud.Nombre
        };
    }
    
    private static UsuarioRespuesta MapearARespuesta(Usuario usuario)
    {
        return new UsuarioRespuesta
        {
            IdUsuario = usuario.IdUsuario,
            Correo = usuario.Correo,
            Nombre = usuario.Nombre
        };
    }
}
```

## Notas Importantes

- **Skills complementarios** (misma carpeta `.cursor/skills/`): `constantes-cadenas-repetidas`, `json-serializer-options-reutilizar`, `datetime-kind-explicito`, `parametros-lista-concreto`, `metodos-estaticos-sin-estado`, `retorno-lista-concreto` — leerlos al generar código que encaje en esos patrones.
- **Migraciones**: Las reglas de constantes NO se aplican a archivos de Migraciones (se generan automáticamente)
- **Prioridad**: Si hay conflicto entre reglas, priorizar las reglas de logging y manejo de excepciones
- **Revisión**: Siempre revisar el código generado contra este checklist antes de considerarlo completo
