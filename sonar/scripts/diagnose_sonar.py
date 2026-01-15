#!/usr/bin/env python3
"""
Script de diagnóstico para verificar la conexión y encontrar issues en SonarQube.
"""
import argparse
import json
import requests
import sys
import io
import urllib3

urllib3.disable_warnings(urllib3.exceptions.InsecureRequestWarning)


def test_connection(token: str, host: str):
    """Prueba la conexión con SonarQube."""
    url = f"{host}/api/system/status"
    headers = {"Authorization": f"Bearer {token}"}
    
    try:
        response = requests.get(url, headers=headers, verify=False)
        response.raise_for_status()
        data = response.json()
        print(f"✓ Conexión exitosa con SonarQube")
        print(f"  Estado: {data.get('status', 'UNKNOWN')}")
        print(f"  Versión: {data.get('version', 'UNKNOWN')}")
        return True
    except Exception as e:
        print(f"✗ Error de conexión: {e}")
        return False


def search_issues(token: str, host: str, project: str, branch: str = None, resolved: str = None):
    """Busca issues con diferentes configuraciones."""
    url = f"{host}/api/issues/search"
    headers = {"Authorization": f"Bearer {token}"}
    
    params = {
        "componentKeys": project,
        "p": 1,
        "ps": 10
    }
    
    if resolved:
        params["resolved"] = resolved
    
    if branch:
        params["branch"] = branch
    
    try:
        response = requests.get(url, params=params, headers=headers, verify=False)
        response.raise_for_status()
        data = response.json()
        
        total = data.get("total", 0)
        issues = data.get("issues", [])
        
        return {
            "total": total,
            "issues": issues,
            "params_used": params
        }
    except Exception as e:
        print(f"Error al buscar issues: {e}")
        if hasattr(e, 'response') and e.response is not None:
            print(f"Respuesta: {e.response.text[:500]}")
        return None


def main():
    parser = argparse.ArgumentParser(description="Diagnosticar conexión con SonarQube")
    parser.add_argument("--token", required=True, help="Token de autenticación")
    parser.add_argument("--host", required=True, help="URL del servidor")
    parser.add_argument("--project", required=True, help="Clave del proyecto")
    parser.add_argument("--branch", help="Rama específica")
    
    args = parser.parse_args()
    
    # Configurar codificación UTF-8
    if sys.platform == 'win32':
        sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
        sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')
    
    print("=" * 70)
    print("DIAGNÓSTICO DE SONARQUBE")
    print("=" * 70)
    print()
    
    # 1. Probar conexión
    print("1. Probando conexión...")
    if not test_connection(args.token, args.host):
        sys.exit(1)
    print()
    
    # 2. Buscar issues sin filtros
    print("2. Buscando issues SIN filtros (todos los issues)...")
    result = search_issues(args.token, args.host, args.project, resolved=None)
    if result:
        print(f"   Total encontrado: {result['total']}")
        if result['total'] > 0:
            print(f"   Primeros {len(result['issues'])} issues:")
            for issue in result['issues'][:3]:
                print(f"     - {issue.get('rule', 'N/A')} en {issue.get('component', 'N/A')}")
    print()
    
    # 3. Buscar issues no resueltos sin rama
    print("3. Buscando issues NO RESUELTOS sin especificar rama...")
    result = search_issues(args.token, args.host, args.project, resolved="false")
    if result:
        print(f"   Total encontrado: {result['total']}")
    print()
    
    # 4. Buscar issues con rama
    if args.branch:
        print(f"4. Buscando issues con rama '{args.branch}' (resueltos y no resueltos)...")
        result = search_issues(args.token, args.host, args.project, branch=args.branch, resolved=None)
        if result:
            print(f"   Total encontrado: {result['total']}")
            print(f"   Parámetros usados: {result['params_used']}")
        print()
        
        print(f"5. Buscando issues NO RESUELTOS con rama '{args.branch}'...")
        result = search_issues(args.token, args.host, args.project, branch=args.branch, resolved="false")
        if result:
            print(f"   Total encontrado: {result['total']}")
            print(f"   Parámetros usados: {result['params_used']}")
        print()
    
    # 5. Probar diferentes formatos de rama
    if args.branch:
        print(f"6. Probando diferentes formatos de rama...")
        branch_formats = [
            args.branch,
            f"{args.project}:{args.branch}",
        ]
        
        for branch_format in branch_formats:
            print(f"   Probando formato: '{branch_format}'")
            result = search_issues(args.token, args.host, args.project, branch=branch_format, resolved="false")
            if result:
                print(f"     Total encontrado: {result['total']}")
        print()
    
    print("=" * 70)


if __name__ == "__main__":
    main()
