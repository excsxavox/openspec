#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Filtra issues de SonarQube por autor usando información de SCM.
"""

import argparse
import json
import sys
import requests
from requests.auth import HTTPBasicAuth
from typing import List, Dict, Any

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


def get_issue_author(host: str, token: str, issue_key: str, component: str) -> str:
    """
    Obtiene el autor de un issue usando la API de SCM de SonarQube.
    
    Args:
        host: URL del servidor SonarQube
        token: Token de autenticación
        issue_key: Clave del issue
        component: Componente del issue (archivo)
    
    Returns:
        Email o nombre del autor, o None si no se encuentra
    """
    try:
        # Extraer la ruta del archivo del componente
        file_path = component.split(':', 1)[1] if ':' in component else component
        
        # Consultar información de SCM para obtener el autor de la línea
        # Primero necesitamos obtener información del issue para saber la línea
        issue_url = f"{host}/api/issues/search?issues={issue_key}"
        session = requests.Session()
        session.auth = HTTPBasicAuth(token, '')
        
        response = session.get(issue_url, timeout=30)
        if response.status_code != 200:
            return None
            
        issue_data = response.json()
        issues = issue_data.get('issues', [])
        if not issues:
            return None
            
        issue = issues[0]
        text_range = issue.get('textRange', {})
        line = text_range.get('startLine')
        
        if not line:
            return None
        
        # Consultar información de SCM para esa línea específica
        scm_url = (
            f"{host}/api/sources/scm"
            f"?key={component}"
            f"&from={line}"
            f"&to={line}"
        )
        
        scm_response = session.get(scm_url, timeout=30)
        if scm_response.status_code == 200:
            scm_data = scm_response.json()
            scm_records = scm_data.get('scm', [])
            if scm_records and len(scm_records) > 0:
                author = scm_records[0].get('author')
                return author
        
        return None
        
    except Exception as e:
        # Si falla, retornar None silenciosamente
        return None


def filter_issues_by_author(
    input_json: str,
    output_json: str,
    output_csv: str,
    host: str,
    token: str,
    authors: List[str]
) -> None:
    """
    Filtra issues por autor.
    
    Args:
        input_json: Archivo JSON de entrada con todos los issues
        output_json: Archivo JSON de salida con issues filtrados
        output_csv: Archivo CSV de salida con issues filtrados
        host: URL del servidor SonarQube
        token: Token de autenticación
        authors: Lista de nombres/emails de autores a filtrar
    """
    print(f"📖 Leyendo issues desde: {input_json}")
    
    with open(input_json, 'r', encoding='utf-8') as f:
        data = json.load(f)
    
    all_issues = data.get('issues', [])
    print(f"📊 Total de issues a procesar: {len(all_issues)}")
    
    filtered_issues = []
    session = requests.Session()
    session.auth = HTTPBasicAuth(token, '')
    
    print(f"\n🔍 Filtrando issues por autor: {', '.join(authors)}")
    print("   (Esto puede tomar varios minutos...)")
    
    for i, issue in enumerate(all_issues, 1):
        if i % 50 == 0:
            print(f"   Procesados: {i}/{len(all_issues)}")
        
        issue_key = issue.get('key')
        component = issue.get('component', '')
        
        # Intentar obtener el autor
        author = get_issue_author(host, token, issue_key, component)
        
        # Verificar si el autor coincide con alguno de los filtros
        if author:
            # Normalizar para comparación (case-insensitive)
            author_lower = author.lower()
            authors_lower = [a.lower() for a in authors]
            
            # Verificar coincidencias parciales o exactas
            matches = False
            for filter_author in authors_lower:
                if filter_author in author_lower or author_lower in filter_author:
                    matches = True
                    break
            
            if matches:
                # Agregar información del autor al issue
                issue['author'] = author
                filtered_issues.append(issue)
    
    print(f"\n✅ Issues filtrados: {len(filtered_issues)} de {len(all_issues)}")
    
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
        'issues': filtered_issues
    }
    
    with open(output_json, 'w', encoding='utf-8') as f:
        json.dump(filtered_data, f, indent=2, ensure_ascii=False)
    
    print(f"📄 Issues filtrados guardados en: {output_json}")
    
    # Guardar CSV filtrado
    import csv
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
            
            row = {
                'file_path': file_path,
                'severity': issue.get('severity', 'N/A'),
                'rule': issue.get('rule', 'N/A'),
                'message': issue.get('message', 'N/A'),
                'type': issue.get('type', 'N/A'),
                'impacts': 'N/A',  # Simplificado
                'line': line,
                'status': issue.get('status', 'N/A'),
                'effort': issue.get('effort', 'N/A'),
                'creation_date': issue.get('creationDate', 'N/A'),
                'author': issue.get('author', 'N/A')
            }
            writer.writerow(row)
    
    print(f"📊 CSV filtrado guardado en: {output_csv}")


def main():
    parser = argparse.ArgumentParser(
        description='Filtra issues de SonarQube por autor'
    )
    
    parser.add_argument('-i', '--input', required=True, help='Archivo JSON de entrada')
    parser.add_argument('-o', '--output-json', required=True, help='Archivo JSON de salida')
    parser.add_argument('-c', '--output-csv', required=True, help='Archivo CSV de salida')
    parser.add_argument('-H', '--host', required=True, help='URL del servidor SonarQube')
    parser.add_argument('-t', '--token', required=True, help='Token de autenticación')
    parser.add_argument('-a', '--authors', nargs='+', required=True,
                       help='Nombres o emails de autores a filtrar')
    
    args = parser.parse_args()
    
    filter_issues_by_author(
        args.input,
        args.output_json,
        args.output_csv,
        args.host,
        args.token,
        args.authors
    )


if __name__ == '__main__':
    main()
