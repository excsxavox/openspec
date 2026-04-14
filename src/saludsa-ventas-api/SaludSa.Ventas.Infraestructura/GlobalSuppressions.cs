using System.Diagnostics.CodeAnalysis;

// CA1862 en repositorios: comparaciones insensibles a mayúsculas en LINQ traducido por EF Core.
// string.Equals(..., StringComparison) y sobrecargas similares suelen no traducirse a SQL.
// Patrón usado: Trim().ToUpper() / ToLower() en expresiones de consulta y constantes normalizadas en memoria.
[assembly: SuppressMessage(
    "Performance",
    "CA1862",
    Scope = "namespaceanddescendants",
    Target = "SaludSa.Ventas.Infraestructura.Repositorios",
    Justification =
        "Consultas LINQ a EF Core: comparaciones con StringComparison no son traducibles de forma fiable; "
        + "se usa normalización explícita (p. ej. Trim().ToUpper()) en la expresión traducida.")]
