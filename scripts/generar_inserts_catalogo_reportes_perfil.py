#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Genera un script .sql para Sistema.Catalogo y Sistema.CatalogoDetalles
a partir de «Matriz Catálogo Reportes.csv».

Jerarquía:
  1) DISTINCT por par (columna 1 Reporte + columna 2 ID Sponsor Affinity):
     un detalle raíz por cada combinación, IdCatalogoDetallePadre = NULL,
     Codigo = columna 1 normalizada (mayúsculas, espacios → _),
     CodigoAffinity = columna 2, Valor = columna 3 (Sponsor).
  2) Una fila por cada registro del CSV: hijo con IdCatalogoDetallePadre
     = Id del padre según ese mismo par (col1, col2), Codigo = columna 9
     (ID Perfil NEXSA), CodigoAffinity = columna 7 (ID Perfil Affinity),
     Valor = columna 8 (Nombre Perfil NEXSA), JsonAffinity = columna 10
     (texto plano, sin formatear como JSON).

Columnas CSV (1-based como en Excel): 1=Reporte, 2=Sponsor Affinity,
7=Perfil Affinity, 8=Nombre Perfil NEXSA, 9=ID Perfil NEXSA, 10=JsonAffinity.
"""

from __future__ import annotations

import argparse
import csv
import io
import re
import sys
import uuid
from pathlib import Path


def escapar_sql_nvarchar(texto: str) -> str:
    """Escapa comillas simples para literales N'...' en T-SQL."""
    return texto.replace("'", "''")


def es_encabezado(fila: list[str]) -> bool:
    if not fila:
        return True
    unida = ",".join(fila).lower()
    return "id perfil nexsa" in unida or (
        "reporte" in fila[0].lower() and "nexsa" in fila[0].lower()
    )


def codigo_desde_columna1(texto: str) -> str:
    """Columna 1: mayúsculas y espacios sustituidos por un guion bajo."""
    limpio = (texto or "").strip()
    limpio = re.sub(r"\s+", "_", limpio)
    return limpio.upper()


def clave_padre_reporte_y_sponsor(fila: list[str]) -> tuple[str, str] | None:
    """
    Clave única del nodo padre: (código reporte normalizado, ID Sponsor col2).
    None si falta col2.
    """
    if len(fila) < 2:
        return None
    col2 = (fila[1] or "").strip()
    if not col2:
        return None
    codigo_reporte = codigo_desde_columna1(fila[0] or "")
    return (codigo_reporte, col2)


def generar_sql(
    filas_datos: list[list[str]],
    codigo_catalogo: str,
    valor_catalogo: str,
    usuario_auditoria: str,
) -> str:
    lineas: list[str] = [
        "-- Generado por scripts/generar_inserts_catalogo_reportes_perfil.py",
        "-- Esquema: Sistema. Tablas: Catalogo, CatalogoDetalles.",
        "-- Padres: DISTINCT (col1 Reporte + col2 ID Sponsor). Hijos: todas las filas.",
        "",
        "SET NOCOUNT ON;",
        "",
        f"DECLARE @CodigoCatalogo NVARCHAR(100) = N'{escapar_sql_nvarchar(codigo_catalogo)}';",
        f"DECLARE @ValorCatalogo NVARCHAR(MAX) = N'{escapar_sql_nvarchar(valor_catalogo)}';",
        f"DECLARE @UsuarioAuditoria NVARCHAR(100) = N'{escapar_sql_nvarchar(usuario_auditoria)}';",
        "DECLARE @Fecha DATETIME2 = GETUTCDATE();",
        "DECLARE @IdCatalogos UNIQUEIDENTIFIER;",
        "",
        "IF NOT EXISTS (SELECT 1 FROM Sistema.Catalogo WHERE Codigo = @CodigoCatalogo)",
        "BEGIN",
        "    SET @IdCatalogos = NEWID();",
        "    INSERT INTO Sistema.Catalogo (",
        "        IdCatalogos, IdCompanias, Codigo, Valor,",
        "        Activo, FechaCreacion, FechaModificacion, FechaEliminacion,",
        "        UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion",
        "    )",
        "    VALUES (",
        "        @IdCatalogos, NULL, @CodigoCatalogo, @ValorCatalogo,",
        "        1, @Fecha, @Fecha, NULL,",
        "        @UsuarioAuditoria, @UsuarioAuditoria, NULL",
        "    );",
        "END",
        "ELSE",
        "BEGIN",
        "    SELECT @IdCatalogos = IdCatalogos FROM Sistema.Catalogo WHERE Codigo = @CodigoCatalogo;",
        "END",
        "",
        "INSERT INTO Sistema.CatalogoDetalles (",
        "    IdCatalogoDetalles, IdCatalogos, IdCatalogoDetallePadre,",
        "    Codigo, Valor, Orden, CodigoAffinity, JsonAffinity,",
        "    Activo, FechaCreacion, FechaModificacion, FechaEliminacion,",
        "    UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion",
        ")",
        "VALUES",
    ]

    orden_claves_padre: list[tuple[str, str]] = []
    id_padre_por_clave: dict[tuple[str, str], uuid.UUID] = {}
    primera_fila_por_clave: dict[tuple[str, str], list[str]] = {}

    for fila in filas_datos:
        if len(fila) < 9:
            continue
        clave = clave_padre_reporte_y_sponsor(fila)
        if clave is None:
            continue
        if clave not in id_padre_por_clave:
            id_padre_por_clave[clave] = uuid.uuid4()
            orden_claves_padre.append(clave)
            primera_fila_por_clave[clave] = fila

    valores_insert: list[str] = []
    orden = 0

    for clave in orden_claves_padre:
        fila = primera_fila_por_clave[clave]
        id_padre = id_padre_por_clave[clave]
        codigo_reporte, col2 = clave
        codigo_padre = codigo_reporte
        valor_padre = (fila[2] or "").strip() if len(fila) > 2 else ""
        codigo_affinity_padre = escapar_sql_nvarchar(col2)

        v_cod = escapar_sql_nvarchar(codigo_padre)
        v_val = escapar_sql_nvarchar(valor_padre)
        id_literal = str(id_padre)

        valores_insert.append(
            f"    ( '{id_literal}', @IdCatalogos, NULL, "
            f"N'{v_cod}', N'{v_val}', {orden}, "
            f"N'{codigo_affinity_padre}', NULL, "
            "1, @Fecha, @Fecha, NULL, "
            "@UsuarioAuditoria, @UsuarioAuditoria, NULL )"
        )
        orden += 1

    for fila in filas_datos:
        if len(fila) < 9:
            continue
        clave = clave_padre_reporte_y_sponsor(fila)
        codigo_nexsa = (fila[8] or "").strip()
        if clave is None or not codigo_nexsa:
            continue
        id_padre = id_padre_por_clave.get(clave)
        if id_padre is None:
            continue

        codigo_affinity_hijo = escapar_sql_nvarchar((fila[6] or "").strip())
        valor_hijo = escapar_sql_nvarchar((fila[7] or "").strip())
        v_cod_hijo = escapar_sql_nvarchar(codigo_nexsa)
        json_affinity_hijo = (fila[9] or "").strip() if len(fila) > 9 else ""
        json_affinity_literal = (
            f"N'{escapar_sql_nvarchar(json_affinity_hijo)}'"
            if json_affinity_hijo
            else "NULL"
        )
        id_padre_literal = str(id_padre)

        valores_insert.append(
            "    ( NEWID(), @IdCatalogos, "
            f"'{id_padre_literal}', "
            f"N'{v_cod_hijo}', N'{valor_hijo}', {orden}, "
            f"N'{codigo_affinity_hijo}', {json_affinity_literal}, "
            "1, @Fecha, @Fecha, NULL, "
            "@UsuarioAuditoria, @UsuarioAuditoria, NULL )"
        )
        orden += 1

    if not valores_insert:
        lineas.append("    -- Sin filas válidas en el CSV")
    else:
        lineas.append(",\n".join(valores_insert) + ";")

    lineas.extend(["", "GO", ""])
    return "\n".join(lineas)


def main() -> int:
    predeterminado_raiz = Path(__file__).resolve().parents[1]
    analizador = argparse.ArgumentParser(
        description="CSV Matriz Catálogo Reportes → SQL Catalogo / CatalogoDetalles (jerárquico)"
    )
    analizador.add_argument(
        "--csv",
        type=Path,
        default=predeterminado_raiz / "Matriz Catálogo Reportes.csv",
        help="Ruta al CSV de entrada",
    )
    analizador.add_argument(
        "--salida",
        type=Path,
        default=predeterminado_raiz
        / "src"
        / "saludsa-catalogos-api"
        / "SaludSa.Catalogos.Infraestructura"
        / "Scripts"
        / "InsertarCatalogoReportesPerfilDesdeMatriz.sql",
        help="Ruta del .sql generado",
    )
    analizador.add_argument(
        "--codigo-catalogo",
        default="REPORTES_PERFILES",
        help="Codigo en Sistema.Catalogo (solicitado como REPORTES_PERFILES)",
    )
    analizador.add_argument(
        "--valor-catalogo",
        default="Catálogo de reportes por perfil (matriz NEXSA / Affinity)",
        help="Valor descriptivo del catálogo maestro",
    )
    analizador.add_argument(
        "--usuario-auditoria",
        default="Sistema",
        help="UsuarioCreacion / UsuarioModificacion",
    )
    argumentos = analizador.parse_args()

    ruta_csv: Path = argumentos.csv
    if not ruta_csv.is_file():
        print(f"No existe el CSV: {ruta_csv}", file=sys.stderr)
        return 1

    filas: list[list[str]] = []
    codificaciones = ("utf-8-sig", "cp1252", "latin-1")
    contenido = ""
    ultimo_error: Exception | None = None
    for codificacion in codificaciones:
        try:
            contenido = ruta_csv.read_text(encoding=codificacion)
            ultimo_error = None
            break
        except UnicodeDecodeError as error:
            ultimo_error = error
    if not contenido:
        print(
            f"No se pudo leer el CSV con {codificaciones}: {ultimo_error}",
            file=sys.stderr,
        )
        return 1

    lector = csv.reader(io.StringIO(contenido))
    for fila in lector:
        if not fila or all(not (c or "").strip() for c in fila):
            continue
        if es_encabezado(fila):
            continue
        filas.append(fila)

    sql = generar_sql(
        filas,
        argumentos.codigo_catalogo,
        argumentos.valor_catalogo,
        argumentos.usuario_auditoria,
    )

    salida: Path = argumentos.salida
    salida.parent.mkdir(parents=True, exist_ok=True)
    salida.write_text(sql, encoding="utf-8")
    claves_padre = {
        clave_padre_reporte_y_sponsor(f)
        for f in filas
        if len(f) >= 9 and clave_padre_reporte_y_sponsor(f) is not None
    }
    padres = len(claves_padre)
    num_hijos = sum(
        1
        for f in filas
        if len(f) >= 9
        and clave_padre_reporte_y_sponsor(f) is not None
        and (f[8] or "").strip()
    )
    print(
        f"Generado: {salida} ({len(filas)} filas CSV, {padres} padres DISTINCT (col1+col2), "
        f"{num_hijos} hijos)"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
