# Scripts de Migración - Base de Datos

Este directorio contiene scripts SQL para ejecutar migraciones en ambientes de producción.

---

## 📂 Lista de Scripts

| Script | Descripción | Fecha | Estado |
|--------|-------------|-------|--------|
| `001_Catalogo_Certificados.sql` | Inserta catálogo maestro "CERTIFICADOS" con 16 variables de Affinity | 2025-12-19 | ✅ Listo para producción |
| `002_Verificacion_Catalogo_Certificados.sql` | Verifica que el catálogo de certificados se haya insertado correctamente | 2025-12-19 | ✅ Listo para uso |

---

## 📋 Script: 001_Catalogo_Certificados.sql

### Descripción

Este script inserta un **catálogo maestro** llamado "CERTIFICADOS" junto con **16 detalles** que representan las variables dinámicas utilizadas en los templates HTML de certificados de ventas del sistema Affinity.

### Contenido

**Catálogo Maestro:**
- **Código:** `CERTIFICADOS`
- **Valor:** `Variables Dinámicas de Certificados de Affinity`

**Detalles (16 variables - Todas en Nivel 1):**

- `@prmNombres`, `@prmSoloNombres`, `@prmSoloApellidos`, `@prmIdentificacion`
- `@prmTipoIdentificacion`, `@prmTipoIdentificacion2`, `@prmFechaNacimiento`
- `@prmPlan`, `@prmNPoliza`, `@prmPrecio`, `@prmCoberturas`, `@imgxplan`
- `@prmTipoCuenta`, `@prmNCuenta`
- `@directorio`, `@prmFirma`

**Origen de datos:** BD local + Catálogos Affinity (planes, tiposIdentificacion, tiposCuenta) + Configuración

**⚠️ Importante:** 
- Todas las variables están en **Nivel 1** (no hay jerarquía).
- El campo `Valor` en la tabla `CATALOGOS.DETALLES` contiene **referencias al origen del dato** (ej: "Obtener de catálogo Affinity: planes - Campo name"), NO datos de ejemplo.

### Requisitos Previos

1. **Base de datos:** DB-nexsa-dev (o DB-nexsa-prod)
2. **Esquema:** `CATALOGOS`
3. **Tablas:** 
   - `CATALOGOS.MAESTROS`
   - `CATALOGOS.DETALLES`
4. **Usuario:** Debe tener permisos de `INSERT` en ambas tablas

### ⚠️ IMPORTANTE: Configuración del IdEmpresa

**ANTES de ejecutar el script**, debes obtener el **company_id real** del catálogo de empresas en Redis.

#### Paso 1: Obtener el company_id desde el Catálogo de Empresas

El catálogo de empresas ya está precargado en Redis desde Affinity. Para obtener el `company_id`:

**Opción A: Usando HTTP/REST**
```bash
curl http://localhost:7006/api/catalogos/v1/catalogo/empresas
```

**Opción B: Usando PowerShell**
```powershell
Invoke-RestMethod -Uri "http://localhost:7006/api/catalogos/v1/catalogo/empresas"
```

**Respuesta esperada:**
```json
{
  "esExitoso": true,
  "valor": {
    "encontrado": true,
    "datos": [
      {
        "company_id": "A1B2C3D4-E5F6-7890-ABCD-123456789ABC",
        "name": "SaludSA",
        "is_active": true,
        ...
      }
    ]
  }
}
```

#### Paso 2: Modificar el Script

Copia el valor de `company_id` y reemplázalo en la línea 22 del script:

```sql
-- ANTES (placeholder):
DECLARE @IdEmpresa UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000';

-- DESPUÉS (con company_id real):
DECLARE @IdEmpresa UNIQUEIDENTIFIER = 'A1B2C3D4-E5F6-7890-ABCD-123456789ABC';
```

#### Paso 3: Verificar el company_id

Puedes verificar que el `company_id` sea correcto consultando directamente Redis:

```bash
redis-cli
> GET affinity:catalogos:empresas
```

**Nota:** El catálogo de empresas viene del endpoint de Affinity `/companies` y está precargado automáticamente al iniciar el servicio de catálogos.

### Cómo Ejecutar

#### Opción 1: SQL Server Management Studio (SSMS)

1. Abre SQL Server Management Studio
2. Conéctate a la base de datos de producción
3. Abre el archivo `001_Catalogo_Certificados.sql`
4. **Modifica el `@IdEmpresa`** con el valor correcto
5. Revisa el script completo
6. Presiona **F5** o clic en **Ejecutar**
7. Revisa los mensajes de salida

#### Opción 2: Azure Data Studio

1. Abre Azure Data Studio
2. Conéctate al servidor Azure SQL
3. Abre el archivo `001_Catalogo_Certificados.sql`
4. **Modifica el `@IdEmpresa`** con el valor correcto
5. Presiona **F5** o clic en **Run**
6. Revisa los mensajes de salida

#### Opción 3: sqlcmd (Línea de comandos)

```bash
sqlcmd -S srdbnexsadev.database.windows.net -d DB-nexsa-dev -U sqladminnexsadev -P "TU_PASSWORD" -i 001_Catalogo_Certificados.sql
```

### Validaciones del Script

El script incluye las siguientes validaciones:

✅ **Verificación de duplicados:** Si el catálogo "CERTIFICADOS" ya existe, el script NO insertará datos duplicados.

✅ **Transacción atómica:** Si ocurre un error, toda la transacción se revierte (rollback).

✅ **Mensajes informativos:** El script imprime información detallada sobre el progreso.

✅ **Manejo de errores:** Captura y muestra errores de forma legible.

### Salida Esperada

Si la ejecución es exitosa, verás algo como:

```
============================================================================
INICIANDO INSERCIÓN DE CATÁLOGO DE CERTIFICADOS
============================================================================

IdCatalogoMaestro: A1B2C3D4-E5F6-7890-ABCD-123456789ABC
Fecha de Ejecución: 2025-12-19 14:30:00

🔹 Insertando Catálogo Maestro "CERTIFICADOS"...
   ✅ Catálogo Maestro insertado correctamente.

🔹 Insertando Detalles del Catálogo (Variables)...

   ✅ Categoría DATOS DEL CLIENTE: 7 variables insertadas.
   ✅ Categoría PLAN Y PÓLIZA: 5 variables insertadas.
   ✅ Categoría CUENTA BANCARIA: 2 variables insertadas.
   ✅ Categoría RECURSOS: 2 variables insertadas.

============================================================================
✅ INSERCIÓN COMPLETADA EXITOSAMENTE
============================================================================

📊 RESUMEN:
   - Catálogo Maestro: 1 registro insertado
   - Catálogo Detalles: 16 registros insertados
   - Total de registros: 17

📋 CATEGORÍAS DE VARIABLES:
   1. DATOS DEL CLIENTE: 7 variables
   2. PLAN Y PÓLIZA: 5 variables
   3. CUENTA BANCARIA: 2 variables
   4. RECURSOS: 2 variables
```

### Verificación Post-Ejecución

Después de ejecutar el script, verifica que los datos se insertaron correctamente:

```sql
-- 1. Verificar el catálogo maestro
SELECT * 
FROM CATALOGOS.MAESTROS 
WHERE Codigo = 'CERTIFICADOS';

-- 2. Verificar los detalles (16 variables)
SELECT 
    Nivel,
    CodigoDetalle,
    Valor,
    OrdenNivel,
    OrdenRelacion,
    Activo
FROM CATALOGOS.DETALLES 
WHERE IdCatalogoMaestro = (
    SELECT IdCatalogoMaestro 
    FROM CATALOGOS.MAESTROS 
    WHERE Codigo = 'CERTIFICADOS'
)
ORDER BY OrdenNivel;

-- 3. Contar registros insertados
SELECT 
    'Maestro' AS Tipo,
    COUNT(*) AS Cantidad
FROM CATALOGOS.MAESTROS 
WHERE Codigo = 'CERTIFICADOS'

UNION ALL

SELECT 
    'Detalles' AS Tipo,
    COUNT(*) AS Cantidad
FROM CATALOGOS.DETALLES 
WHERE IdCatalogoMaestro = (
    SELECT IdCatalogoMaestro 
    FROM CATALOGOS.MAESTROS 
    WHERE Codigo = 'CERTIFICADOS'
);
```

**Resultado esperado:**
- Maestro: 1 registro
- Detalles: 16 registros

### Rollback Manual (Si es necesario)

Si necesitas revertir la inserción:

```sql
-- ⚠️ CUIDADO: Esto eliminará el catálogo y todos sus detalles

BEGIN TRANSACTION;

-- Eliminar detalles primero (por la foreign key)
DELETE FROM CATALOGOS.DETALLES 
WHERE IdCatalogoMaestro IN (
    SELECT IdCatalogoMaestro 
    FROM CATALOGOS.MAESTROS 
    WHERE Codigo = 'CERTIFICADOS'
);

-- Eliminar maestro
DELETE FROM CATALOGOS.MAESTROS 
WHERE Codigo = 'CERTIFICADOS';

-- Revisar cambios antes de hacer COMMIT
SELECT 'Verificación' AS Estado;

-- Si todo está bien, descomentar:
-- COMMIT TRANSACTION;

-- Si hay problemas:
-- ROLLBACK TRANSACTION;
```

---

## 📋 Script: 002_Verificacion_Catalogo_Certificados.sql

### Descripción

Este script **verifica** que el catálogo maestro "CERTIFICADOS" y sus 16 detalles se hayan insertado correctamente en la base de datos. Es ideal para ejecutar después del script de inserción o para auditorías.

### Verificaciones que Realiza

1. ✅ **Existencia del catálogo maestro:** Verifica que el catálogo "CERTIFICADOS" existe
2. ✅ **Cantidad de detalles:** Confirma que existen exactamente 16 variables
3. ✅ **Listado de variables:** Muestra todas las variables organizadas por categoría
4. ✅ **Variables obligatorias:** Verifica que todas las 15 variables obligatorias estén presentes
5. ✅ **Resumen por nivel:** Agrupa y cuenta variables por categoría (niveles 1-4)
6. ✅ **Duplicados:** Detecta si hay variables duplicadas
7. ✅ **Estados activos:** Verifica que todas las variables estén activas

### Cómo Ejecutar

```bash
# SSMS o Azure Data Studio
# Simplemente abre y ejecuta el script, no requiere modificaciones

# sqlcmd (Línea de comandos)
sqlcmd -S srdbnexsadev.database.windows.net -d DB-nexsa-dev -U sqladminnexsadev -P "TU_PASSWORD" -i 002_Verificacion_Catalogo_Certificados.sql
```

### Salida Esperada (Todo Correcto)

```
============================================================================
VERIFICACIÓN DE CATÁLOGO DE CERTIFICADOS
============================================================================

Fecha de Verificación: 2025-12-19 14:45:00

🔍 1. VERIFICANDO CATÁLOGO MAESTRO...

Estado    IdCatalogoMaestro                     Codigo        Valor
✅ EXISTE  A1B2C3D4-E5F6-7890-ABCD-123456789ABC  CERTIFICADOS  Variables Dinámicas...

🔍 2. VERIFICANDO CANTIDAD DE DETALLES...

   ✅ CORRECTO: Se encontraron 16 detalles (esperado: 16).

🔍 3. LISTADO DE VARIABLES POR CATEGORÍA...

Categoria                  Orden  Variable                    Descripcion
1️⃣  DATOS DEL CLIENTE      1      @prmNombres                Nombres completos del cliente
1️⃣  DATOS DEL CLIENTE      2      @prmSoloNombres            Solo nombres sin apellidos
...

🔍 4. VERIFICANDO VARIABLES OBLIGATORIAS...

   ✅ TODAS las variables obligatorias están presentes.

🔍 5. RESUMEN POR NIVEL (CATEGORÍA)...

Nivel  NombreCategoria      CantidadVariables  Esperado  Estado
1      DATOS DEL CLIENTE    7                  7         ✅ OK
2      PLAN Y PÓLIZA        5                  5         ✅ OK
3      CUENTA BANCARIA      2                  2         ✅ OK
4      RECURSOS             2                  2         ✅ OK

🔍 6. VERIFICANDO DUPLICADOS...

   ✅ NO se encontraron variables duplicadas.

🔍 7. VERIFICANDO ESTADOS ACTIVOS...

   ✅ TODAS las variables están activas.

============================================================================
📊 RESUMEN FINAL DE VERIFICACIÓN
============================================================================

✅ Catálogo maestro existe
✅ Cantidad de detalles: 16
✅ Todas las variables obligatorias presentes
✅ Todas las variables están activas

============================================================================
✅✅✅ VERIFICACIÓN COMPLETADA: TODO CORRECTO ✅✅✅
============================================================================

El catálogo de certificados está listo para usar en producción.
```

### Cuándo Ejecutar Este Script

- ✅ **Después de insertar:** Para confirmar que el script `001` se ejecutó correctamente
- ✅ **Auditorías:** Para verificar la integridad del catálogo en producción
- ✅ **Troubleshooting:** Si hay problemas al consumir las variables del catálogo
- ✅ **Mantenimiento:** Como parte de revisiones periódicas de la base de datos

---

## 🔒 Seguridad

- **NO** ejecutes estos scripts en producción sin antes probarlos en un ambiente de desarrollo o QA.
- **SIEMPRE** haz un backup de la base de datos antes de ejecutar scripts en producción.
- **VERIFICA** que el `@IdEmpresa` sea el correcto para el ambiente.
- **REVISA** los mensajes de salida después de ejecutar el script.

---

## 📞 Contacto

Si tienes dudas o problemas al ejecutar estos scripts, contacta al equipo de desarrollo.

---

**Última actualización:** Diciembre 19, 2025

