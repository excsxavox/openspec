#!/usr/bin/env python3
"""
Script para filtrar issues de SonarQube por autor.
"""

import argparse
import csv
import json
import sys
from typing import List, Dict, Any

# Configurar encoding UTF-8 para Windows
if sys.platform == 'win32':
    import io
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
    sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')


def filter_issues_by_author(
    input_json_file: str,
    authors: List[str]
) -> List[Dict[str, Any]]:
    """
    Filtra issues por lista de autores.
    
    Args:
        input_json_file: Archivo JSON con issues
        authors: Lista de nombres o emails de autores
        
    Returns:
        Lista de issues filtrados
    """
    with open(input_json_file, 'r', encoding='utf-8') as f:
        all_issues = json.load(f)
    
    # Normalizar nombres de autores para comparación
    authors_normalized = [a.lower().strip() for a in authors]
    
    filtered_issues = []
    for issue in all_issues:
        issue_author = issue.get('author', '')
        if not issue_author:
            continue
        
        # Comparar con nombre completo o email
        issue_author_lower = issue_author.lower().strip()
        
        # Verificar si coincide con algún autor de la lista
        if any(author in issue_author_lower or issue_author_lower in author 
               for author in authors_normalized):
            filtered_issues.append(issue)
    
    return filtered_issues


def save_to_csv(issues: List[Dict[str, Any]], filename: str):
    """Guarda issues en formato CSV."""
    if not issues:
        print("No hay issues para guardar en CSV.")
        return
    
    fieldnames = [
        "key", "rule", "severity", "component", "project", "line", "message",
        "author", "status", "resolution", "effort", "debt", "type", "scope"
    ]
    
    with open(filename, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames, extrasaction='ignore')
        writer.writeheader()
        
        for issue in issues:
            row = {}
            for field in fieldnames:
                value = issue.get(field, '')
                if isinstance(value, dict):
                    value = value.get('name', '') if 'name' in value else str(value)
                row[field] = str(value) if value is not None else ''
            writer.writerow(row)
    
    print(f"CSV guardado en: {filename}")


def save_to_json(issues: List[Dict[str, Any]], filename: str):
    """Guarda issues en formato JSON."""
    with open(filename, 'w', encoding='utf-8') as jsonfile:
        json.dump(issues, jsonfile, indent=2, ensure_ascii=False)
    
    print(f"JSON guardado en: {filename}")


def main():
    parser = argparse.ArgumentParser(description='Filtrar issues de SonarQube por autor')
    parser.add_argument('--input', required=True, help='Archivo JSON con issues')
    parser.add_argument('--authors', nargs='+', required=True, help='Lista de nombres o emails de autores')
    parser.add_argument('--output-json', required=True, help='Archivo JSON de salida')
    parser.add_argument('--output-csv', required=True, help='Archivo CSV de salida')
    
    args = parser.parse_args()
    
    filtered_issues = filter_issues_by_author(args.input, args.authors)
    
    print(f"\nTotal de issues filtrados: {len(filtered_issues)}")
    
    if filtered_issues:
        save_to_csv(filtered_issues, args.output_csv)
        save_to_json(filtered_issues, args.output_json)
    else:
        print("No se encontraron issues para los autores especificados.")


if __name__ == '__main__':
    main()
