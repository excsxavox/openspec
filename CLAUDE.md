# CLAUDE.md - Configuración de Claude Code

## 📋 Visión General del Proyecto

**Proyecto**: SaludSA - Microservicios de Gestión de Salud
**Stack**: .NET 10/9, C#, Entity Framework Core, gRPC, SQL Server
**Arquitectura**: Hexagonal (Ports & Adapters)
**Equipo**: Julio Alvia

## 🏗️ Estructura de Microservicios

| Dominio | GRPC | HTTP | Estado |
|---------|------|------|--------|
| Autenticación | 5001 | 7001 | ✅ |
| Perfiles | 5002 | 7002 | ✅ |
| Usuarios | 5003 | 7003 | ✅ |
| Menú | 5004 | 7004 | ✅ |
| Reportes | 5005 | 7005 | ✅ |
| Catálogos | 5006 | 7006 | ✅ |
| Blob Storage | 5010 | 7010 | ✅ |
| Seguridad | 5009 | 7009 | ✅ |
| Requerimientos | - | 7011 | ✅ |
| Conexión Externa | - | 7012 | Proxy |

## 🎯 Estándares Obligatorios

### 1. Arquitectura Hexagonal (Ports & Adapters)

**Estructura de carpetas obligatoria:**
```
{Microservicio}/
├── Api/                    # Capa de presentación (Controladores REST)
├── Core/                   # Capa de dominio y aplicación
│   ├── {Dominio}/Dominio/  # Entidades de negocio puro
│   ├── {Dominio}/Aplicacion/
│   │   ├── Puertos/        # Interfaces de casos de uso
│   │   ├── CasosDeUso/     # Implementaciones
│   │   └── Contratos/      # DTOs, Requests, Responses
│   └── Puertos/            # Puertos de salida (Repositorios, Clientes)
└── Infraestructura/        # Capa de infraestructura
    ├── Repositorios/       # Implementaciones de repositorios
    ├── Clientes/           # Clientes gRPC/HTTP
    └── InyeccionDependencias.cs
```

**Reglas de dependencias:**
- ✅ `Api` → `Core` (casos de uso, contratos)
- ✅ `Infraestructura` → `Core` (puertos, entidades)
- ❌ `Core` → `Infraestructura` (PROHIBIDO)
- ❌ `Core` → `Api` (PROHIBIDO)

### 2. Logging y Excepciones

**Regla de Logging:**
- ✅ Usar `ILoggerPort _loggerEventGrid` (importar `SaludSa.Compartido.Logging.Abstractions`)
- ❌ NO usar `ILogger<T>` (excepto en pruebas unitarias)
- ✅ SOLO loguear excepciones en bloques `catch`
- ✅ Formato: `_loggerEventGrid.Error("mensaje descriptivo", ex)`

**Regla de Excepciones:**
- ✅ Envolver excepciones de infraestructura en `ErrorOperacionException`
- ✅ Lanzar excepciones de dominio: `EntidadNoEncontradaException`, `EntidadYaExisteException`, `ValidacionDominioException`
- ❌ Nunca usar `throw;` desnudo, siempre especificar la excepción

**Ejemplo correcto:**
```csharp
try
{
    var usuario = await _repositorio.ObtenerPorIdAsync(id, cancellationToken);
    if (usuario == null)
        throw new EntidadNoEncontradaException($"Usuario {id} no encontrado");
    return usuario;
}
catch (EntidadNoEncontradaException)
{
    throw;  // ✅ OK si es excepción de dominio
}
catch (Exception ex)
{
    _loggerEventGrid.Error("Error al obtener usuario", ex);
    throw new ErrorOperacionException("Error al obtener usuario del repositorio", ex);
}
```

### 3. Comunicación Entre Microservicios

- ✅ **gRPC OBLIGATORIO** para comunicación inter-servicios
- ❌ NO usar HTTP REST entre microservicios
- ✅ Contratos gRPC en `SaludSa.Compartido/Grpc/`
- ✅ Clientes en `Core/Puertos/` (interfaz) + `Infraestructura/Clientes/` (implementación)

**Validar antes de implementar:**
1. ¿Existe el contrato `.proto` en Compartido?
2. ¿Existe la interfaz del cliente en Core?
3. ¿Está registrado en InyeccionDependencias?

### 4. Casos de Uso

**Estructura obligatoria:**

1. **Puerto de entrada** (interfaz en `Core/{Dominio}/Aplicacion/Puertos/`)
```csharp
public interface ICrearUsuarioCasoDeUso : ICasoDeUso<CrearUsuarioRequest, CrearUsuarioRespuesta>
{
}
```

2. **Implementación** (en `Core/{Dominio}/Aplicacion/CasosDeUso/`)
```csharp
public class CrearUsuarioCasoDeUso : ICrearUsuarioCasoDeUso
{
    private readonly IRepositorioUsuario _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public async Task<CrearUsuarioRespuesta> EjecutarAsync(
        CrearUsuarioRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        // Implementación
    }
}
```

3. **Registro en DI** (en `Infraestructura/InyeccionDependencias.cs`)
```csharp
services.AddScoped<ICrearUsuarioCasoDeUso, CrearUsuarioCasoDeUso>();
services.AddScoped<IRepositorioUsuario, RepositorioUsuario>();
```

### 5. Repositorios

**Estructura obligatoria:**

1. **Puerto de salida** (interfaz en `Core/Puertos/` o `Core/Puertos/Salida/`)
2. **Implementación** (en `Infraestructura/Repositorios/`)
3. **Registro en DI**

### 6. Pruebas Unitarias

- ✅ Mockear interfaces de puertos (repositorios, clientes)
- ✅ NO testear infraestructura directa (usar tests de integración para eso)
- ✅ Patrón AAA: Arrange, Act, Assert
- ✅ En pruebas unitarias SÍ se puede usar `ILogger<T>` para mocks
- ✅ Nombrado: `[NombreDelMétodo]_[Escenario]_[ResultadoEsperado]`

Ejemplo:
```csharp
[Test]
public async Task CrearUsuario_UsuarioValido_RetornaIdGenerado()
{
    // Arrange
    var request = new CrearUsuarioRequest { Nombre = "Juan" };
    
    // Act
    var resultado = await _casoDeUso.EjecutarAsync(request);
    
    // Assert
    Assert.That(resultado.IdUsuario, Is.Not.EqualTo(Guid.Empty));
}
```

## 📝 Skills Personalizados Disponibles

**Ya configurados en `.cursor/skills/`:**
- `arquitectura-hexagonal` - Enforza separación de capas
- `logging-excepciones` - Valida logging correcto
- `cumplimiento-sonar` - Validaciones de SonarQube
- `documentacion-codigo` - Comentarios y XML docs
- `excepciones-dominio-no-throw-bare` - Wrapping de excepciones
- `constantes-cadenas-repetidas` - Literales repetidos → constantes con nombre
- `json-serializer-options-reutilizar` - Cachear `JsonSerializerOptions`, no crear por serialización
- `datetime-kind-explicito` - `new DateTime(...)` con `DateTimeKind` explícito
- `parametros-lista-concreto` - Parámetros internos `List<T>` cuando el flujo ya es lista concreta
- `metodos-estaticos-sin-estado` - Miembros privados sin `this` → `static`
- `retorno-lista-concreto` - Retornos que construyen `List<T>` como `List<T>`, no solo interfaz

**Invoca skills con:** `/simplify`, `/loop`, `/schedule`, etc.

## 🔍 Verificaciones Pre-Commit

Antes de hacer commit, verificar:

- [ ] ¿Existe puerto de entrada para nuevos casos de uso?
- [ ] ¿Existe puerto de salida para nuevos repositorios?
- [ ] ¿Las dependencias siguen el flujo hexagonal?
- [ ] ¿Se usa `ILoggerPort` y SOLO en catch blocks?
- [ ] ¿Se loguea mensaje + excepción?
- [ ] ¿Se envuelven excepciones de infraestructura?
- [ ] ¿Se registran nuevas dependencias en DI?
- [ ] ¿Se usa gRPC para comunicación inter-servicios?

## 🚀 Workflow Recomendado

### Implementar un Nuevo Caso de Uso

1. Crear **puerto de entrada** en `Core/{Dominio}/Aplicacion/Puertos/I{NombreCasoDeUso}CasoDeUso.cs`
2. Crear **implementación** en `Core/{Dominio}/Aplicacion/CasosDeUso/{NombreCasoDeUso}CasoDeUso.cs`
3. Crear **contratos** (DTO) en `Core/{Dominio}/Aplicacion/Contratos/`
4. **Registrar en DI** en `Infraestructura/InyeccionDependencias.cs`
5. Crear **controlador** en `Api/PuntosFinales/` que invoque el caso de uso
6. Escribir **pruebas unitarias** en `tests/{Microservicio}/Core.PruebasUnitarias/`

### Agregar un Repositorio

1. Crear **puerto de salida** en `Core/Puertos/I{Nombre}Repositorio.cs`
2. Crear **implementación** en `Infraestructura/Repositorios/{Nombre}Repositorio.cs`
3. **Registrar en DI**
4. Usar en casos de uso como `private readonly I{Nombre}Repositorio _repositorio;`

## 📞 Contacto

**Propietario del Proyecto**: Julio Alvia

## 📌 Notas Importantes

- **Dominio Puro**: Las entidades de dominio NO deben tener dependencias de frameworks
- **gRPC First**: Para comunicación entre servicios, siempre gRPC
- **Logging Único**: `ILoggerPort` es el único logger permitido fuera de pruebas
- **Excepciones de Dominio**: Preferir tipos específicos sobre genéricos
- **Versionado**: Mantener cambios de API/gRPC en versiones compatibles

---

**Última actualización**: 2026-04-08
**Versión**: 1.0
