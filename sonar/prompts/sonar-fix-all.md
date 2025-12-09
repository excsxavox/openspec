---
description: Consulta issues de SonarQube y corrige todos los errores automáticamente sin afectar lógica
auto_execution_mode: 3
---

# Workflow: Corrección Automatizada de Issues de SonarQube

Este workflow automatiza el proceso completo de consulta, análisis y corrección de issues de SonarQube.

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

## 🚀 Pasos del Workflow

### 1. **Consultar Issues de SonarQube**

Ejecutar el script de exportación para obtener el reporte actualizado de issues:

// turbo
```powershell
cd sonar_report
python sonar_issues_exporter.py --token $env:SONAR_TOKEN --host "https://sonar.pichincha.com" --project "productos-digitales_rgs00200" --output sonar_issues_open.csv --json-output sonar_issues_open.json
```

**Resultado esperado:**
- `sonar_issues_open.csv`: Reporte CSV con todos los issues abiertos
- `sonar_issues_open.json`: Reporte JSON estructurado con metadata completa
- Resumen estadístico en consola (tipos, severidades, top reglas)

---

### 2. **Analizar el Reporte JSON**

Lee el archivo JSON generado para obtener la lista completa de issues a corregir:

**Acción:** Cascade debe leer `sonar_report/sonar_issues_open.json` y analizar:
- Total de issues
- Distribución por severidad (BLOCKER, CRITICAL, MAJOR, MINOR, INFO)
- Distribución por tipo (BUG, CODE_SMELL, VULNERABILITY)
- Top 10 reglas más frecuentes
- Archivos más afectados

**Comando interno:**
```
read_file sonar_report/sonar_issues_open.json
```

---

### 3. **Priorizar y Planificar Correcciones**

Cascade debe crear un plan de corrección basado en prioridades:

**Criterios de priorización:**
1. **BLOCKER** → Máxima prioridad
2. **CRITICAL** → Alta prioridad
3. **BUG** (type) → Antes que CODE_SMELL
4. **VULNERABILITY** → Antes que CODE_SMELL
5. **MAJOR** → Media prioridad
6. **MINOR** → Baja prioridad

**Acción:** Generar un plan con `update_plan` que incluya:
- Grupos de issues por archivo (para corregir en batch)
- Prioridad de cada grupo
- Número estimado de correcciones por grupo

---

### 4. **Corregir Issues Sistemáticamente**

Para cada archivo con issues, Cascade debe:

**4.1. Leer el archivo afectado**
```
read_file <ruta_completa_del_archivo>
```

**4.2. Identificar las líneas exactas con issues** (del JSON)
- Campo `line`: Línea donde ocurre el issue
- Campo `message`: Descripción del problema
- Campo `rule`: Regla violada (ej: `java:S1104`, `java:S2095`)

**4.3. Aplicar correcciones con `edit` o `multi_edit`**

**Reglas de corrección (CRÍTICAS - NO VIOLAR):**
- ✅ **NO CAMBIAR LA LÓGICA DE NEGOCIO**: Solo corregir code smells, no alterar comportamiento
- ✅ **NO ELIMINAR FUNCIONALIDAD**: Refactorizar sin perder features
- ✅ **NO BORRAR TESTS**: Nunca eliminar o debilitar tests existentes
- ✅ **PRESERVAR APIs PÚBLICAS**: No cambiar firmas de métodos públicos
- ✅ **MANTENER COMPATIBILIDAD**: No romper contratos de interfaz
- ✅ **SEGUIR CLEAN CODE**: Aplicar reglas de `clean_code.md`
- ✅ **RESPETAR HEXAGONAL**: Mantener separación de capas según `hexagonal_structure.md`

**Tipos de correcciones comunes:**

| Regla SonarQube | Corrección | Ejemplo |
|-----------------|------------|---------|
| `java:S1104` | Campos públicos → privados + getters/setters | `public String name;` → `private String name; public String getName() {...}` |
| `java:S1068` | Eliminar campos no usados | Borrar variable nunca leída |
| `java:S2095` | Recursos sin cerrar → try-with-resources | `InputStream is = ...;` → `try (InputStream is = ...) {...}` |
| `java:S112` | No lanzar Exception genérica | `throw new Exception()` → `throw new CustomException()` |
| `java:S2139` | No loguear y relanzar excepción | Elegir: log O rethrow (no ambos) |
| `java:S1854` | Dead stores → eliminar asignaciones inútiles | Borrar `x = 5;` si nunca se usa después |
| `java:S125` | Código comentado → eliminar | Borrar bloques comentados |
| `java:S6355` | @Deprecated sin argumentos → agregar `since`/`forRemoval` | `@Deprecated(since="2.0", forRemoval=true)` |

**4.4. Aplicar correcciones en batch (por archivo)**

Usar `multi_edit` para corregir múltiples issues del mismo archivo en una sola operación:

```
multi_edit 
  file_path: <ruta_archivo>
  edits:
    - old_string: <código_original_1>
      new_string: <código_corregido_1>
    - old_string: <código_original_2>
      new_string: <código_corregido_2>
  explanation: "Corrige issues de SonarQube: java:S1104, java:S2095 en <archivo>"
```

---

### 5. **Verificar Correcciones Incrementales**

Después de corregir cada grupo de 3-5 archivos, ejecutar tests para validar:

// turbo
```powershell
./gradlew --no-daemon test --tests "*" -x integrationTest
```

**Si los tests FALLAN:**
- ❌ **NO CONTINUAR** con más correcciones
- 🔍 Analizar el error en detalle
- 🔄 Revertir la última corrección que rompió el test
- ✅ Ajustar la corrección para preservar comportamiento

**Si los tests PASAN:**
- ✅ Continuar con el siguiente grupo de archivos

---

### 6. **Ejecutar Build Completo**

Una vez corregidos todos los issues (o al menos los prioritarios), ejecutar build completo:

// turbo
```powershell
./gradlew --no-daemon --warning-mode all clean build
```

**Validaciones:**
- ✅ Compilación exitosa
- ✅ Todos los tests pasan (unit + integration)
- ✅ JaCoCo coverage ≥ 85%
- ✅ No hay warnings de deprecación críticos

---

### 7. **Re-Ejecutar Análisis de SonarQube**

Subir el código corregido a SonarQube para verificar que los issues fueron resueltos:

```powershell
./gradlew --no-daemon sonar `
  -Dsonar.token=$env:SONAR_TOKEN `
  -Dsonar.host.url="https://sonar.pichincha.com" `
  -Dsonar.projectKey="productos-digitales_rgs00200"
```

**Verificación:**
- Esperar 2-3 minutos a que SonarQube procese el análisis
- Re-ejecutar paso 1 para descargar el nuevo reporte
- Comparar totales: issues antes vs después
- Validar que issues BLOCKER/CRITICAL = 0

---

### 8. **Generar Reporte Final**

Cascade debe crear un resumen markdown con:

**Archivo:** `SONAR_FIX_REPORT.md`

**Contenido:**
```markdown
# 🔧 Reporte de Corrección de Issues de SonarQube

**Fecha:** [fecha_actual]
**Proyecto:** productos-digitales_rgs00200

## 📊 Resumen Ejecutivo

| Métrica | Antes | Después | Mejora |
|---------|-------|---------|--------|
| Total Issues | XXX | YYY | ZZZ (XX%) |
| BLOCKER | X | 0 | ✅ |
| CRITICAL | Y | 0 | ✅ |
| MAJOR | Z | W | ... |

## 🛠️ Correcciones Aplicadas

### Archivos Modificados: XX

1. **src/main/java/.../Service.java**
   - ❌ java:S1104: Campos públicos → privados
   - ❌ java:S2095: Try-with-resources aplicado
   - ✅ Tests: PASSED

2. **src/main/java/.../Controller.java**
   - ❌ java:S112: Exception genérica → CustomException
   - ✅ Tests: PASSED

[...]

## ✅ Validaciones

- [x] Build: SUCCESS
- [x] Tests: 100% PASSED
- [x] Coverage: 87% (target: ≥85%)
- [x] SonarQube Quality Gate: PASSED

## 🚀 Próximos Pasos

- [ ] Revisar PRs con los cambios
- [ ] Ejecutar regresión completa en QA
- [ ] Monitorear métricas en próximo análisis
```

---

## 🎯 Criterios de Éxito

El workflow se considera exitoso cuando:

1. ✅ **Issues BLOCKER** = 0
2. ✅ **Issues CRITICAL** = 0
3. ✅ **Issues MAJOR** reducidos en ≥80%
4. ✅ **Todos los tests pasan** (unit + integration)
5. ✅ **Build completo exitoso** sin warnings críticos
6. ✅ **Coverage ≥ 85%** (según JaCoCo)
7. ✅ **Lógica de negocio preservada** (validado por tests)
8. ✅ **No regresiones** en funcionalidad existente

---

## ⚠️ Advertencias y Limitaciones

### ❌ NO Corregir Automáticamente:
- Issues marcados como `WONTFIX` o `FALSE_POSITIVE` en SonarQube
- Issues en código autogenerado (clases de MapStruct, Lombok, etc.)
- Issues que requieran decisiones de arquitectura (ej: cambiar framework)
- Issues que afecten contratos públicos sin validación previa

### 🔍 Revisar Manualmente:
- Issues de tipo `VULNERABILITY` (requieren análisis de seguridad)
- Issues con `effort > 1h` (pueden requerir refactoring mayor)
- Issues en archivos críticos (ej: configuración de seguridad)

### 🛑 Detener el Workflow Si:
- Los tests fallan después de una corrección
- El build falla con errores de compilación
- Se detectan regresiones en funcionalidad
- El coverage cae por debajo del 85%

---

## 📚 Referencias

- **Clean Code Rules**: `.windsurf/rules/clean_code.md`
- **Hexagonal Structure**: `.windsurf/rules/hexagonal_structure.md`
- **Quality Rules**: `.windsurf/rules/java_spring_quality.md`
- **SonarQube Export**: `sonar_report/README_SONAR_EXPORT.md`

---

## 🤖 Uso con Cascade

Para ejecutar este workflow, simplemente escribe:

```
/sonar-fix-all
```

Cascade ejecutará todos los pasos automáticamente, con validaciones incrementales para garantizar que no se rompa la funcionalidad existente.