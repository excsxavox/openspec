#!/usr/bin/env python3
"""
Script para exportar issues de SonarQube a CSV y JSON.
Soporta filtrado por branch y pull request.
"""

import argparse
import csv
import json
import sys
import requests
from typing import List, Dict, Any, Optional
import time

# Configurar encoding UTF-8 para Windows
if sys.platform == 'win32':
    import io
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
    sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')


def export_issues(
    token: str,
    host: str,
    project: str,
    branch: Optional[str] = None,
    pull_request: Optional[str] = None
) -> List[Dict[str, Any]]:
    """
    Exporta issues de SonarQube.
    
    Args:
        token: Token de autenticación de SonarQube
        host: URL del servidor SonarQube
        project: Clave del proyecto
        branch: (Opcional) Rama específica
        pull_request: (Opcional) ID del pull request
        
    Returns:
        Lista de issues
    """
    base_url = f"{host}/api/issues/search"
    headers = {"Authorization": f"Bearer {token}"}
    
    all_issues = []
    page = 1
    page_size = 500
    
    params = {
        "componentKeys": project,
        "resolved": "false",
        "ps": page_size,
        "p": page
    }
    
    if branch:
        params["branch"] = branch
    
    if pull_request:
        params["pullRequest"] = pull_request
    
    print(f"Conectando a SonarQube...")
    print(f"Proyecto: {project}")
    if branch:
        print(f"Rama: {branch}")
    if pull_request:
        print(f"Pull Request: {pull_request}")
    
    while True:
        params["p"] = page
        try:
            response = requests.get(base_url, headers=headers, params=params, timeout=60)
            response.raise_for_status()
            
            data = response.json()
            issues = data.get("issues", [])
            
            if not issues:
                break
            
            all_issues.extend(issues)
            print(f"Página {page}: {len(issues)} issues obtenidos (Total: {len(all_issues)})")
            
            if len(issues) < page_size:
                break
            
            page += 1
            time.sleep(0.5)  # Pequeña pausa para no sobrecargar el servidor
            
        except requests.exceptions.RequestException as e:
            print(f"Error al obtener issues: {e}", file=sys.stderr)
            if hasattr(e.response, 'text'):
                print(f"Respuesta del servidor: {e.response.text}", file=sys.stderr)
            sys.exit(1)
    
    print(f"\nTotal de issues exportados: {len(all_issues)}")
    return all_issues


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
    parser = argparse.ArgumentParser(description='Exportar issues de SonarQube')
    parser.add_argument('--token', required=True, help='Token de autenticación de SonarQube')
    parser.add_argument('--host', required=True, help='URL del servidor SonarQube')
    parser.add_argument('--project', required=True, help='Clave del proyecto')
    parser.add_argument('--branch', help='Rama específica (opcional)')
    parser.add_argument('--pull-request', help='ID del pull request (opcional)')
    parser.add_argument('--output', default='sonar_issues.csv', help='Archivo CSV de salida')
    parser.add_argument('--json-output', default='sonar_issues.json', help='Archivo JSON de salida')
    
    args = parser.parse_args()
    
    issues = export_issues(
        args.token,
        args.host,
        args.project,
        args.branch,
        args.pull_request
    )
    
    if issues:
        save_to_csv(issues, args.output)
        save_to_json(issues, args.json_output)
    else:
        print("No se encontraron issues.")


if __name__ == '__main__':
    main()
