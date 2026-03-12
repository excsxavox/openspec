---
name: constantes-cadenas-repetidas
description: Usar constantes para cadenas de texto repetidas. Las cadenas literales que se repiten en el código deben extraerse a constantes con nombre descriptivo. Se aplica siempre que se genere o modifique código.
---

# Constantes para Cadenas Repetidas

## Regla General

**OBLIGATORIO**: Toda cadena de texto literal que aparezca más de una vez en un mismo archivo (o que tenga significado de negocio compartido) debe definirse como constante con nombre descriptivo y reutilizarse.

## Beneficios

- Evita errores de tipeo al repetir la misma cadena.
- Facilita cambios en un solo punto.
- Mejora la legibilidad y el mantenimiento.
- Alinea con buenas prácticas y análisis estático (SonarQube, etc.).

## Convención de Nombres (proyecto)

- **Constantes**: `MAYUSCULAS_CON_GUION_BAJO` (según reglas de codificación del proyecto).
- Nombre descriptivo del significado, no del valor: por ejemplo `JSON_OBJETO_VACIO` en lugar de `CADENA_LLAVES`.

## Dónde Definir la Constante

- **Uso solo en una clase**: constante privada en esa clase (`private const string NOMBRE = "valor";`).
- **Uso en varios archivos del mismo ensamblado**: constante en una clase estática compartida o en un archivo de constantes del módulo.
- **Valores de configuración o mensajes**: considerar recursos (.resx) o constantes en un único lugar.

## Ejemplos

### ❌ Incorrecto (cadena repetida)

```csharp
if (string.IsNullOrWhiteSpace(responseJson)) return "{}";
// ...
return new Respuesta { ResultadoJson = resultado ?? "{}" };
// ...
return new Respuesta { ResultadoJson = "{}" };
```

### ✅ Correcto (constante)

```csharp
private const string JSON_OBJETO_VACIO = "{}";

if (string.IsNullOrWhiteSpace(responseJson)) return JSON_OBJETO_VACIO;
// ...
return new Respuesta { ResultadoJson = resultado ?? JSON_OBJETO_VACIO };
// ...
return new Respuesta { ResultadoJson = JSON_OBJETO_VACIO };
```

### Cuándo no extraer

- Cadenas que aparecen una sola vez y son muy específicas del contexto (por ejemplo un mensaje de error único).
- Cadenas que forman parte de formato compuesto y no se reutilizan (por ejemplo en interpolación o `string.Format` con un único uso).

## Resumen

Al escribir o revisar código, identificar cadenas repetidas y reemplazarlas por constantes con nombre claro y convención `MAYUSCULAS_CON_GUION_BAJO`.
