---
name: metodos-estaticos-sin-estado
description: Marca como static los métodos privados o internos que no leen ni modifican campos de instancia ni propiedades de instancia. Usar al refactorizar helpers, repositorios y servicios cuando Sonar S2325 o el IDE indiquen que el miembro puede ser estático.
---

# Métodos estáticos sin estado de instancia

## Regla

Un método **privado** o **interno** que:

- No usa **`this`**, ni campos de instancia, ni propiedades de instancia, ni eventos de instancia, y  
- No es un override explícito de polymorfismo de instancia,

debe declararse **`static`**.

## Beneficios

- Deja claro que el comportamiento **no depende** del estado del objeto.
- Permite llamadas sin instancia en contextos estáticos y ayuda al compilador/analizadores.
- Alinea con reglas tipo **Sonar S2325** ("Member can be marked as static").

## Ejemplo

```csharp
// Antes
private List<FilaDto> ConstruirFilas(List<Origen> items, Contexto ctx)
{
    // solo usa parámetros y llamadas estáticas
}

// Después
private static List<FilaDto> ConstruirFilas(List<Origen> items, Contexto ctx)
{
    // mismo cuerpo
}
```

## Excepciones

- Métodos que **podrían** volverse estáticos pero están en una **jerarquía** donde se pretende override en subclases (poco habitual en `private`).
- Métodos que aunque hoy no usen estado, el **diseño prevé** inyectar dependencia de instancia en la siguiente iteración: valorar si conviene estático o extraer a clase helper dedicada.

## Combinación con clase sellada

En `sealed class`, los `private` que no usan instancia son casi siempre candidatos a **`static`**.
