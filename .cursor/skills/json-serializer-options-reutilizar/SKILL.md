---
name: json-serializer-options-reutilizar
description: Evita instanciar JsonSerializerOptions en cada llamada a JsonSerializer.Serialize/Deserialize; reutiliza instancias readonly estáticas o de campo. Usar al serializar JSON en C# (System.Text.Json), al armar cuerpos HTTP, logs o DTOs, o cuando Sonar/analizadores marquen creación repetida de opciones.
---

# Reutilizar JsonSerializerOptions

## Regla

**No crear** `new JsonSerializerOptions { ... }` dentro de métodos que se ejecutan muchas veces (cada request, cada fila, cada ítem). **Sí reutilizar** una única instancia inmutable compartida.

## Patrón obligatorio

- En clases **estáticas**: `private static readonly JsonSerializerOptions` con la configuración necesaria.
- En **instancias** (servicios scoped/singleton): `private static readonly` si la configuración es idéntica para todos, o `readonly` en ctor solo si debe variar por instancia (poco frecuente).

```csharp
private static readonly JsonSerializerOptions OpcionesJsonCamelCase = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

// Uso
return JsonSerializer.Serialize(objeto, OpcionesJsonCamelCase);
```

## Restricciones

- **No mutar** la instancia compartida después de crearla (no asignar propiedades en runtime sobre el mismo objeto que usa todo el ensamblado).
- Si hace falta **otro perfil** (p. ej. ignorar nulls), crear un **segundo** `static readonly` con nombre distinto, no reutilizar uno y cambiarlo.

## Cuándo no aplica

- Código de **pruebas unitarias** donde la claridad local importa más que el micro-rendimiento.
- Uso puntual **una sola vez** al arranque (p. ej. configuración única en `Program.cs`).

## Relación con otras reglas

- Cumple avisos de analizadores/Sonar sobre **allocations** innecesarias y consistencia de serialización.
