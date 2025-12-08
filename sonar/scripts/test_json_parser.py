#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script de prueba para procesar el issues.json local existente
"""

import json
import csv
import sys
from typing import List, Dict, Any

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


def load_local_json(file_path: str) -> Dict[str, Any]:
    """Carga el JSON local de issues."""
    with open(file_path, 'r', encoding='utf-8') as f:
        return json.load(f)


def filter_open_issues(issues: List[Dict[str, Any]]) -> List[Dict[str, Any]]:
    """Filtra solo los issues abiertos."""
    return [issue for issue in issues if issue.get('status') == 'OPEN']


def format_impacts(impacts: List[Dict[str, str]]) -> str:
    """Formatea los impactos en una cadena legible."""
    if not impacts:
        return "N/A"
    
    formatted = []
    for impact in impacts:
        quality = impact.get('softwareQuality', 'UNKNOWN')
        severity = impact.get('severity', 'UNKNOWN')
        formatted.append(f"{quality}:{severity}")
    
    return " | ".join(formatted)


def extract_file_path(component: str) -> str:
    """Extrae la ruta del archivo desde el componente."""
    if ':' in component:
        return component.split(':', 1)[1]
    return component


def export_to_csv(issues: List[Dict[str, Any]], output_file: str):
    """Exporta los issues a CSV."""
    fieldnames = [
        'file_path',
        'severity',
        'rule',
        'message',
        'type',
        'impacts',
        'line',
        'status',
        'effort',
        'creation_date'
    ]

    with open(output_file, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames, quoting=csv.QUOTE_ALL)
        writer.writeheader()

        for issue in issues:
            text_range = issue.get('textRange', {})
            line = text_range.get('startLine', 'N/A')

            row = {
                'file_path': extract_file_path(issue.get('component', 'N/A')),
                'severity': issue.get('severity', 'N/A'),
                'rule': issue.get('rule', 'N/A'),
                'message': issue.get('message', 'N/A'),
                'type': issue.get('type', 'N/A'),
                'impacts': format_impacts(issue.get('impacts', [])),
                'line': line,
                'status': issue.get('status', 'N/A'),
                'effort': issue.get('effort', 'N/A'),
                'creation_date': issue.get('creationDate', 'N/A')
            }
            writer.writerow(row)


def export_to_json(original_data: Dict[str, Any], open_issues: List[Dict[str, Any]], output_file: str):
    """Exporta los issues abiertos a un archivo JSON con la estructura original."""
    # Crear una copia de la estructura original
    filtered_data = {
        'total': len(open_issues),
        'p': original_data.get('p', 1),
        'ps': original_data.get('ps', 500),
        'paging': {
            'pageIndex': 1,
            'pageSize': len(open_issues),
            'total': len(open_issues)
        },
        'issues': open_issues
    }
    
    # Calcular effort total si existe
    if 'effortTotal' in original_data:
        effort_total = sum(
            int(issue.get('effort', '0min').replace('min', '').replace('h', '')) 
            for issue in open_issues 
            if 'effort' in issue and issue['effort'] not in ['N/A', '']
        )
        filtered_data['effortTotal'] = effort_total
        filtered_data['debtTotal'] = effort_total
    
    with open(output_file, 'w', encoding='utf-8') as f:
        json.dump(filtered_data, f, indent=2, ensure_ascii=False)


def print_summary(issues: List[Dict[str, Any]]):
    """Imprime un resumen de los issues."""
    if not issues:
        print("No hay issues para mostrar.")
        return

    print("\n" + "="*60)
    print("📈 RESUMEN DE ISSUES")
    print("="*60)

    # Por tipo
    types = {}
    severities = {}
    
    for issue in issues:
        issue_type = issue.get('type', 'UNKNOWN')
        severity = issue.get('severity', 'UNKNOWN')
        
        types[issue_type] = types.get(issue_type, 0) + 1
        severities[severity] = severities.get(severity, 0) + 1

    print(f"\n🔹 Por Tipo:")
    for t, count in sorted(types.items(), key=lambda x: x[1], reverse=True):
        print(f"   {t:15} {count:4} ({count/len(issues)*100:.1f}%)")

    print(f"\n🔹 Por Severidad:")
    severity_order = ['BLOCKER', 'CRITICAL', 'MAJOR', 'MINOR', 'INFO']
    for s in severity_order:
        if s in severities:
            count = severities[s]
            print(f"   {s:15} {count:4} ({count/len(issues)*100:.1f}%)")


def main():
    """Función principal."""
    json_file = 'issues.json'
    csv_file = 'sonar_issues_open_from_local.csv'
    json_output_file = 'sonar_issues_open.json'

    print("📂 Cargando issues.json local...")
    
    try:
        data = load_local_json(json_file)
        all_issues = data.get('issues', [])
        
        print(f"✅ Total de issues en el archivo: {len(all_issues)}")
        
        # Filtrar solo los abiertos
        open_issues = filter_open_issues(all_issues)
        print(f"🔓 Issues ABIERTOS: {len(open_issues)}")
        
        # Mostrar resumen
        print_summary(open_issues)
        
        # Exportar a CSV
        print(f"\n📊 Exportando a CSV: {csv_file}...")
        export_to_csv(open_issues, csv_file)
        print(f"✅ CSV exportado: {csv_file}")
        
        # Exportar a JSON filtrado
        print(f"\n📄 Exportando a JSON: {json_output_file}...")
        export_to_json(data, open_issues, json_output_file)
        print(f"✅ JSON exportado: {json_output_file}")
        
    except FileNotFoundError:
        print(f"❌ Error: No se encontró el archivo '{json_file}'")
        print("   Asegúrate de que el archivo existe en el directorio actual.")
    except json.JSONDecodeError as e:
        print(f"❌ Error al parsear JSON: {e}")
    except Exception as e:
        print(f"❌ Error inesperado: {e}")


if __name__ == '__main__':
    main()
