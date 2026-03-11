---
name: documentacion-codigo
description: Documenta automáticamente clases, interfaces, métodos, propiedades y constructores usando comentarios XML de C# en español. Se aplica siempre que se genere código nuevo o se modifiquen elementos públicos sin documentación.
---

# Documentación de Código

## Instrucciones Generales

**OBLIGATORIO**: Cada vez que se genere o modifique código, TODOS los elementos públicos deben tener documentación XML en español usando comentarios `///`.

## Elementos que Requieren Documentación

- ✅ Clases públicas
- ✅ Interfaces públicas
- ✅ Métodos públicos (incluyendo async)
- ✅ Propiedades públicas
- ✅ Constructores públicos
- ✅ Enums públicos
- ✅ Estructuras públicas

## Elementos con documentación recomendada (no obligatoria)

- Métodos privados: **priorizar documentarlos**; documentar por defecto y omitir solo cuando sea trivial o redundante.
- Propiedades privadas, campos privados y demás miembros privados: misma prioridad — documentar cuando ayude a entender el código; no es obligatorio.

## Formato de Documentación XML

### Clases e Interfaces

```csharp
/// <summary>
/// Descripción breve y clara del propósito de la clase/interfaz en español
/// </summary>
public class NombreClase
{
}
```

**Ejemplo:**
```csharp
/// <summary>
/// Controlador para operaciones de escritura de usuarios
/// </summary>
public class UsuarioComandoControlador
{
}
```

### Métodos

```csharp
/// <summary>
/// Descripción breve de lo que hace el método en español
/// </summary>
/// <param name="nombreParametro">Descripción del parámetro</param>
/// <returns>Descripción de lo que retorna</returns>
/// <exception cref="TipoExcepcion">Cuándo se lanza esta excepción</exception>
public TipoRetorno NombreMetodo(TipoParametro nombreParametro)
{
}
```

**Ejemplo:**
```csharp
/// <summary>
/// Crea un nuevo usuario en el sistema
/// </summary>
/// <param name="dto">Datos del usuario a crear</param>
/// <param name="cancellationToken">Token de cancelación</param>
/// <returns>Usuario creado con su identificador asignado</returns>
/// <exception cref="UsuarioDuplicadoExcepcion">Cuando el correo o identificación ya existe</exception>
public async Task<UsuarioRespuesta> CrearAsync(CrearUsuarioSolicitud dto, CancellationToken cancellationToken)
{
}
```

### Métodos de Controladores (Endpoints HTTP)

Para endpoints de API, incluir también `<response>`:

```csharp
/// <summary>
/// Crea un nuevo usuario
/// </summary>
/// <param name="dto">Datos del usuario a crear</param>
/// <param name="cancellationToken">Token de cancelación</param>
/// <returns>Usuario creado</returns>
/// <response code="201">Usuario creado exitosamente</response>
/// <response code="400">Error de validación</response>
/// <response code="409">El usuario con el correo {correo} ya existe</response>
[HttpPost]
public async Task<IActionResult> Crear([FromBody] CrearUsuarioSolicitud dto, CancellationToken cancellationToken)
{
}
```

### Constructores

```csharp
/// <summary>
/// Inicializa una nueva instancia de la clase
/// </summary>
/// <param name="dependencia">Descripción de la dependencia inyectada</param>
public NombreClase(IDependencia dependencia)
{
}
```

**Ejemplo:**
```csharp
/// <summary>
/// Constructor del controlador de comandos de usuario
/// </summary>
/// <param name="crearUsuarioCasoDeUso">Caso de uso para crear usuarios</param>
/// <param name="loggerEventGrid">Logger para Event Grid</param>
public UsuarioComandoControlador(
    CrearUsuarioCasoDeUso crearUsuarioCasoDeUso,
    ILoggerPort loggerEventGrid)
{
}
```

### Propiedades

```csharp
/// <summary>
/// Descripción de la propiedad en español
/// </summary>
public TipoPropiedad NombrePropiedad { get; set; }
```

**Ejemplo:**
```csharp
/// <summary>
/// Identificador único del usuario
/// </summary>
public Guid IdUsuario { get; set; }
```

### Enums

```csharp
/// <summary>
/// Descripción del enum en español
/// </summary>
public enum NombreEnum
{
    /// <summary>
    /// Descripción del valor del enum
    /// </summary>
    Valor1,
    
    /// <summary>
    /// Descripción del valor del enum
    /// </summary>
    Valor2
}
```

## Reglas de Documentación

### Idioma y Estilo

1. **100% en español**: Todas las descripciones deben estar en español
2. **Claridad**: Descripciones breves pero informativas
3. **Consistencia**: Usar terminología consistente con el proyecto
4. **Tercera persona**: "Crea un usuario" no "Crea usuarios" o "Crear usuario"

### Contenido de las Descripciones

- **Clases/Interfaces**: Explicar el propósito y responsabilidad principal
- **Métodos**: Describir qué hace el método, no cómo lo hace (a menos que sea relevante)
- **Parámetros**: Explicar qué representa el parámetro y su propósito
- **Retornos**: Describir qué contiene el valor de retorno
- **Excepciones**: Explicar cuándo y por qué se lanza la excepción

### Casos Especiales

**Métodos Async:**
- Mencionar que es asíncrono si es relevante para el contexto
- Ejemplo: "Obtiene de forma asíncrona un usuario por su identificador"

**Métodos de Validación:**
- Ejemplo: "Valida que el correo electrónico tenga un formato correcto"

**Métodos de Conversión:**
- Ejemplo: "Convierte una entidad de dominio a un DTO de respuesta"

**Métodos de Repositorio:**
- Ejemplo: "Obtiene un usuario de la base de datos por su identificador"

## Checklist de Documentación

Antes de considerar el código completo, verificar:

- [ ] Todas las clases públicas tienen `<summary>`
- [ ] Todas las interfaces públicas tienen `<summary>`
- [ ] Todos los métodos públicos tienen `<summary>`
- [ ] Todos los parámetros tienen `<param>`
- [ ] Todos los valores de retorno tienen `<returns>` (excepto `void`)
- [ ] Las excepciones documentadas tienen `<exception>`
- [ ] Los endpoints HTTP tienen `<response>` apropiados
- [ ] Todas las descripciones están en español
- [ ] Las descripciones son claras y concisas

## Ejemplos Completos

### Caso de Uso

```csharp
/// <summary>
/// Caso de uso para crear un nuevo usuario en el sistema
/// </summary>
public class CrearUsuarioCasoDeUso
{
    /// <summary>
    /// Ejecuta la creación de un usuario
    /// </summary>
    /// <param name="solicitud">Datos del usuario a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario creado con su identificador</returns>
    /// <exception cref="UsuarioDuplicadoExcepcion">Cuando el correo o identificación ya existe</exception>
    public async Task<UsuarioRespuesta> EjecutarAsync(CrearUsuarioSolicitud solicitud, CancellationToken cancellationToken)
    {
    }
}
```

### Repositorio

```csharp
/// <summary>
/// Repositorio para operaciones de acceso a datos de usuarios
/// </summary>
public interface IUsuarioRepositorio
{
    /// <summary>
    /// Obtiene un usuario por su identificador único
    /// </summary>
    /// <param name="idUsuario">Identificador único del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario encontrado o null si no existe</returns>
    Task<Usuario?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken);
}
```

### Servicio

```csharp
/// <summary>
/// Servicio para validación de correos electrónicos
/// </summary>
public interface IValidadorCorreoServicio
{
    /// <summary>
    /// Valida que el formato del correo electrónico sea correcto
    /// </summary>
    /// <param name="correo">Correo electrónico a validar</param>
    /// <returns>True si el formato es válido, false en caso contrario</returns>
    bool EsValido(string correo);
}
```

## Notas Importantes

- **Miembros privados**: Priorizar documentar (sobre todo métodos privados). No es obligatorio; omitir solo cuando sea trivial o redundante.
- **SÍ documentar**: Todo lo público, incluso si parece obvio
- **Consistencia**: Si una clase tiene documentación, todas sus clases relacionadas también deben tenerla
- **Actualización**: Si se modifica un método, actualizar su documentación si cambia su comportamiento
