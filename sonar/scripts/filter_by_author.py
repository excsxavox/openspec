#!/usr/bin/env python3
"""
Script para filtrar issues por autor específico desde el archivo JSON exportado.
"""
import argparse
import csv
import json
import sys
from typing import List, Dict, Any


def filter_issues_by_author(issues: List[Dict[str, Any]], authors: List[str]) -> List[Dict[str, Any]]:
    """
    Filtra issues por autor.
    
    Args:
        issues: Lista de issues
        authors: Lista de nombres o emails de autores a filtrar
        
    Returns:
        Lista de issues filtrados
    """
    filtered = []
    authors_lower = [author.lower() for author in authors]
    
    for issue in issues:
        author = issue.get("author", "")
        if not author:
            continue
            
        author_lower = author.lower()
        
        # Verificar si el autor coincide con alguno de los filtros
        if any(author_filter in author_lower or author_lower in author_filter 
               for author_filter in authors_lower):
            filtered.append(issue)
    
    return filtered


def save_to_csv(issues: List[Dict[str, Any]], output_file: str):
    """Guarda los issues en formato CSV."""
    if not issues:
        print("No hay issues para exportar.")
        return
    
    # Obtener todas las claves posibles de los issues
    all_keys = set()
    for issue in issues:
        all_keys.update(issue.keys())
    
    fieldnames = sorted(all_keys)
    
    with open(output_file, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames)
        writer.writeheader()
        
        for issue in issues:
            # Convertir valores complejos a string
            row = {}
            for key in fieldnames:
                value = issue.get(key)
                if isinstance(value, (dict, list)):
                    row[key] = json.dumps(value)
                else:
                    row[key] = value
            writer.writerow(row)


def save_to_json(issues: List[Dict[str, Any]], output_file: str):
    """Guarda los issues en formato JSON."""
    with open(output_file, 'w', encoding='utf-8') as jsonfile:
        json.dump(issues, jsonfile, indent=2, ensure_ascii=False)


def main():
    parser = argparse.ArgumentParser(description="Filtrar issues por autor")
    parser.add_argument("--input", required=True, help="Archivo JSON con issues exportados")
    parser.add_argument("--authors", nargs="+", required=True, help="Lista de nombres o emails de autores")
    parser.add_argument("--output-json", required=True, help="Archivo JSON de salida")
    parser.add_argument("--output-csv", required=True, help="Archivo CSV de salida")
    
    args = parser.parse_args()
    
    try:
        with open(args.input, 'r', encoding='utf-8') as f:
            issues = json.load(f)
    except FileNotFoundError:
        print(f"Error: No se encontró el archivo {args.input}", file=sys.stderr)
        sys.exit(1)
    except json.JSONDecodeError as e:
        print(f"Error al leer JSON: {e}", file=sys.stderr)
        sys.exit(1)
    
    print(f"Total de issues en archivo: {len(issues)}")
    print(f"Filtrando por autores: {', '.join(args.authors)}")
    
    filtered_issues = filter_issues_by_author(issues, args.authors)
    
    print(f"Total de issues filtrados: {len(filtered_issues)}")
    
    save_to_csv(filtered_issues, args.output_csv)
    print(f"CSV guardado en: {args.output_csv}")
    
    save_to_json(filtered_issues, args.output_json)
    print(f"JSON guardado en: {args.output_json}")


if __name__ == "__main__":
    main()

