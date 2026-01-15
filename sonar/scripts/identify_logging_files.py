#!/usr/bin/env python3
"""
Script para identificar archivos con issues de logging (CA1873, S6664, S6674).
"""
import csv
import sys
from collections import defaultdict


def identify_logging_issues(csv_file: str):
    """Identifica archivos con issues de logging."""
    logging_rules = ["CA1873", "S6664", "S6674"]
    files_issues = defaultdict(list)
    
    try:
        with open(csv_file, 'r', encoding='utf-8') as f:
            reader = csv.DictReader(f)
            for row in reader:
                rule = row.get("rule", "")
                component = row.get("component", "")
                line = row.get("line", "")
                message = row.get("message", "")
                
                # Filtrar solo reglas de logging
                if any(rule.endswith(rule_suffix) for rule_suffix in logging_rules):
                    # Extraer nombre del archivo
                    if ":" in component:
                        file_path = component.split(":", 1)[1]
                    else:
                        file_path = component
                    
                    # Excluir archivos de migraciones
                    if "Migrations" not in file_path:
                        files_issues[file_path].append({
                            "line": line,
                            "rule": rule,
                            "message": message
                        })
    
    except FileNotFoundError:
        print(f"Error: No se encontró el archivo {csv_file}", file=sys.stderr)
        sys.exit(1)
    
    # Ordenar por cantidad de issues
    sorted_files = sorted(files_issues.items(), key=lambda x: len(x[1]), reverse=True)
    
    print("=" * 80)
    print("ARCHIVOS CON ISSUES DE LOGGING (CA1873, S6664, S6674)")
    print("=" * 80)
    print()
    
    for file_path, issues in sorted_files:
        print(f"{file_path} ({len(issues)} issues)")
        for issue in issues[:5]:  # Mostrar solo los primeros 5
            print(f"  Linea {issue['line']}: {issue['rule']} - {issue['message'][:60]}")
        if len(issues) > 5:
            print(f"  ... y {len(issues) - 5} más")
        print()
    
    print(f"Total de archivos con issues de logging: {len(sorted_files)}")
    print(f"Total de issues de logging: {sum(len(issues) for _, issues in sorted_files)}")


if __name__ == "__main__":
    csv_file = "sonar_report/sonar_issues_filtered.csv"
    identify_logging_issues(csv_file)
