#!/usr/bin/env python3
"""
Script para generar un resumen de issues de SonarQube desde CSV.
"""

import csv
import json
import sys
from collections import Counter, defaultdict
from typing import List, Dict, Any

# Configurar encoding UTF-8 para Windows
if sys.platform == 'win32':
    import io
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
    sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')


def load_issues_from_csv(csv_file: str) -> List[Dict[str, Any]]:
    """Carga issues desde archivo CSV."""
    issues = []
    with open(csv_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            issues.append(row)
    return issues


def generate_summary(issues: List[Dict[str, Any]]) -> Dict[str, Any]:
    """Genera un resumen de los issues."""
    if not issues:
        return {
            "total": 0,
            "by_severity": {},
            "by_type": {},
            "by_rule": {},
            "critical_issues": [],
            "top_files": []
        }
    
    by_severity = Counter()
    by_type = Counter()
    by_rule = Counter()
    critical_issues = []
    files_counter = Counter()
    
    for issue in issues:
        severity = issue.get('severity', 'UNKNOWN')
        issue_type = issue.get('type', 'UNKNOWN')
        rule = issue.get('rule', 'UNKNOWN')
        component = issue.get('component', '')
        
        by_severity[severity] += 1
        by_type[issue_type] += 1
        by_rule[rule] += 1
        
        if severity == 'CRITICAL':
            critical_issues.append({
                "rule": rule,
                "component": component,
                "line": issue.get('line', ''),
                "message": issue.get('message', '')
            })
        
        # Extraer nombre de archivo del componente
        if component:
            file_name = component.split(':')[-1] if ':' in component else component
            files_counter[file_name] += 1
    
    # Top 20 reglas más frecuentes
    top_rules = dict(by_rule.most_common(20))
    
    # Top 20 archivos con más issues
    top_files = [{"file": file, "count": count} 
                 for file, count in files_counter.most_common(20)]
    
    return {
        "total": len(issues),
        "by_severity": dict(by_severity),
        "by_type": dict(by_type),
        "by_rule": top_rules,
        "critical_issues": critical_issues[:20],  # Top 20 críticos
        "top_files": top_files
    }


def print_summary(summary: Dict[str, Any]):
    """Imprime el resumen en consola."""
    print("\n" + "="*80)
    print("RESUMEN DE ISSUES DE SONARQUBE")
    print("="*80)
    
    print(f"\nTotal de issues: {summary['total']}")
    
    if summary['by_severity']:
        print("\nPor severidad:")
        for severity, count in sorted(summary['by_severity'].items(), 
                                     key=lambda x: ['BLOCKER', 'CRITICAL', 'MAJOR', 'MINOR', 'INFO'].index(x[0]) 
                                     if x[0] in ['BLOCKER', 'CRITICAL', 'MAJOR', 'MINOR', 'INFO'] else 999):
            print(f"  {severity}: {count}")
    
    if summary['by_type']:
        print("\nPor tipo:")
        for issue_type, count in summary['by_type'].items():
            print(f"  {issue_type}: {count}")
    
    if summary['by_rule']:
        print("\nTop 20 reglas más frecuentes:")
        for i, (rule, count) in enumerate(summary['by_rule'].items(), 1):
            print(f"  {i}. {rule}: {count}")
    
    if summary['critical_issues']:
        print("\nIssues críticos (primeros 20):")
        for i, issue in enumerate(summary['critical_issues'], 1):
            print(f"  {i}. {issue['rule']} - {issue['component']}:{issue['line']}")
            print(f"     {issue['message']}")
    
    if summary['top_files']:
        print("\nTop 20 archivos con más issues:")
        for i, file_info in enumerate(summary['top_files'], 1):
            print(f"  {i}. {file_info['file']}: {file_info['count']} issues")
    
    print("\n" + "="*80)


def main():
    if len(sys.argv) < 2:
        print("Uso: python generate_summary.py <archivo_csv>")
        sys.exit(1)
    
    csv_file = sys.argv[1]
    
    print(f"Cargando issues desde: {csv_file}")
    issues = load_issues_from_csv(csv_file)
    
    print(f"Generando resumen de {len(issues)} issues...")
    summary = generate_summary(issues)
    
    print_summary(summary)
    
    # Guardar resumen en JSON
    json_file = csv_file.replace('.csv', '_summary.json')
    with open(json_file, 'w', encoding='utf-8') as f:
        json.dump(summary, f, indent=2, ensure_ascii=False)
    
    print(f"\nResumen guardado en: {json_file}")


if __name__ == '__main__':
    main()
