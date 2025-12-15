# 🔄 Refactorización: Uso del Formato Estándar `RespuestaApi<T>`

## 📋 **Resumen**

Se ha refactorizado el microservicio de Catálogos para utilizar el formato de respuesta estándar `RespuestaApi<T>` que ya se usa en todos los demás microservicios del monorepo, asegurando **consistencia** y **homogeneidad** en toda la arquitectura.

---

## ✅ **Cambios Realizados**

### **1. DTOs Actualizados** (`CatalogoDtos.cs`)

**ANTES:**
```csharp
public record PrecargarCatalogosRespuesta(
    bool Exitoso,
    int CatalogosActualizados,
    List<string> CatalogosActualizadosLista,
    List<string> Errores,
    DateTime FechaPrecarga
);

public record ObtenerCatalogoRespuesta<T>(
    bool Encontrado,
    T? Datos,
    DateTime? FechaCache
);
```

**DESPUÉS:**
```csharp
/// <summary>
/// Datos de precarga de catálogos (para usar dentro de RespuestaApi)
/// </summary>
public record PrecargarCatalogosDto(
    int CatalogosActualizados,
    List<string> Catalogos,
    DateTime FechaPrecarga
);
```

**Cambios:**
- ✅ Eliminado `bool Exitoso` → Ahora se maneja con `resultado.codigo` (200, 404, 500)
- ✅ Renombrado `CatalogosActualizadosLista` → `Catalogos` (más corto)
- ✅ Eliminado `List<string> Errores` → Ahora se maneja con `resultado.detalle`
- ✅ Eliminado `ObtenerCatalogoRespuesta<T>` → Los casos de uso retornan `T?` directamente

---

### **2. Casos de Uso Simplificados**

#### **PrecargarCatalogosCasoDeUso.cs**

**ANTES:**
```csharp
public async Task<PrecargarCatalogosRespuesta> EjecutarAsync(...)
{
    var errores = new List<string>();
    
    try {
        await _affinityCliente.AutenticarAsync(...);
    }
    catch (Exception ex) {
        errores.Add($"Autenticación: {ex.Message}");
        return new PrecargarCatalogosRespuesta(false, 0, [], errores, DateTime.UtcNow);
    }
    
    // ...
    
    return new PrecargarCatalogosRespuesta(
        Exitoso: errores.Count == 0,
        CatalogosActualizados: catalogosActualizados.Count,
        CatalogosActualizadosLista: catalogosActualizados,
        Errores: errores,
        FechaPrecarga: DateTime.UtcNow
    );
}
```

**DESPUÉS:**
```csharp
public async Task<PrecargarCatalogosDto> EjecutarAsync(...)
{
    // Autenticar (si falla, lanza excepción para manejo en controlador)
    await _affinityCliente.AutenticarAsync(...);
    
    // ...
    
    return new PrecargarCatalogosDto(
        CatalogosActualizados: catalogosActualizados.Count,
        Catalogos: catalogosActualizados,
        FechaPrecarga: DateTime.UtcNow
    );
}
```

**Cambios:**
- ✅ Las excepciones de autenticación se **propagan** al controlador
- ✅ Eliminada la lista de `errores` (se loguean pero no se retornan)
- ✅ Retorna un DTO simple

#### **ObtenerCatalogoCasoDeUso.cs**

**ANTES:**
```csharp
public async Task<ObtenerCatalogoRespuesta<T>> EjecutarAsync<T>(...)
{
    var datos = await _cache.ObtenerAsync<T>(clave, ...);
    
    if (datos == null)
        return new ObtenerCatalogoRespuesta<T>(false, default, null);
    
    return new ObtenerCatalogoRespuesta<T>(true, datos, DateTime.UtcNow);
}
```

**DESPUÉS:**
```csharp
public async Task<T?> EjecutarAsync<T>(...)
{
    var datos = await _cache.ObtenerAsync<T>(clave, ...);
    
    if (datos == null)
        _logger.LogWarning("Catálogo no encontrado");
    
    return datos;  // El controlador envuelve en RespuestaApi<T>
}
```

**Cambios:**
- ✅ Retorna `T?` directamente (null si no se encuentra)
- ✅ El controlador se encarga de envolver en `RespuestaApi<T>`

---

### **3. Controlador Actualizado** (`CatalogoControlador.cs`)

#### **Endpoint POST /precargar**

**ANTES:**
```csharp
[HttpPost("precargar")]
[ProducesResponseType(typeof(PrecargarCatalogosRespuesta), 200)]
public async Task<IActionResult> PrecargarCatalogos(...)
{
    var resultado = await _precargarCatalogos.EjecutarAsync(...);
    
    if (resultado.Exitoso)
        return Ok(resultado);
    else
        return Ok(resultado); // 200 con errores
}
```

**DESPUÉS:**
```csharp
[HttpPost("precargar")]
[ProducesResponseType(typeof(RespuestaApi<PrecargarCatalogosDto>), 200)]
[ProducesResponseType(typeof(RespuestaApi), 500)]
public async Task<IActionResult> PrecargarCatalogos(...)
{
    try
    {
        var resultado = await _precargarCatalogos.EjecutarAsync(...);
        
        return Ok(RespuestaApi<PrecargarCatalogosDto>.Exito(
            resultado,
            $"Precarga completada: {resultado.CatalogosActualizados} catálogos"
        ));
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error al precargar catálogos");
        
        return StatusCode(500, RespuestaApi.Error(
            500,
            "Error al precargar catálogos de Affinity",
            ex.Message
        ));
    }
}
```

#### **Endpoints GET (ejemplo: /provincias)**

**ANTES:**
```csharp
[HttpGet("provincias")]
[ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Provincia>>), 200)]
public async Task<IActionResult> ObtenerProvincias(...)
{
    var resultado = await _obtenerCatalogo.EjecutarAsync<List<Provincia>>("provincias", ...);
    return resultado.Encontrado 
        ? Ok(resultado) 
        : NotFound(new { mensaje = "Catálogo no encontrado" });
}
```

**DESPUÉS:**
```csharp
[HttpGet("provincias")]
[ProducesResponseType(typeof(RespuestaApi<List<Provincia>>), 200)]
[ProducesResponseType(typeof(RespuestaApi), 404)]
public async Task<IActionResult> ObtenerProvincias(...)
{
    var datos = await _obtenerCatalogo.EjecutarAsync<List<Provincia>>("provincias", ...);
    
    if (datos == null)
        return NotFound(RespuestaApi.Error(
            404, 
            "Catálogo no encontrado en caché", 
            "Ejecuta POST /precargar primero"
        ));
    
    return Ok(RespuestaApi<List<Provincia>>.Exito(
        datos, 
        "Provincias obtenidas desde caché"
    ));
}
```

**Cambios:**
- ✅ Try-catch para manejo de excepciones
- ✅ Uso de `RespuestaApi.Error()` para errores
- ✅ Uso de `RespuestaApi<T>.Exito()` para respuestas exitosas
- ✅ Códigos HTTP apropiados (404 para no encontrado, 500 para errores)

---

## 🎯 **Formato de Respuesta Estándar**

### **Respuesta Exitosa (200)**

```json
{
  "data": {
    "catalogosActualizados": 114,
    "catalogos": ["provincias", "generos", "..."],
    "fechaPrecarga": "2025-12-15T..."
  },
  "resultado": {
    "codigo": 200,
    "mensaje": "Precarga completada: 114 catálogos actualizados",
    "detalle": []
  }
}
```

### **Respuesta con Error (500)**

```json
{
  "data": null,
  "resultado": {
    "codigo": 500,
    "mensaje": "Error al precargar catálogos de Affinity",
    "detalle": ["Response status code does not indicate success: 404"]
  }
}
```

### **Catálogo No Encontrado (404)**

```json
{
  "data": null,
  "resultado": {
    "codigo": 404,
    "mensaje": "Catálogo no encontrado en caché",
    "detalle": ["Ejecuta POST /precargar primero"]
  }
}
```

---

## 🚀 **Beneficios**

✅ **Consistencia:** Mismo formato que `Autenticacion`, `Reportes`, `Usuarios`, `Menu`, `Perfil`  
✅ **Frontend Unificado:** Una sola lógica para parsear todas las respuestas  
✅ **Mantenibilidad:** Cambios centralizados en `SaludSa.Compartido`  
✅ **Mejor Experiencia:** Mensajes claros y códigos HTTP estándar  
✅ **Swagger Mejorado:** Documentación automática más clara

---

## 📦 **Archivos Modificados**

1. ✅ `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Aplicacion/Contratos/CatalogoDtos.cs`
2. ✅ `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Aplicacion/CasosDeUso/PrecargarCatalogosCasoDeUso.cs`
3. ✅ `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Aplicacion/CasosDeUso/ObtenerCatalogoCasoDeUso.cs`
4. ✅ `src/saludsa-catalogos-api/SaludSa.Catalogos.Api/PuntosFinales/Catalogo/v1/CatalogoControlador.cs`
5. ✅ `GUIA-PRUEBAS-CATALOGOS.md` (documentación actualizada)
6. ✅ `ARQUITECTURA-CATALOGOS.md` (documentación actualizada)

---

## ✅ **Estado**

- **Compilación:** ✅ Exitosa (sin errores)
- **Documentación:** ✅ Actualizada
- **Formato:** ✅ Consistente con otros microservicios
- **Testing:** ⏳ Pendiente de prueba con Redis y Affinity

---

## 📝 **Próximos Pasos**

1. ✅ Compilado y verificado
2. 🔄 Probar el endpoint `/precargar` con Redis local
3. 🔄 Verificar formato de respuesta en Swagger
4. 🔄 Commit y push de cambios

