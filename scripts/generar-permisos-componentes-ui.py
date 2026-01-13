#!/usr/bin/env python3
"""
Script generador de permisos para ComponentesUI
Genera scripts SQL para insertar componentes UI en la base de datos

Uso:
    python generar-permisos-componentes-ui.py

El script lee los permisos desde el diccionario PERMISOS en este archivo
y genera un script SQL completo con transacciones y manejo de errores.
"""

import uuid
from datetime import datetime

# ============================================================================
# CONFIGURACIÓN
# ============================================================================
DATABASE_NAME = "[DB-nexsa-dev]"
SCHEMA_NAME = "dbo"
TABLE_NAME = "ComponentesUI"
USUARIO_SISTEMA = "SYSTEM"

# ============================================================================
# DEFINICIÓN DE PERMISOS
# Formato: (IdComponentePadre, CodigoComponente, NombreComponente, Orden, Ruta, Icono)
# ============================================================================
PERMISOS = [
    # Ejemplo: Permisos bajo el componente padre '0C06938F-BB10-42CD-96A0-85ED3E41C9DC'
    ("0C06938F-BB10-42CD-96A0-85ED3E41C9DC", "VENTA_CREAR", "Crear Venta", 0, None, None),
    ("0C06938F-BB10-42CD-96A0-85ED3E41C9DC", "VENTA_EDITAR", "Editar Venta", 0, None, None),
    ("0C06938F-BB10-42CD-96A0-85ED3E41C9DC", "VENTA_CAMBIAR_PLAN", "Cambiar Plan", 0, None, None),
    ("0C06938F-BB10-42CD-96A0-85ED3E41C9DC", "VENTA_GENERAR_CERTIFICADO", "Generar Certificado", 0, None, None),
    ("0C06938F-BB10-42CD-96A0-85ED3E41C9DC", "VENTA_DIGITALIZAR", "Digitalizar", 0, None, None),
    
    # Ejemplo: Permisos bajo el componente padre '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C' (REPORTE_VENTAS)
    ("23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C", "REPORTE_VENTAS_GENERAR_REPORTE", "Generar Reporte", 0, None, None),
    ("23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C", "REPORTE_VENTAS_CONSULTAR", "Consultar", 0, None, None),
    ("23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C", "REPORTE_VENTAS_EXPORTAR", "Exportar", 0, None, None),
    
    # Permisos bajo el componente padre '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD' (USUARIOS)
    ("5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD", "USUARIOS_CREAR", "Crear Usuario", 0, None, None),
    ("5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD", "USUARIOS_EDITAR", "Editar Usuario", 0, None, None),
    ("5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD", "USUARIOS_ELIMINAR", "Eliminar Usuario", 0, None, None),
    
    # Permisos bajo el componente padre 'FDBB0832-2D2D-4E16-A9CA-846860A67D86' (REPORTE_CANCELACIONES)
    ("FDBB0832-2D2D-4E16-A9CA-846860A67D86", "REPORTE_CANCELACIONES_CONSULTAR", "Consultar", 0, None, None),
    ("FDBB0832-2D2D-4E16-A9CA-846860A67D86", "REPORTE_CANCELACIONES_EXPORTAR", "Exportar", 0, None, None),
    
    # Permisos bajo el componente padre '4066EBA7-6F65-4F09-9F84-962105B9E4B7' (REPORTE_TOTAL)
    ("4066EBA7-6F65-4F09-9F84-962105B9E4B7", "REPORTE_TOTAL_CONSULTAR", "Consultar", 0, None, None),
    ("4066EBA7-6F65-4F09-9F84-962105B9E4B7", "REPORTE_TOTAL_EXPORTAR", "Exportar", 0, None, None),
    
    # Permisos bajo el componente padre '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E' (REPORTE_DESEMPENIO)
    ("38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E", "REPORTE_DESEMPENIO_CONSULTAR", "Consultar", 0, None, None),
    ("38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E", "REPORTE_DESEMPENIO_EXPORTAR", "Exportar", 0, None, None),
    
    # Agregar más permisos aquí siguiendo el mismo formato:
    # (IdComponentePadre, CodigoComponente, NombreComponente, Orden, Ruta, Icono),
]

# ============================================================================
# GENERADOR DE SQL
# ============================================================================
def generar_sql_insert(permiso):
    """Genera un INSERT statement para un permiso"""
    id_padre, codigo, nombre, orden, ruta, icono = permiso
    
    # Formatear valores NULL
    ruta_sql = "NULL" if ruta is None else f"'{ruta}'"
    icono_sql = "NULL" if icono is None else f"'{icono}'"
    
    sql = f"""INSERT INTO {DATABASE_NAME}.{SCHEMA_NAME}.{TABLE_NAME}
(IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
VALUES(NEWID(), '{id_padre}', '{codigo}', '{nombre}', {ruta_sql}, {icono_sql}, {orden}, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, '{USUARIO_SISTEMA}', '{USUARIO_SISTEMA}', NULL);"""
    
    return sql

def generar_script_completo():
    """Genera el script SQL completo con transacciones y manejo de errores"""
    
    header = f"""-- ============================================================================
-- Script generado automáticamente para insertar ComponentesUI
-- Fecha de generación: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}
-- Total de permisos: {len(PERMISOS)}
-- ============================================================================

-- Variables
DECLARE @UsuarioSistema NVARCHAR(100) = '{USUARIO_SISTEMA}';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();
DECLARE @TotalInsertados INT = 0;

BEGIN TRANSACTION;

BEGIN TRY
    -- ========================================================================
    -- INSERTAR COMPONENTES UI
    -- ========================================================================
    PRINT 'Iniciando inserción de {len(PERMISOS)} componente(s) UI...';
    PRINT '';

"""
    
    inserts = []
    for i, permiso in enumerate(PERMISOS, 1):
        id_padre, codigo, nombre, orden, ruta, icono = permiso
        comment = f"    -- {i}. {nombre} ({codigo})"
        insert = generar_sql_insert(permiso)
        inserts.append(f"{comment}\n    {insert}\n")
    
    footer = f"""    SET @TotalInsertados = @@ROWCOUNT;
    
    PRINT 'Componentes UI insertados correctamente: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT '';

    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    COMMIT TRANSACTION;

    PRINT '';
    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Total de componentes insertados: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT '========================================';

END TRY
BEGIN CATCH
    -- ========================================================================
    -- MANEJO DE ERRORES
    -- ========================================================================
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    DECLARE @ErrorLine INT = ERROR_LINE();

    PRINT '';
    PRINT '========================================';
    PRINT 'ERROR AL INSERTAR COMPONENTES UI';
    PRINT '========================================';
    PRINT 'Mensaje: ' + @ErrorMessage;
    PRINT 'Línea: ' + CAST(@ErrorLine AS NVARCHAR(10));
    PRINT 'Severidad: ' + CAST(@ErrorSeverity AS NVARCHAR(10));
    PRINT 'Estado: ' + CAST(@ErrorState AS NVARCHAR(10));
    PRINT '========================================';

    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

-- ============================================================================
-- VERIFICACIÓN DE DATOS INSERTADOS
-- ============================================================================
PRINT '';
PRINT 'Verificando componentes UI insertados...';
PRINT '';

SELECT 
    IdComponenteUI,
    IdComponentePadre,
    CodigoComponente,
    NombreComponente,
    Ruta,
    Icono,
    Orden,
    EsVisible,
    Activo,
    FechaCreacion
FROM {DATABASE_NAME}.{SCHEMA_NAME}.{TABLE_NAME}
WHERE CodigoComponente IN ({', '.join([f"'{p[1]}'" for p in PERMISOS])})
ORDER BY IdComponentePadre, Orden, CodigoComponente;

PRINT '';
PRINT 'Verificación completada.';
"""
    
    return header + "\n".join(inserts) + footer

# ============================================================================
# EJECUCIÓN PRINCIPAL
# ============================================================================
def main():
    """Función principal"""
    if not PERMISOS:
        print("⚠️  No hay permisos definidos en PERMISOS.")
        print("   Por favor, agregue permisos al diccionario PERMISOS en el script.")
        return
    
    print(f"Generando script SQL para {len(PERMISOS)} permiso(s)...")
    
    sql_script = generar_script_completo()
    
    # Guardar en archivo
    output_file = "scripts/insertar-componentes-ui.sql"
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(sql_script)
    
    print(f"✅ Script SQL generado exitosamente: {output_file}")
    print(f"\n📋 Resumen:")
    print(f"   - Total de permisos: {len(PERMISOS)}")
    
    # Agrupar por componente padre
    padres = {}
    for permiso in PERMISOS:
        padre = permiso[0]
        if padre not in padres:
            padres[padre] = []
        padres[padre].append(permiso[1])
    
    print(f"   - Componentes padre únicos: {len(padres)}")
    for padre, codigos in padres.items():
        print(f"     • {padre}: {len(codigos)} permiso(s)")

if __name__ == "__main__":
    main()
