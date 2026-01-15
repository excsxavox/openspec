#!/usr/bin/env python3
"""
Script para exportar issues abiertos de SonarQube a formato CSV y JSON.
"""
import argparse
import csv
import json
import requests
import sys
from typing import List, Dict, Any


def export_issues(token: str, host: str, project: str, branch: str = None, pull_request: str = None) -> List[Dict[str, Any]]:
    """
    Exporta todos los issues abiertos de SonarQube.
    
    Args:
        token: Token de autenticación de SonarQube
        host: URL del servidor SonarQube
        project: Clave del proyecto en SonarQube
        branch: (Opcional) Rama específica para filtrar issues
        pull_request: (Opcional) Pull request específico para filtrar issues
        
    Returns:
        Lista de issues en formato diccionario
    """
    issues = []
    page = 1
    page_size = 500
    
    base_url = f"{host}/api/issues/search"
    
    while True:
        params = {
            "componentKeys": project,
            "resolved": "false",
            "p": page,
            "ps": page_size
        }
        
        # Priorizar pull request sobre branch
        if pull_request:
            params["pullRequest"] = pull_request
        elif branch:
            params["branch"] = branch
        
        headers = {
            "Authorization": f"Bearer {token}"
        }
        
        try:
            print(f"  Consultando página {page}...", end=" ", flush=True)
            response = requests.get(base_url, params=params, headers=headers, verify=False)
            response.raise_for_status()
            
            data = response.json()
            page_issues = data.get("issues", [])
            
            # Verificar si hay más páginas
            paging = data.get("paging", {})
            total = paging.get("total", 0)
            page_index = paging.get("pageIndex", page)
            page_size_returned = paging.get("pageSize", page_size)
            
            print(f"Encontrados {len(page_issues)} issues (Total: {total})")
            
            if page == 1 and total == 0:
                print("\n  ADVERTENCIA: No se encontraron issues. Verificando respuesta completa...")
                print(f"  Respuesta completa: {json.dumps(data, indent=2, ensure_ascii=False)[:500]}")
                break
            
            if not page_issues:
                break
                
            issues.extend(page_issues)
            
            if len(issues) >= total:
                break
                
            page += 1
            
        except requests.exceptions.RequestException as e:
            print(f"\nError al obtener issues: {e}", file=sys.stderr)
            if hasattr(e, 'response') and e.response is not None:
                print(f"Respuesta del servidor: {e.response.text[:500]}", file=sys.stderr)
            sys.exit(1)
    
    return issues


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
    parser = argparse.ArgumentParser(description="Exportar issues abiertos de SonarQube")
    parser.add_argument("--token", required=True, help="Token de autenticación de SonarQube")
    parser.add_argument("--host", required=True, help="URL del servidor SonarQube")
    parser.add_argument("--project", required=True, help="Clave del proyecto en SonarQube")
    parser.add_argument("--branch", help="Rama específica para filtrar issues")
    parser.add_argument("--pull-request", help="Pull request específico para filtrar issues")
    parser.add_argument("--output", required=True, help="Archivo CSV de salida")
    parser.add_argument("--json-output", required=True, help="Archivo JSON de salida")
    
    args = parser.parse_args()
    
    print(f"Exportando issues del proyecto '{args.project}'...")
    if args.pull_request:
        print(f"Pull Request: {args.pull_request}")
    elif args.branch:
        print(f"Rama: {args.branch}")
    
    issues = export_issues(args.token, args.host, args.project, args.branch, args.pull_request)
    
    print(f"Total de issues encontrados: {len(issues)}")
    
    save_to_csv(issues, args.output)
    print(f"CSV guardado en: {args.output}")
    
    save_to_json(issues, args.json_output)
    print(f"JSON guardado en: {args.json_output}")


if __name__ == "__main__":
    # Deshabilitar advertencias de SSL
    import urllib3
    urllib3.disable_warnings(urllib3.exceptions.InsecureRequestWarning)
    
    # Configurar codificación UTF-8 para stdout
    import sys
    import io
    if sys.platform == 'win32':
        sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
        sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')
    
    main()

