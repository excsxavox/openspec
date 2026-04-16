---
name: tests-unitarias
description: Guía para escribir pruebas unitarias consistentes usando patrón AAA, mockeo de puertos, y convenciones de nombrado. Aplica a archivos en carpeta tests/.
---

# Pruebas Unitarias - Estándar SaludSA

## Instrucciones Generales

**OBLIGATORIO**: Al escribir pruebas unitarias, seguir este patrón para mantener consistencia, legibilidad y calidad de tests.

## Reglas Estrictas

### 1. Patrón AAA (Arrange-Act-Assert)

**Estructura obligatoria de cada test:**

```csharp
[Test]
public async Task [NombreDelMétodo]_[Escenario]_[ResultadoEsperado]()
{
    // ARRANGE: Preparar datos y mocks
    var mockRepositorio = new Mock<IRepositorioUsuario>();
    mockRepositorio
        .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(new Usuario { IdUsuario = Guid.NewGuid(), Nombre = "Juan" });

    var casoDeUso = new ObtenerUsuarioCasoDeUso(mockRepositorio.Object, mockLogger);

    // ACT: Ejecutar la lógica
    var resultado = await casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None);

    // ASSERT: Verificar el resultado
    Assert.That(resultado, Is.Not.Null);
    Assert.That(resultado.Nombre, Is.EqualTo("Juan"));
    mockRepositorio.Verify(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
}
```

### 2. Nombrado de Tests

**Formato obligatorio:** `[NombreDelMétodo]_[Escenario]_[ResultadoEsperado]`

**✅ Correcto:**
```csharp
[Test]
public async Task CrearUsuario_UsuarioValido_RetornaIdGenerado()

[Test]
public async Task CrearUsuario_EmailVacio_LanzaValidacionDominioException()

[Test]
public async Task ObtenerUsuario_UsuarioNoExiste_LanzaEntidadNoEncontradaException()

[Test]
public async Task ActualizarUsuario_ConDatosValidos_ActualizaCorrectamente()
```

**❌ Incorrecto:**
```csharp
[Test]
public async Task Test1() // ❌ Nombre no descriptivo

[Test]
public async Task ObtenerUsuario() // ❌ No explica el escenario

[Test]
public async Task TestCrearUsuario() // ❌ No sigue el patrón
```

### 3. Mockeo de Puertos (NO Implementaciones)

**✅ Correcto:** Mockear interfaces de puertos

```csharp
[Test]
public async Task CrearUsuario_UsuarioValido_RetornaRespuesta()
{
    // Mockear el puerto (interfaz)
    var mockRepositorio = new Mock<IRepositorioUsuario>();
    mockRepositorio
        .Setup(r => r.CrearAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(new Usuario { IdUsuario = Guid.NewGuid() });

    var mockLogger = new Mock<ILoggerPort>();

    var casoDeUso = new CrearUsuarioCasoDeUso(mockRepositorio.Object, mockLogger.Object);

    // Act y Assert
    var resultado = await casoDeUso.EjecutarAsync(
        new CrearUsuarioRequest { Nombre = "Juan", Correo = "juan@example.com" },
        CancellationToken.None);

    Assert.That(resultado.IdUsuario, Is.Not.EqualTo(Guid.Empty));
}
```

**❌ Incorrecto:** NO instanciar la implementación real

```csharp
[Test]
public async Task CrearUsuario_UsuarioValido_RetornaRespuesta()
{
    // ❌ NUNCA hacer esto - testea la infraestructura, no la lógica
    var repositorio = new RepositorioUsuario(_contextoDb, mockLogger);
    var casoDeUso = new CrearUsuarioCasoDeUso(repositorio, mockLogger);
    
    // El test ahora depende de BD real, EF Core, etc.
}
```

### 4. Logging en Tests

**✅ Correcto:** Mockear `ILoggerPort`

```csharp
var mockLogger = new Mock<ILoggerPort>();

var casoDeUso = new MiCasoDeUso(mockRepositorio.Object, mockLogger.Object);

// ... ejecutar test ...

// Verificar que se logueó si es esperado
mockLogger.Verify(
    l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
    Times.Once);
```

### 5. Setup Común (Test Fixtures)

**Usar `SetUp` para código reutilizable:**

```csharp
[TestFixture]
public class CrearUsuarioCasoDeUsoPruebasUnitarias
{
    private Mock<IRepositorioUsuario> _mockRepositorio;
    private Mock<ILoggerPort> _mockLogger;
    private ICrearUsuarioCasoDeUso _casoDeUso;

    [SetUp]
    public void SetUp()
    {
        _mockRepositorio = new Mock<IRepositorioUsuario>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new CrearUsuarioCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Test]
    public async Task CrearUsuario_UsuarioValido_Exitoso()
    {
        // Setup específico del test
        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Usuario { IdUsuario = Guid.NewGuid() });

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(
            new CrearUsuarioRequest { Nombre = "Juan" },
            CancellationToken.None);

        // Assert
        Assert.That(resultado.IdUsuario, Is.Not.EqualTo(Guid.Empty));
    }
}
```

### 6. Verificación de Excepciones

**✅ Correcto:**

```csharp
[Test]
public void CrearUsuario_EmailVacio_LanzaValidacionDominioException()
{
    // Act & Assert
    var ex = Assert.ThrowsAsync<ValidacionDominioException>(
        async () => await _casoDeUso.EjecutarAsync(
            new CrearUsuarioRequest { Nombre = "Juan", Correo = "" },
            CancellationToken.None));

    Assert.That(ex.Message, Does.Contain("email"));
}

[Test]
public async Task ObtenerUsuario_UsuarioNoExiste_LanzaEntidadNoEncontradaException()
{
    // Arrange
    _mockRepositorio
        .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync((Usuario)null);

    // Act & Assert
    Assert.ThrowsAsync<EntidadNoEncontradaException>(
        async () => await _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
}
```

### 7. Uso de CancellationToken

**Siempre pasar `CancellationToken.None` en tests síncronos:**

```csharp
var resultado = await _casoDeUso.EjecutarAsync(
    new MiRequest(),
    CancellationToken.None);  // ✅ Correcto

// Para tests que necesitan cancelación:
var cts = new CancellationTokenSource();
var resultado = await _casoDeUso.EjecutarAsync(
    new MiRequest(),
    cts.Token);  // ✅ Correcto si necesitas cancelación
```

### 8. Aserciones Claras

**Usar NUnit assertions de forma clara:**

```csharp
// ✅ Correcto
Assert.That(resultado, Is.Not.Null);
Assert.That(resultado.IdUsuario, Is.Not.EqualTo(Guid.Empty));
Assert.That(resultado.Nombre, Is.EqualTo("Juan"));
Assert.That(lista, Has.Count.EqualTo(3));
Assert.That(lista, Contains.Item(elemento));
Assert.That(valor, Is.GreaterThan(0));

// ❌ Evitar (viejo estilo)
Assert.IsNotNull(resultado);
Assert.AreEqual("Juan", resultado.Nombre);
```

### 9. Datos de Prueba (Test Data Builders)

**Para tests complejos, usar builders:**

```csharp
public class UsuarioTestDataBuilder
{
    private Guid _idUsuario = Guid.NewGuid();
    private string _nombre = "Juan";
    private string _correo = "juan@example.com";

    public UsuarioTestDataBuilder ConNombre(string nombre)
    {
        _nombre = nombre;
        return this;
    }

    public UsuarioTestDataBuilder ConCorreo(string correo)
    {
        _correo = correo;
        return this;
    }

    public Usuario Build()
    {
        return new Usuario 
        { 
            IdUsuario = _idUsuario,
            Nombre = _nombre,
            Correo = _correo
        };
    }
}

[Test]
public async Task CrearUsuario_ConDatosComplejos_Exitoso()
{
    // Arrange
    var usuario = new UsuarioTestDataBuilder()
        .ConNombre("María González")
        .ConCorreo("maria@example.com")
        .Build();

    _mockRepositorio
        .Setup(r => r.CrearAsync(usuario, It.IsAny<CancellationToken>()))
        .ReturnsAsync(usuario);

    // Act & Assert
    var resultado = await _casoDeUso.EjecutarAsync(
        new CrearUsuarioRequest { Nombre = usuario.Nombre, Correo = usuario.Correo },
        CancellationToken.None);

    Assert.That(resultado.Nombre, Is.EqualTo("María González"));
}
```

### 10. Cobertura de Casos

**Escribir tests para:**
- ✅ Happy path (caso exitoso)
- ✅ Excepciones de negocio (EntidadNoEncontradaException, etc.)
- ✅ Validaciones (campos vacíos, inválidos)
- ✅ Condiciones límite (valores nulos, vacíos, máximos)

```csharp
[TestFixture]
public class ObtenerUsuarioCasoDeUsoPruebasUnitarias
{
    [Test]
    public async Task ObtenerUsuario_IdValido_RetornaUsuario() { } // Happy path

    [Test]
    public async Task ObtenerUsuario_IdNoExiste_LanzaExcepcion() { } // Excepción

    [Test]
    public async Task ObtenerUsuario_IdVacio_LanzaValidacionException() { } // Validación

    [Test]
    public async Task ObtenerUsuario_RepositorioFalla_LanzaErrorOperacion() { } // Error infraestructura
}
```

## Estructura de Carpetas para Tests

```
tests/
├── saludsa-{microservicio}-api/
│   ├── {Microservicio}.Api.PruebasUnitarias/
│   │   ├── {Dominio}/
│   │   │   ├── Aplicacion/
│   │   │   │   └── CasosDeUso/
│   │   │   │       └── {NombreCasoDeUso}CasoDeUsoPruebasUnitarias.cs
│   │   │   └── Dominio/
│   │   │       └── Entidades/
│   │   │           └── {NombreEntidad}PruebasUnitarias.cs
│   │   └── Builders/
│   │       └── {NombreEntidad}TestDataBuilder.cs
│   │
│   ├── {Microservicio}.Core.PruebasUnitarias/
│   │   └── ... similar structure
│   │
│   └── {Microservicio}.Infraestructura.PruebasUnitarias/
│       └── ... solo para tests de integración (si aplica)
```

## Checklist de Calidad

Antes de considerar una prueba lista:

- [ ] Nombre sigue patrón `[Método]_[Escenario]_[Resultado]`
- [ ] Estructura clara: Arrange, Act, Assert
- [ ] SOLO mockea puertos (interfaces), no implementaciones
- [ ] Verifica el comportamiento, no la implementación
- [ ] No depende de BD, filesystem, o servicios externos
- [ ] Assertions claras y específicas
- [ ] Maneja excepciones esperadas correctamente
- [ ] `CancellationToken.None` usado apropiadamente

## Notas Importantes

- **Pruebas Unitarias ≠ Pruebas de Integración**: Unit tests mockean puertos; tests de integración pueden usar BD real
- **NO usar `ILoggerPort` real**: Siempre mockear
- **Independencia**: Cada test debe poder ejecutarse solo, sin orden específico
- **Velocidad**: Tests unitarios deben ser muy rápidos (< 100ms por test)
- **Repetibilidad**: Mismo test = mismo resultado, siempre

---

**Framework**: NUnit 4.x
**Mocking**: Moq
**Última actualización**: 2026-04-08
