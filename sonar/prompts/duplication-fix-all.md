---
description: Eliminación de código duplicado - Índice
---

# Eliminación Automatizada de Código Duplicado - Índice

Workflow dividido en 3 partes para cumplir con límite de 12,000 caracteres.

## 🎯 Objetivo
Consultar, analizar y corregir duplicación de código detectada por SonarQube sin afectar lógica.

---

## 📋 Workflows Disponibles

### 📊 Parte 1: Análisis y Consulta
**Invocación:** `@duplication-fix-analysis`  
**Archivo:** `.windsurf/workflows/duplication-fix-analysis.md`

**Contenido:**
- ✅ Consultar duplicación en SonarQube
- ✅ Analizar reportes JSON
- ✅ Priorizar archivos
- ✅ Obtener detalles de bloques duplicados

**Usar cuando:** Necesites identificar código duplicado

---

### 🔧 Parte 2: Refactorización
**Invocación:** `@duplication-fix-refactor`  
**Archivo:** `.windsurf/workflows/duplication-fix-refactor.md`

**Contenido:**
- ✅ Técnicas de refactorización por patrón
- ✅ Extract Method, Utility Class, Template Method
- ✅ Strategy Pattern, Extract Superclass
- ✅ Reglas críticas de refactorización

**Usar cuando:** Necesites aplicar refactorizaciones

---

### ✅ Parte 3: Validación y Reportes
**Invocación:** `@duplication-fix-validation`  
**Archivo:** `.windsurf/workflows/duplication-fix-validation.md`

**Contenido:**
- ✅ Verificación incremental de tests
- ✅ Build completo y re-análisis
- ✅ Generación de reportes
- ✅ Criterios de éxito

**Usar cuando:** Necesites validar y reportar resultados

---

## 🎯 Flujo Típico

1. **Análisis:** `@duplication-fix-analysis` → Identificar duplicación
2. **Refactorización:** `@duplication-fix-refactor` → Aplicar técnicas
3. **Validación:** `@duplication-fix-validation` → Verificar y reportar

## 📏 Tamaños
- `duplication-fix-analysis.md`: ~9,500 chars ✅
- `duplication-fix-refactor.md`: ~11,000 chars ✅
- `duplication-fix-validation.md`: ~6,500 chars ✅
