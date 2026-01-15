#!/usr/bin/env python3
"""
Script para generar un resumen completo de todos los issues de SonarQube.
"""
import argparse
import csv
import json
import sys
from collections import defaultdict
from typing import Dict, List, Any


def load_issues_from_csv(csv_file: str) -> List[Dict[str, Any]]:
    """Carga issues desde un archivo CSV."""
    issues = []
    try:
        with open(csv_file, 'r', encoding='utf-8') as f:
            reader = csv.DictReader(f)
            for row in reader:
                issues.append(row)
    except FileNotFoundError:
        print(f"Error: No se encontró el archivo {csv_file}", file=sys.stderr)
        sys.exit(1)
    return issues


def load_issues_from_json(json_file: str) -> List[Dict[str, Any]]:
    """Carga issues desde un archivo JSON."""
    try:
        with open(json_file, 'r', encoding='utf-8') as f:
            return json.load(f)
    except FileNotFoundError:
        print(f"Error: No se encontró el archivo {json_file}", file=sys.stderr)
        sys.exit(1)
    except json.JSONDecodeError as e:
        print(f"Error al leer JSON: {e}", file=sys.stderr)
        sys.exit(1)


def generate_summary(issues: List[Dict[str, Any]]) -> Dict[str, Any]:
    """Genera un resumen completo de los issues."""
    summary = {
        "total_issues": len(issues),
        "by_severity": defaultdict(int),
        "by_type": defaultdict(int),
        "by_rule": defaultdict(int),
        "by_component": defaultdict(int),
        "by_status": defaultdict(int),
        "critical_issues": [],
        "files_most_issues": defaultdict(int),
        "issues_by_file": defaultdict(list)
    }
    
    for issue in issues:
        # Severidad
        severity = issue.get("severity", "UNKNOWN")
        summary["by_severity"][severity] += 1
        
        # Tipo
        issue_type = issue.get("type", "UNKNOWN")
        summary["by_type"][issue_type] += 1
        
        # Regla
        rule = issue.get("rule", "UNKNOWN")
        summary["by_rule"][rule] += 1
        
        # Componente/Archivo
        component = issue.get("component", "")
        if component:
            # Extraer solo el nombre del archivo
            file_name = component.split(":")[-1] if ":" in component else component
            summary["by_component"][file_name] += 1
            summary["files_most_issues"][file_name] += 1
            summary["issues_by_file"][file_name].append({
                "key": issue.get("key", ""),
                "severity": severity,
                "type": issue_type,
                "rule": rule,
                "message": issue.get("message", ""),
                "line": issue.get("line", ""),
                "author": issue.get("author", "")
            })
        
        # Estado
        status = issue.get("status", "UNKNOWN")
        summary["by_status"][status] += 1
        
        # Issues críticos
        if severity == "CRITICAL":
            summary["critical_issues"].append({
                "key": issue.get("key", ""),
                "component": component,
                "rule": rule,
                "message": issue.get("message", ""),
                "line": issue.get("line", ""),
                "author": issue.get("author", "")
            })
    
    # Ordenar archivos por cantidad de issues
    summary["files_most_issues"] = dict(
        sorted(summary["files_most_issues"].items(), 
               key=lambda x: x[1], reverse=True)
    )
    
    return summary


def print_summary(summary: Dict[str, Any]):
    """Imprime el resumen en formato legible."""
    print("=" * 80)
    print("RESUMEN DE ISSUES DE SONARQUBE")
    print("=" * 80)
    print()
    
    print(f"TOTAL DE ISSUES: {summary['total_issues']}")
    print()
    
    print("POR SEVERIDAD:")
    for severity, count in sorted(summary["by_severity"].items(), 
                                  key=lambda x: ["CRITICAL", "BLOCKER", "MAJOR", "MINOR", "INFO"].index(x[0]) 
                                  if x[0] in ["CRITICAL", "BLOCKER", "MAJOR", "MINOR", "INFO"] else 999):
        print(f"  {severity:12} : {count:4}")
    print()
    
    print("POR TIPO:")
    for issue_type, count in sorted(summary["by_type"].items(), 
                                     key=lambda x: x[1], reverse=True):
        print(f"  {issue_type:12} : {count:4}")
    print()
    
    print("TOP 20 REGLAS MAS FRECUENTES:")
    sorted_rules = sorted(summary["by_rule"].items(), 
                         key=lambda x: x[1], reverse=True)[:20]
    for rule, count in sorted_rules:
        print(f"  {rule:50} : {count:4}")
    print()
    
    print("ISSUES CRITICOS:")
    if summary["critical_issues"]:
        print(f"  Total: {len(summary['critical_issues'])}")
        for idx, issue in enumerate(summary["critical_issues"][:10], 1):
            print(f"  {idx}. {issue['component']} (linea {issue['line']})")
            print(f"     Regla: {issue['rule']}")
            print(f"     Mensaje: {issue['message']}")
            print()
    else:
        print("  No hay issues criticos.")
    print()
    
    print("TOP 20 ARCHIVOS CON MAS ISSUES:")
    top_files = list(summary["files_most_issues"].items())[:20]
    for file_name, count in top_files:
        print(f"  {file_name:60} : {count:4}")
    print()
    
    print("=" * 80)


def main():
    parser = argparse.ArgumentParser(description="Generar resumen de issues de SonarQube")
    parser.add_argument("--input-csv", help="Archivo CSV con issues")
    parser.add_argument("--input-json", help="Archivo JSON con issues")
    parser.add_argument("--output-json", help="Archivo JSON de salida para el resumen")
    
    args = parser.parse_args()
    
    if not args.input_csv and not args.input_json:
        print("Error: Debe especificar --input-csv o --input-json", file=sys.stderr)
        sys.exit(1)
    
    # Cargar issues
    if args.input_csv:
        issues = load_issues_from_csv(args.input_csv)
    else:
        issues = load_issues_from_json(args.input_json)
    
    # Generar resumen
    summary = generate_summary(issues)
    
    # Imprimir resumen
    print_summary(summary)
    
    # Guardar resumen en JSON si se especifica
    if args.output_json:
        with open(args.output_json, 'w', encoding='utf-8') as f:
            json.dump(summary, f, indent=2, ensure_ascii=False)
        print(f"\nResumen guardado en: {args.output_json}")


if __name__ == "__main__":
    # Configurar codificación UTF-8
    import sys
    import io
    if sys.platform == 'win32':
        sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
        sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')
    
    main()

