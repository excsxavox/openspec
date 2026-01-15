#!/usr/bin/env python3
"""
Script para listar proyectos y ramas disponibles en SonarQube.
"""
import argparse
import json
import requests
import sys
import io


def list_projects(token: str, host: str):
    """Lista todos los proyectos disponibles."""
    url = f"{host}/api/projects/search"
    headers = {"Authorization": f"Bearer {token}"}
    
    try:
        response = requests.get(url, headers=headers, verify=False)
        response.raise_for_status()
        data = response.json()
        
        projects = data.get("components", [])
        print(f"\nProyectos disponibles ({len(projects)}):")
        for project in projects:
            print(f"  - {project.get('key')}: {project.get('name')}")
        
        return projects
    except Exception as e:
        print(f"Error al listar proyectos: {e}", file=sys.stderr)
        return []


def list_branches(token: str, host: str, project: str):
    """Lista todas las ramas de un proyecto."""
    url = f"{host}/api/project_branches/list"
    headers = {"Authorization": f"Bearer {token}"}
    params = {"project": project}
    
    try:
        response = requests.get(url, params=params, headers=headers, verify=False)
        response.raise_for_status()
        data = response.json()
        
        branches = data.get("branches", [])
        print(f"\nRamas disponibles para '{project}' ({len(branches)}):")
        for branch in branches:
            name = branch.get("name", "")
            is_main = branch.get("isMain", False)
            status = "MAIN" if is_main else "BRANCH"
            print(f"  - {name} ({status})")
        
        return branches
    except Exception as e:
        print(f"Error al listar ramas: {e}", file=sys.stderr)
        return []


def main():
    parser = argparse.ArgumentParser(description="Listar proyectos y ramas de SonarQube")
    parser.add_argument("--token", required=True, help="Token de autenticación")
    parser.add_argument("--host", required=True, help="URL del servidor SonarQube")
    parser.add_argument("--project", help="Proyecto específico para listar ramas")
    
    args = parser.parse_args()
    
    # Configurar codificación UTF-8
    if sys.platform == 'win32':
        sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
        sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8', errors='replace')
    
    if args.project:
        list_branches(args.token, args.host, args.project)
    else:
        projects = list_projects(args.token, args.host)
        if projects and len(projects) > 0:
            print("\n" + "="*60)
            print("Para listar ramas de un proyecto específico, use:")
            print(f"  python {sys.argv[0]} --token TOKEN --host HOST --project PROJECT_KEY")


if __name__ == "__main__":
    import urllib3
    urllib3.disable_warnings(urllib3.exceptions.InsecureRequestWarning)
    main()
