---
description: Eliminación de código duplicado - Análisis (Pasos 1-4)
---

# Eliminación de Código Duplicado - Análisis

Parte 1 de 3. Consulta, análisis y priorización de duplicación.

**Ver refactorización:** `@duplication-fix-refactor`  
**Ver validación:** `@duplication-fix-validation`

---

## 📋 Pre-requisitos

Antes de ejecutar el workflow, asegúrate de tener:

1. **Token de SonarQube** configurado en variables de entorno:
   - Windows PowerShell: `$env:SONAR_TOKEN="squ_your_token_here"`
   - Linux/Mac: `export SONAR_TOKEN="squ_your_token_here"`

2. **Python 3.7+** instalado con la librería `requests`:
   ```bash
   pip install requests
   ```

3. **Datos del proyecto** (usualmente ya configurados):
   - `SONAR_HOST`: URL del servidor SonarQube
   - `PROJECT_KEY`: Clave del proyecto en SonarQube (ej: `productos-digitales_rgs00200`)

---

## Paso 1: Consultar Duplicación de Código en SonarQube

Ejecutar el script de exportación para obtener el reporte actualizado de duplicación:

// turbo
```powershell
cd sonar_report
python sonar_duplication_exporter.py --token $env:SONAR_TOKEN --host "https://sonar.pichincha.com" --project "productos-digitales_rgs00200"
```

**Resultado esperado:**
- `duplicates_by_file.json`: Densidad de duplicación por cada archivo/componente
- `duplication.json`: Métricas globales (densidad, líneas, bloques, archivos duplicados)
- Resumen estadístico en consola (métricas del proyecto, top 10 archivos más duplicados)

---

## Paso 2: Analizar los Reportes JSON

Lee los archivos JSON generados para identificar archivos con mayor duplicación:

**Acción:** Cascade debe leer ambos archivos y analizar:
- **Total de duplicación del proyecto** (densidad, líneas, bloques)
- **Top 20 archivos con mayor densidad de duplicación** (ordenar por `duplicated_lines_density`)
- **Threshold de intervención**: Archivos con densidad > 10%
- **Archivos críticos**: Services, Controllers, Repositories con duplicación > 5%

**Comandos internos:**
```
read_file sonar_report/duplication.json
read_file sonar_report/duplicates_by_file.json
```

---

## Paso 3: Priorizar y Planificar Refactorización

Cascade debe crear un plan de refactorización basado en prioridades:

**Criterios de priorización:**
1. **Densidad > 30%** → Refactorización urgente
2. **Densidad 15-30%** → Refactorización prioritaria
3. **Densidad 10-15%** → Refactorización recomendada
4. **Services/Controllers** → Mayor impacto en mantenibilidad
5. **Utilities/Helpers** → Candidatos para consolidación
6. **Tests duplicados** → Crear test helpers/fixtures

**Acción:** Generar un plan con `update_plan` que incluya:
- Grupos de archivos por nivel de duplicación
- Técnica de refactorización sugerida para cada grupo
- Número estimado de extracciones/consolidaciones

---

## Paso 4: Obtener Detalles de Duplicación

Para cada archivo priorizado, Cascade debe obtener los bloques duplicados específicos:

### 4.1. Consultar API de duplicaciones

Usar el endpoint de SonarQube para obtener bloques duplicados:

```powershell
curl -u ${env:SONAR_TOKEN}: "https://sonar.pichincha.com/api/duplications/show?key=<component_key>" | ConvertFrom-Json | ConvertTo-Json -Depth 10 > duplications_detail.json
```

**Donde:**
- `<component_key>`: La key del componente desde `duplicates_by_file.json` (ej: `productos-digitales_rgs00200:src/main/java/com/.../Service.java`)

**Resultado:**
- Bloques exactos de código duplicado (líneas de inicio/fin)
- Referencias a otros archivos donde aparece el mismo código
- Número de duplicaciones del bloque

---

## 🛠️ Técnicas Rápidas por Nivel de Duplicación

### Densidad > 30% (Crítica)
- **Síntoma:** Copy-paste masivo, posiblemente clases enteras duplicadas
- **Solución:** Extract Superclass, Extract Module, Strategy Pattern
- **Prioridad:** ALTA - Refactorizar inmediatamente

### Densidad 15-30% (Alta)
- **Síntoma:** Bloques grandes repetidos en múltiples métodos
- **Solución:** Extract Method, Template Method, Extract Utility Class
- **Prioridad:** MEDIA-ALTA - Refactorizar en esta iteración

### Densidad 10-15% (Moderada)
- **Síntoma:** Métodos similares con pequeñas variaciones
- **Solución:** Extract Method with Parameters, Strategy Pattern
- **Prioridad:** MEDIA - Refactorizar si hay tiempo

### Densidad 5-10% (Baja)
- **Síntoma:** Fragmentos pequeños repetidos
- **Solución:** Extract Method, inline constants, utility methods
- **Prioridad:** BAJA - Opcional, bajo impacto

### Densidad < 5% (Muy Baja)
- **Síntoma:** Duplicación mínima, posiblemente inevitable
- **Solución:** NO refactorizar (over-engineering risk)
- **Prioridad:** IGNORAR - Enfocarse en otros archivos

---

## ⚠️ Advertencias

### ❌ NO Refactorizar Automáticamente:

- Código autogenerado (Lombok, MapStruct, QueryDSL, etc.)
- Tests de integración con setup complejo (pueden tener duplicación intencionada)
- Código legacy con 0% de cobertura (refactorizar solo después de agregar tests)
- Archivos con densidad < 10% (bajo ROI, priorizar otros)
- Código deprecated que será eliminado próximamente

### 🔍 Revisar Manualmente:

- **Duplicación en tests:** Puede indicar falta de fixtures/helpers, crear test utilities
- **Duplicación en DTOs:** Evaluar si realmente son similares o conceptos diferentes
- **Duplicación > 50%:** Puede indicar copy-paste de clases completas, considerar herencia/composición
- **Duplicación cross-module:** Puede indicar necesidad de módulo compartido

---

**Continuar con:** `@duplication-fix-refactor`
