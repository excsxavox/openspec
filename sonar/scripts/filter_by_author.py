#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Filtra issues de SonarQube por autor desde el JSON existente.
"""

import argparse
import json
import csv
import sys

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


def filter_issues_by_author(
    input_json: str,
    output_json: str,
    output_csv: str,
    authors: list
) -> None:
    """
    Filtra issues por autor.
    
    Args:
        input_json: Archivo JSON de entrada con todos los issues
        output_json: Archivo JSON de salida con issues filtrados
        output_csv: Archivo CSV de salida con issues filtrados
        authors: Lista de nombres/emails de autores a filtrar
    """
    print(f"📖 Leyendo issues desde: {input_json}")
    
    with open(input_json, 'r', encoding='utf-8') as f:
        data = json.load(f)
    
    all_issues = data.get('issues', [])
    print(f"📊 Total de issues: {len(all_issues)}")
    
    # Normalizar autores para comparación
    authors_normalized = []
    for author in authors:
        authors_normalized.append(author.lower())
        # Si es un email, también agregar solo el nombre de usuario
        if '@' in author:
            username = author.split('@')[0].lower()
            authors_normalized.append(username)
    
    authors_normalized = list(set(authors_normalized))
    
    print(f"\n🔍 Filtrando issues por autor: {', '.join(authors)}")
    
    filtered_issues = []
    
    for issue in all_issues:
        author = issue.get('author', '')
        if not author:
            continue
        
        author_lower = str(author).lower()
        
        # Verificar si el autor coincide
        matches = False
        for filter_author in authors_normalized:
            if filter_author in author_lower or author_lower in filter_author:
                matches = True
                break
        
        if matches:
            filtered_issues.append(issue)
    
    print(f"✅ Issues filtrados: {len(filtered_issues)} de {len(all_issues)}")
    
    # Guardar JSON filtrado
    filtered_data = {
        'total': len(filtered_issues),
        'p': 1,
        'ps': len(filtered_issues),
        'paging': {
            'pageIndex': 1,
            'pageSize': len(filtered_issues),
            'total': len(filtered_issues)
        },
        'effortTotal': sum(int(issue.get('effort', '0min').replace('min', '')) for issue in filtered_issues if issue.get('effort', '').replace('min', '').isdigit()),
        'debtTotal': sum(int(issue.get('effort', '0min').replace('min', '')) for issue in filtered_issues if issue.get('effort', '').replace('min', '').isdigit()),
        'issues': filtered_issues
    }
    
    with open(output_json, 'w', encoding='utf-8') as f:
        json.dump(filtered_data, f, indent=2, ensure_ascii=False)
    
    print(f"📄 Issues filtrados guardados en: {output_json}")
    
    # Guardar CSV filtrado
    fieldnames = [
        'file_path', 'severity', 'rule', 'message', 'type', 'impacts',
        'line', 'status', 'effort', 'creation_date', 'author'
    ]
    
    with open(output_csv, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames, quoting=csv.QUOTE_ALL)
        writer.writeheader()
        
        for issue in filtered_issues:
            text_range = issue.get('textRange', {})
            line = text_range.get('startLine', 'N/A')
            component = issue.get('component', 'N/A')
            file_path = component.split(':', 1)[1] if ':' in component else component
            
            # Formatear impacts
            impacts = issue.get('impacts', [])
            impacts_str = 'N/A'
            if impacts:
                formatted = []
                for impact in impacts:
                    quality = impact.get('softwareQuality', 'UNKNOWN')
                    severity = impact.get('severity', 'UNKNOWN')
                    formatted.append(f"{quality}:{severity}")
                impacts_str = " | ".join(formatted)
            
            row = {
                'file_path': file_path,
                'severity': issue.get('severity', 'N/A'),
                'rule': issue.get('rule', 'N/A'),
                'message': issue.get('message', 'N/A'),
                'type': issue.get('type', 'N/A'),
                'impacts': impacts_str,
                'line': line,
                'status': issue.get('status', 'N/A'),
                'effort': issue.get('effort', 'N/A'),
                'creation_date': issue.get('creationDate', 'N/A'),
                'author': issue.get('author', 'N/A')
            }
            writer.writerow(row)
    
    print(f"📊 CSV filtrado guardado en: {output_csv}")
    
    # Generar resumen estadístico
    print("\n" + "="*60)
    print("📈 RESUMEN DE ISSUES FILTRADOS")
    print("="*60)
    
    types = {}
    severities = {}
    rules = {}
    
    for issue in filtered_issues:
        issue_type = issue.get('type', 'UNKNOWN')
        severity = issue.get('severity', 'UNKNOWN')
        rule = issue.get('rule', 'UNKNOWN')
        
        types[issue_type] = types.get(issue_type, 0) + 1
        severities[severity] = severities.get(severity, 0) + 1
        rules[rule] = rules.get(rule, 0) + 1
    
    print(f"\n🔹 Por Tipo:")
    for t, count in sorted(types.items(), key=lambda x: x[1], reverse=True):
        print(f"   {t:15} {count:4} ({count/len(filtered_issues)*100:.1f}%)")
    
    print(f"\n🔹 Por Severidad:")
    severity_order = ['BLOCKER', 'CRITICAL', 'MAJOR', 'MINOR', 'INFO']
    for s in severity_order:
        if s in severities:
            count = severities[s]
            print(f"   {s:15} {count:4} ({count/len(filtered_issues)*100:.1f}%)")
    
    print(f"\n🔹 Top 10 Reglas:")
    top_rules = sorted(rules.items(), key=lambda x: x[1], reverse=True)[:10]
    for rule, count in top_rules:
        print(f"   {rule:30} {count:4}")


def main():
    parser = argparse.ArgumentParser(
        description='Filtra issues de SonarQube por autor desde JSON'
    )
    
    parser.add_argument('-i', '--input', required=True, help='Archivo JSON de entrada')
    parser.add_argument('-o', '--output-json', required=True, help='Archivo JSON de salida')
    parser.add_argument('-c', '--output-csv', required=True, help='Archivo CSV de salida')
    parser.add_argument('-a', '--authors', nargs='+', required=True,
                       help='Nombres o emails de autores a filtrar')
    
    args = parser.parse_args()
    
    filter_issues_by_author(
        args.input,
        args.output_json,
        args.output_csv,
        args.authors
    )


if __name__ == '__main__':
    main()
