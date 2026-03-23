#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Genera un script .sql para Sistema.Catalogo y Sistema.CatalogoDetalles
a partir de «Matriz Catálogo Reportes.csv».

Mapeo de columnas del CSV (numeración 1-based como en Excel):
  - Columna 2 → CatalogoDetalle.Valor (ID Sponsor Affinity)
  - Columna 7 → CatalogoDetalle.CodigoAffinity (ID Perfil Affinity)
  - Columna 9 → CatalogoDetalle.Codigo (ID Perfil NEXSA, GUID)

Catálogo maestro: Codigo configurable (por defecto REPORTES_PERFIL).
Valor del catálogo maestro: texto descriptivo (por defecto configurable).
"""

from __future__ import annotations

import argparse
import csv
import io
import sys
from pathlib import Path


def escapar_sql_nvarchar(texto: str) -> str:
    """Escapa comillas simples para literales N'...' en T-SQL."""
    return texto.replace("'", "''")


def es_encabezado(fila: list[str]) -> bool:
    if not fila:
        return True
    unida = ",".join(fila).lower()
    return "id perfil nexsa" in unida or "reporte" in fila[0].lower() and "nexsa" in fila[0].lower()


def generar_sql(
    filas_datos: list[list[str]],
    codigo_catalogo: str,
    valor_catalogo: str,
    usuario_auditoria: str,
) -> str:
    lineas: list[str] = [
        "-- Generado por scripts/generar_inserts_catalogo_reportes_perfil.py",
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
    for fila in filas_datos:
        if len(fila) < 9:
            continue
        # Índices 0-based para columnas 2, 7 y 9 (1-based)
        valor_detalle = (fila[1] or "").strip()
        codigo_affinity = (fila[6] or "").strip()
        codigo_detalle = (fila[8] or "").strip()
        if not codigo_detalle:
            continue

        v_val = escapar_sql_nvarchar(valor_detalle)
        v_aff = escapar_sql_nvarchar(codigo_affinity)
        v_cod = escapar_sql_nvarchar(codigo_detalle)

        valores_insert.append(
            "    ( NEWID(), @IdCatalogos, NULL, "
            f"N'{v_cod}', N'{v_val}', {orden}, "
            f"N'{v_aff}', NULL, "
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
        description="CSV Matriz Catálogo Reportes → SQL Catalogo / CatalogoDetalles"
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
        default="REPORTES_PERFIL",
        help="Codigo del registro en Sistema.Catalogo (pediste REPOTES_PERFIL si era typo, usa este flag)",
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
    # Excel en Windows suele guardar como cp1252 / Latin-1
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
    print(f"Generado: {salida} ({len(filas)} filas de datos procesadas)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
