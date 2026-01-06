#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Identifica archivos y líneas específicas con issues de logging (CA1873, S6664)
"""

import csv
import sys

if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')

def identify_logging_issues(csv_file):
    """Identifica issues de logging por archivo y línea"""
    issues_by_file = {}
    
    with open(csv_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for issue in reader:
            rule = issue.get('rule', '')
            file_path = issue.get('file_path', '')
            line = issue.get('line', '')
            
            # Filtrar solo issues de logging y excluir migraciones
            if ('CA1873' in rule or 'S6664' in rule) and \
               'Migraciones' not in file_path and \
               'Migrations' not in file_path:
                
                if file_path not in issues_by_file:
                    issues_by_file[file_path] = []
                
                issues_by_file[file_path].append({
                    'line': line,
                    'rule': rule,
                    'message': issue.get('message', '')[:80]
                })
    
    # Ordenar por cantidad de issues
    sorted_files = sorted(issues_by_file.items(), key=lambda x: len(x[1]), reverse=True)
    
    print(f"Total archivos con issues de logging: {len(sorted_files)}")
    print(f"Total issues: {sum(len(issues) for _, issues in sorted_files)}\n")
    
    print("=" * 80)
    print("ARCHIVOS Y LÍNEAS CON ISSUES DE LOGGING")
    print("=" * 80)
    
    for file_path, issues in sorted_files[:20]:  # Top 20 archivos
        print(f"\n📄 {file_path}")
        print(f"   Total issues: {len(issues)}")
        print("   Líneas con issues:")
        for issue in issues[:10]:  # Primeras 10 líneas por archivo
            print(f"      Línea {issue['line']}: [{issue['rule']}] {issue['message']}")
        if len(issues) > 10:
            print(f"      ... y {len(issues) - 10} más")

if __name__ == '__main__':
    csv_file = 'sonar_report/sonar_issues_filtered.csv'
    identify_logging_issues(csv_file)
