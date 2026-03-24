#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Genera un script .sql para Sistema.Catalogo y Sistema.CatalogoDetalles
a partir de «Matriz Catálogo Reportes.csv».

Mapeo de columnas del CSV (numeración 1-based como en Excel):
  - Columna 1 → CatalogoDetalle.Codigo (MAYÚSCULAS; espacios → _)
  - Columna 2 → CatalogoDetalle.CodigoAffinity (ID Sponsor Affinity)
  - Columna 5 → CatalogoDetalle.Valor (Opción a mostrar en filtro)
  - Columna 7 → CatalogoDetalle.JsonAffinity (texto plano, ID Perfil Affinity)

Solo se insertan filas donde la columna 5 no está vacía (tras strip).

Catálogo maestro: Codigo REPORTES_OPCIONES_FILTRO (configurable).
"""

from __future__ import annotations

import argparse
import csv
import io
import re
import sys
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


def codigo_desde_columna_reporte(texto: str) -> str:
    """Columna 1: mayúsculas y espacios (incl. secuencias) sustituidos por un guion bajo."""
    normalizado = (texto or "").strip().upper()
    return re.sub(r"\s+", "_", normalizado)


def generar_sql(
    filas_datos: list[list[str]],
    codigo_catalogo: str,
    valor_catalogo: str,
    usuario_auditoria: str,
) -> tuple[str, int, int]:
    lineas: list[str] = [
        "-- Generado por scripts/generar_inserts_catalogo_reportes_opciones_filtro.py",
        "-- Esquema: Sistema. Tablas: Catalogo, CatalogoDetalles.",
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

    valores_insert: list[str] = []
    orden = 0
    omitidas_columna5_vacia = 0
    for fila in filas_datos:
        if len(fila) < 7:
            continue
        # Columnas 1, 2, 5 y 7 (1-based) → índices 0, 1, 4 y 6
        codigo_detalle = codigo_desde_columna_reporte(fila[0])
        codigo_affinity = (fila[1] or "").strip()
        valor_detalle = (fila[4] or "").strip()
        texto_json_affinity = (fila[6] or "").strip()
        if not valor_detalle:
            omitidas_columna5_vacia += 1
            continue
        if not codigo_detalle:
            continue

        v_cod = escapar_sql_nvarchar(codigo_detalle)
        v_val = escapar_sql_nvarchar(valor_detalle)
        v_aff = escapar_sql_nvarchar(codigo_affinity)
        literal_json = (
            f"N'{escapar_sql_nvarchar(texto_json_affinity)}'"
            if texto_json_affinity
            else "NULL"
        )

        valores_insert.append(
            "    ( NEWID(), @IdCatalogos, NULL, "
            f"N'{v_cod}', N'{v_val}', {orden}, "
            f"N'{v_aff}', {literal_json}, "
            "1, @Fecha, @Fecha, NULL, "
            "@UsuarioAuditoria, @UsuarioAuditoria, NULL )"
        )
        orden += 1

    if not valores_insert:
        lineas.append("    -- Sin filas válidas en el CSV")
    else:
        lineas.append(",\n".join(valores_insert) + ";")

    lineas.extend(["", "GO", ""])
    return "\n".join(lineas), len(valores_insert), omitidas_columna5_vacia


def main() -> int:
    predeterminado_raiz = Path(__file__).resolve().parents[1]
    analizador = argparse.ArgumentParser(
        description="CSV Matriz → SQL Catalogo REPORTES_OPCIONES_FILTRO / detalles"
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
        / "InsertarCatalogoReportesOpcionesFiltroDesdeMatriz.sql",
        help="Ruta del .sql generado",
    )
    analizador.add_argument(
        "--codigo-catalogo",
        default="REPORTES_OPCIONES_FILTRO",
        help="Codigo del registro en Sistema.Catalogo",
    )
    analizador.add_argument(
        "--valor-catalogo",
        default="Opciones de filtro por reporte (matriz NEXSA / Affinity)",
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

    sql, insertadas, omitidas = generar_sql(
        filas,
        argumentos.codigo_catalogo,
        argumentos.valor_catalogo,
        argumentos.usuario_auditoria,
    )

    salida: Path = argumentos.salida
    salida.parent.mkdir(parents=True, exist_ok=True)
    salida.write_text(sql, encoding="utf-8")
    print(
        f"Generado: {salida} "
        f"({insertadas} detalles; {len(filas)} filas CSV; "
        f"{omitidas} omitidas por columna 5 vacía)"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
