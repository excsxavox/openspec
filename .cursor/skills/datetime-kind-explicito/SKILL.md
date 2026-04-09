---
name: datetime-kind-explicito
description: Al construir DateTime con new DateTime(año, mes, día, ...) en C#, especificar siempre DateTimeKind explícito. Usar al crear límites de mes, fechas de informe, o cuando Roslyn/Sonar marquen DateTime sin Kind.
---

# DateTimeKind explícito al crear DateTime

## Regla

Todo **`new DateTime(...)`** que use el constructor con componentes de calendario debe indicar **`DateTimeKind`** de forma explícita (no depender del valor por defecto implícito del analizador).

## Elección de Kind

| Contexto | Kind recomendado |
|----------|------------------|
| Primer/último día de mes para lógica de negocio que compara con fechas de BD o DTO sin zona fija | `DateTimeKind.Unspecified` |
| Marca temporal alineada a UTC (APIs, almacenamiento UTC) | `DateTimeKind.Utc` |
| Hora local explícita del usuario/servidor | `DateTimeKind.Local` |

En reportes y cortes por **mes calendario** derivados de `DateTime?` del cliente, **`Unspecified`** suele ser el criterio correcto para medianoche del día 1.

## Patrón

```csharp
var inicioMes = new DateTime(anio, mes, 1, 0, 0, 0, DateTimeKind.Unspecified);
```

Si el constructor de 3 argumentos es suficiente y el analizador exige Kind, usar el de 7 argumentos con hora `0,0,0` y el `DateTimeKind` elegido.

## Alternativas

- Preferir **`DateOnly`** cuando el dominio es solo fecha (sin hora); sigue siendo válido envolver con `DateOnly.FromDateTime` cuando el resto del pipeline usa `DateTime`.
- Fechas parseadas con `DateTimeStyles.RoundtripKind` ya traen Kind según el string; no sustituye la regla para **`new DateTime(...)`** puro.

## Cuándo no forzar cambios masivos

- Código legado auditado que ya usa `DateTime.SpecifyKind` o convenciones documentadas distintas: al **tocar** el archivo, alinear el tramo modificado a esta regla.
