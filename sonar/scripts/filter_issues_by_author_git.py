#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Filtra issues de SonarQube por autor usando Git blame local.
Más eficiente que consultar la API de SonarQube para cada issue.
"""

import argparse
import json
import sys
import subprocess
import os
from typing import List, Dict, Any, Set
from collections import defaultdict

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


def get_git_author(file_path: str, line: int, repo_root: str) -> str:
    """
    Obtiene el autor de una línea específica usando Git blame.
    
    Args:
        file_path: Ruta del archivo relativa al repo
        line: Número de línea
        repo_root: Directorio raíz del repositorio
    
    Returns:
        Email del autor o None si no se puede obtener
    """
    try:
        full_path = os.path.join(repo_root, file_path)
        if not os.path.exists(full_path):
            return None
        
        # Ejecutar git blame para obtener el autor de la línea
        result = subprocess.run(
            ['git', 'blame', '-L', f'{line},{line}', '--porcelain', full_path],
            cwd=repo_root,
            capture_output=True,
            text=True,
            timeout=10
        )
        
        if result.returncode != 0:
            return None
        
        # Parsear la salida de git blame --porcelain
        # Formato: author-mail <email>
        output = result.stdout
        for line_text in output.split('\n'):
            if line_text.startswith('author-mail '):
                email = line_text.replace('author-mail ', '').strip()
                # Remover < > si están presentes
                email = email.strip('<>')
                return email
        
        return None
        
    except Exception as e:
        # Si falla, retornar None silenciosamente
        return None


def filter_issues_by_author(
    input_json: str,
    output_json: str,
    output_csv: str,
    repo_root: str,
    authors: List[str]
) -> None:
    """
    Filtra issues por autor usando Git blame.
    
    Args:
        input_json: Archivo JSON de entrada con todos los issues
        output_json: Archivo JSON de salida con issues filtrados
        output_csv: Archivo CSV de salida con issues filtrados
        repo_root: Directorio raíz del repositorio Git
        authors: Lista de nombres/emails de autores a filtrar
    """
    print(f"📖 Leyendo issues desde: {input_json}")
    
    with open(input_json, 'r', encoding='utf-8') as f:
        data = json.load(f)
    
    all_issues = data.get('issues', [])
    print(f"📊 Total de issues a procesar: {len(all_issues)}")
    
    # Normalizar autores para comparación
    authors_normalized = []
    for author in authors:
        # Agregar variaciones comunes
        authors_normalized.append(author.lower())
        authors_normalized.append(author.lower().replace(' ', '.'))
        authors_normalized.append(author.lower().replace(' ', '_'))
        # Si es un email, también agregar solo el nombre de usuario
        if '@' in author:
            username = author.split('@')[0].lower()
            authors_normalized.append(username)
    
    authors_normalized = list(set(authors_normalized))
    
    print(f"\n🔍 Filtrando issues por autor: {', '.join(authors)}")
    print("   (Usando Git blame localmente...)")
    
    # Agrupar issues por archivo para optimizar git blame
    issues_by_file = defaultdict(list)
    for issue in all_issues:
        component = issue.get('component', '')
        file_path = component.split(':', 1)[1] if ':' in component else component
        issues_by_file[file_path].append(issue)
    
    filtered_issues = []
    processed = 0
    
    for file_path, file_issues in issues_by_file.items():
        if processed % 10 == 0:
            print(f"   Procesando archivos: {processed}/{len(issues_by_file)}")
        
        # Obtener autores de todas las líneas del archivo de una vez
        # usando git blame para el archivo completo
        try:
            full_path = os.path.join(repo_root, file_path)
            if not os.path.exists(full_path):
                processed += 1
                continue
            
            # Ejecutar git blame para todo el archivo
            result = subprocess.run(
                ['git', 'blame', '--porcelain', full_path],
                cwd=repo_root,
                capture_output=True,
                text=True,
                timeout=30
            )
            
            if result.returncode != 0:
                processed += 1
                continue
            
            # Parsear git blame output
            # Formato: líneas con "author-mail <email>" seguidas de líneas de código
            blame_lines = {}
            current_email = None
            line_num = 1
            
            for line_text in result.stdout.split('\n'):
                if line_text.startswith('author-mail '):
                    email = line_text.replace('author-mail ', '').strip().strip('<>')
                    current_email = email.lower()
                elif line_text.startswith('\t') and current_email:
                    # Esta es una línea de código
                    blame_lines[line_num] = current_email
                    line_num += 1
                elif line_text.startswith('filename '):
                    # Nuevo bloque, resetear
                    current_email = None
            
        except Exception as e:
            # Si falla git blame para el archivo, intentar línea por línea
            blame_lines = {}
            for issue in file_issues:
                text_range = issue.get('textRange', {})
                line = text_range.get('startLine')
                if line:
                    author = get_git_author(file_path, line, repo_root)
                    if author:
                        blame_lines[line] = author.lower()
        
        # Filtrar issues de este archivo
        for issue in file_issues:
            text_range = issue.get('textRange', {})
            line = text_range.get('startLine')
            
            if not line:
                continue
            
            author_email = blame_lines.get(line)
            if not author_email:
                # Intentar obtener directamente si no está en el cache
                author_email = get_git_author(file_path, line, repo_root)
                if author_email:
                    author_email = author_email.lower()
                    blame_lines[line] = author_email
            
            if author_email:
                # Verificar si el autor coincide
                matches = False
                for filter_author in authors_normalized:
                    if filter_author in author_email or author_email in filter_author:
                        matches = True
                        break
                
                if matches:
                    issue['author'] = author_email
                    filtered_issues.append(issue)
        
        processed += 1
    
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


def main():
    parser = argparse.ArgumentParser(
        description='Filtra issues de SonarQube por autor usando Git blame'
    )
    
    parser.add_argument('-i', '--input', required=True, help='Archivo JSON de entrada')
    parser.add_argument('-o', '--output-json', required=True, help='Archivo JSON de salida')
    parser.add_argument('-c', '--output-csv', required=True, help='Archivo CSV de salida')
    parser.add_argument('-r', '--repo-root', required=True, help='Directorio raíz del repositorio Git')
    parser.add_argument('-a', '--authors', nargs='+', required=True,
                       help='Nombres o emails de autores a filtrar')
    
    args = parser.parse_args()
    
    filter_issues_by_author(
        args.input,
        args.output_json,
        args.output_csv,
        args.repo_root,
        args.authors
    )


if __name__ == '__main__':
    main()
