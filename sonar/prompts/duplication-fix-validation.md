---
description: Eliminación de código duplicado - Validación (Pasos 9-11)
---

# Eliminación de Código Duplicado - Validación

Parte 3 de 3. Validación, build, re-análisis y reportes.

**Ver análisis:** `@duplication-fix-analysis`  
**Ver refactorización:** `@duplication-fix-refactor`

---

## Paso 9: Ejecutar Build Completo

Una vez refactorizados los archivos prioritarios (densidad > 15%), ejecutar build completo:

// turbo
```powershell
./gradlew --no-daemon --warning-mode all clean build
```

**Validaciones:**
- ✅ Compilación exitosa
- ✅ Todos los tests pasan (unit + integration)
- ✅ JaCoCo coverage ≥ 85% (o al menos igual que antes)
- ✅ No hay warnings de deprecación críticos
- ✅ Checkstyle/PMD pasan (si están configurados)

---

## Paso 10: Re-Ejecutar Análisis de SonarQube

Subir el código refactorizado a SonarQube para verificar reducción de duplicación:

```powershell
./gradlew --no-daemon sonar `
  -Dsonar.token=$env:SONAR_TOKEN `
  -Dsonar.host.url="https://sonar.pichincha.com" `
  -Dsonar.projectKey="productos-digitales_rgs00200"
```

**Verificación:**
- Esperar 2-3 minutos a que SonarQube procese el análisis
- Re-ejecutar paso 1 para descargar el nuevo reporte
- Comparar métricas:
  - `duplicated_lines_density`: Debe reducirse en ≥30%
  - `duplicated_blocks`: Debe reducirse significativamente
  - `duplicated_files`: Archivos sin duplicación deben aumentar

---

## Paso 11: Generar Reporte Final

Cascade debe crear un resumen markdown con:

**Archivo:** `DUPLICATION_FIX_REPORT.md`

**Contenido:**
```markdown
# 🔧 Reporte de Eliminación de Código Duplicado

**Fecha:** [fecha_actual]
**Proyecto:** productos-digitales_rgs00200

## 📊 Resumen Ejecutivo

| Métrica | Antes | Después | Mejora |
|---------|-------|---------|--------|
| Densidad Duplicación | XX.X% | YY.Y% | ZZ.Z% |
| Líneas Duplicadas | XXXX | YYYY | ZZZZ (XX%) ↓ |
| Bloques Duplicados | XX | YY | ZZ (XX%) ↓ |
| Archivos Duplicados | XX | YY | ZZ (XX%) ↓ |

## 🛠️ Refactorizaciones Aplicadas

### Archivos Refactorizados: XX

#### 1. **src/main/java/.../UserService.java**
   - **Densidad antes:** 35.5%
   - **Densidad después:** 8.2%
   - **Técnica:** Extract Method + Utility Class
   - **Bloques eliminados:** 4
   - ✅ Tests: PASSED

**Cambios:**
- Extraído método `validateRequest()` (repetido 6 veces)
- Creado `ValidationUtils` para lógica común de validación
- Consolidado manejo de errores

---

#### 2. **src/main/java/.../ProductController.java**
   - **Densidad antes:** 28.3%
   - **Densidad después:** 5.1%
   - **Técnica:** Template Method Pattern
   - **Bloques eliminados:** 3
   - ✅ Tests: PASSED

**Cambios:**
- Creado `BaseController` con flujo común de request handling
- Extraído método abstracto `processRequest()`
- Eliminado código duplicado de logging y error handling

---

### Nuevas Clases Creadas

#### 1. **infrastructure/utils/ValidationUtils.java**
- Consolida 12 métodos de validación duplicados
- Usado por: UserService, ProductService, OrderService, PaymentService

#### 2. **domain/model/common/BaseEntity.java**
- Campos comunes de auditoría (createdAt, updatedAt, createdBy)
- Extendido por: 8 entidades

#### 3. **application/controller/BaseController.java**
- Flujo común de request/response handling
- Manejo centralizado de excepciones
- Extendido por: 5 controllers

---

## ✅ Validaciones

- [x] Build: SUCCESS
- [x] Tests: 100% PASSED (XXX tests)
- [x] Coverage: XX% (target: ≥85%)
- [x] SonarQube Quality Gate: PASSED
- [x] Duplicación reducida en: XX%
- [x] No regresiones detectadas

## 📈 Métricas de Calidad

| Métrica | Valor | Estado |
|---------|-------|--------|
| Maintainability Rating | A | ✅ |
| Reliability Rating | A | ✅ |
| Security Rating | A | ✅ |
| Code Coverage | XX% | ✅ |
| Technical Debt | Xh | ✅ Reducido |

## 🎯 Archivos Pendientes (Baja Prioridad)

Archivos con duplicación < 10% que no requieren refactorización inmediata:

1. **TestHelper.java** - 8.5% (tests utils, riesgo bajo)
2. **ConfigMapper.java** - 7.2% (configuración, stable)
3. **DTOAssembler.java** - 6.8% (mapeo simple, low impact)

## 🚀 Próximos Pasos

- [ ] Revisar PRs con los cambios
- [ ] Ejecutar regresión completa en QA
- [ ] Documentar nuevas utility classes
- [ ] Considerar refactorización adicional de archivos < 10% en siguiente sprint
- [ ] Establecer umbral de duplicación en CI/CD (< 5%)

## 📚 Lecciones Aprendidas

1. **Extract Method:** Técnica más efectiva para duplicación local (misma clase)
2. **Utility Classes:** Ideal para lógica de validación/formateo repetida
3. **Template Method:** Excelente para flujos similares con variaciones
4. **Base Classes:** Reduce duplicación de infraestructura (auditoría, JPA, etc.)
5. **Tests críticos:** Refactorización segura solo con cobertura ≥85%
```

---

## 🎯 Criterios de Éxito

El workflow se considera exitoso cuando:

1. ✅ **Densidad de duplicación** reducida en ≥30%
2. ✅ **Archivos con densidad > 30%** = 0
3. ✅ **Archivos con densidad > 15%** reducidos en ≥80%
4. ✅ **Todos los tests pasan** (unit + integration)
5. ✅ **Build completo exitoso** sin warnings críticos
6. ✅ **Coverage ≥ 85%** (sin reducción respecto a baseline)
7. ✅ **Lógica de negocio preservada** (validado por tests)
8. ✅ **No regresiones** en funcionalidad existente
9. ✅ **Arquitectura hexagonal respetada** (clases en capas correctas)
10. ✅ **Quality Gate de SonarQube:** PASSED

---

## 🛑 Detener el Workflow Si:

- Los tests fallan después de una refactorización
- El build falla con errores de compilación
- Se detectan regresiones en funcionalidad (manual testing)
- El coverage cae más del 2% (indica tests perdidos o debilitados)
- La refactorización requiere cambios en APIs públicas sin aprobación

---

## 📚 Referencias

- **Clean Code Rules**: `.windsurf/rules/clean_code.md`
- **Hexagonal Structure**: `.windsurf/rules/hexagonal_structure.md`
- **Quality Rules**: `.windsurf/rules/java_spring_quality.md`
- **Duplication Export**: `sonar_report/README_DUPLICATION_EXPORT.md`
- **Refactoring Catalog**: [Refactoring Guru](https://refactoring.guru/refactoring/catalog)

---

## 🤖 Uso con Cascade

Para ejecutar este workflow completo, usa:

```
@duplication-fix-all
```

O ejecuta las partes individualmente:
```
@duplication-fix-analysis    (Pasos 1-4)
@duplication-fix-refactor    (Pasos 5-8)
@duplication-fix-validation  (Pasos 9-11)
```

Cascade ejecutará todos los pasos automáticamente, con validaciones incrementales para garantizar que:
1. No se rompa la funcionalidad existente
2. Los tests sigan pasando
3. La duplicación se reduzca significativamente
4. La arquitectura hexagonal se respete
5. El código resultante sea más mantenible

---

## ✅ WORKFLOW COMPLETADO

Todas las fases ejecutadas:
- ✅ Análisis y consulta de duplicación
- ✅ Refactorización sistemática con técnicas apropiadas
- ✅ Validación completa con build, tests y re-análisis
- ✅ Reporte final generado
- ✅ Criterios de éxito verificados
