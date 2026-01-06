#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
SonarQube Issues Exporter
Extrae issues abiertos de SonarQube y los exporta a CSV con paginación automática.

Uso:
    python sonar_issues_exporter.py --token YOUR_TOKEN --host https://sonar.example.com --project my-project-key
"""

import argparse
import csv
import json
import sys
from typing import List, Dict, Any
import requests
from requests.auth import HTTPBasicAuth

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


class SonarQubeExporter:
    """Extrae issues de SonarQube y los exporta a CSV."""

    def __init__(self, token: str, host: str, project_key: str, branch: str = None):
        """
        Inicializa el exportador.

        Args:
            token: Token de autenticación de SonarQube
            host: URL del servidor SonarQube (ej: https://sonar.example.com)
            project_key: Clave del proyecto en SonarQube
            branch: Nombre de la rama (opcional)
        """
        self.token = token
        self.host = host.rstrip('/')
        self.project_key = project_key
        self.branch = branch
        self.session = requests.Session()
        self.session.auth = HTTPBasicAuth(token, '')

    def fetch_all_issues(self) -> List[Dict[str, Any]]:
        """
        Obtiene todos los issues abiertos del proyecto con paginación automática.

        Returns:
            Lista de todos los issues abiertos
        """
        all_issues = []
        page = 1
        page_size = 500

        branch_info = f" (rama: {self.branch})" if self.branch else ""
        print(f"🔍 Consultando issues del proyecto '{self.project_key}'{branch_info}...")

        while True:
            url = (
                f"{self.host}/api/issues/search"
                f"?componentKeys={self.project_key}"
                f"&statuses=OPEN"
                f"&ps={page_size}"
                f"&p={page}"
            )
            if self.branch:
                url += f"&branch={self.branch}"

            try:
                print(f"   Página {page}...", end='', flush=True)
                response = self.session.get(url, timeout=30)
                response.raise_for_status()
                data = response.json()

                issues = data.get('issues', [])
                all_issues.extend(issues)

                total = data.get('total', 0)
                paging = data.get('paging', {})
                page_index = paging.get('pageIndex', page)
                page_size_actual = paging.get('pageSize', page_size)

                print(f" ✓ ({len(issues)} issues)")

                # Verificar si hay más páginas
                if len(all_issues) >= total or len(issues) < page_size_actual:
                    break

                page += 1

            except requests.exceptions.RequestException as e:
                print(f"\n❌ Error en petición HTTP: {e}", file=sys.stderr)
                sys.exit(1)
            except json.JSONDecodeError as e:
                print(f"\n❌ Error al parsear JSON: {e}", file=sys.stderr)
                sys.exit(1)

        print(f"✅ Total de issues abiertos obtenidos: {len(all_issues)}")
        return all_issues

    def format_impacts(self, impacts: List[Dict[str, str]]) -> str:
        """
        Formatea los impactos en una cadena legible.

        Args:
            impacts: Lista de impactos del issue

        Returns:
            Cadena formateada con los impactos
        """
        if not impacts:
            return "N/A"

        formatted = []
        for impact in impacts:
            quality = impact.get('softwareQuality', 'UNKNOWN')
            severity = impact.get('severity', 'UNKNOWN')
            formatted.append(f"{quality}:{severity}")

        return " | ".join(formatted)

    def extract_file_path(self, component: str) -> str:
        """
        Extrae la ruta del archivo desde el componente.

        Args:
            component: Identificador del componente en formato 'project:path'

        Returns:
            Ruta completa del archivo
        """
        if ':' in component:
            return component.split(':', 1)[1]
        return component

    def export_to_csv(self, issues: List[Dict[str, Any]], output_file: str = 'sonar_issues.csv'):
        """
        Exporta los issues a un archivo CSV.

        Args:
            issues: Lista de issues a exportar
            output_file: Nombre del archivo CSV de salida
        """
        if not issues:
            print("⚠️  No hay issues para exportar.")
            return

        fieldnames = [
            'file_path',
            'severity',
            'rule',
            'message',
            'type',
            'impacts',
            'line',
            'status',
            'effort',
            'creation_date'
        ]

        try:
            with open(output_file, 'w', newline='', encoding='utf-8') as csvfile:
                writer = csv.DictWriter(csvfile, fieldnames=fieldnames, quoting=csv.QUOTE_ALL)
                writer.writeheader()

                for issue in issues:
                    # Extraer línea de inicio si existe
                    text_range = issue.get('textRange', {})
                    line = text_range.get('startLine', 'N/A')

                    row = {
                        'file_path': self.extract_file_path(issue.get('component', 'N/A')),
                        'severity': issue.get('severity', 'N/A'),
                        'rule': issue.get('rule', 'N/A'),
                        'message': issue.get('message', 'N/A'),
                        'type': issue.get('type', 'N/A'),
                        'impacts': self.format_impacts(issue.get('impacts', [])),
                        'line': line,
                        'status': issue.get('status', 'N/A'),
                        'effort': issue.get('effort', 'N/A'),
                        'creation_date': issue.get('creationDate', 'N/A')
                    }
                    writer.writerow(row)

            print(f"📊 Issues exportados exitosamente a: {output_file}")
            print(f"   Total de registros: {len(issues)}")

        except IOError as e:
            print(f"❌ Error al escribir archivo CSV: {e}", file=sys.stderr)
            sys.exit(1)

    def export_to_json(self, issues: List[Dict[str, Any]], output_file: str = 'sonar_issues_open.json'):
        """
        Exporta los issues abiertos a un archivo JSON.

        Args:
            issues: Lista de issues a exportar
            output_file: Nombre del archivo JSON de salida
        """
        if not issues:
            print("⚠️  No hay issues para exportar.")
            return

        # Calcular effort total
        effort_total = 0
        for issue in issues:
            effort_str = issue.get('effort', '0min')
            if effort_str and effort_str not in ['N/A', '']:
                # Extraer números del effort (ej: "5min" -> 5)
                import re
                numbers = re.findall(r'\d+', effort_str)
                if numbers:
                    effort_total += int(numbers[0])

        # Crear estructura de datos compatible con la API de SonarQube
        filtered_data = {
            'total': len(issues),
            'p': 1,
            'ps': len(issues),
            'paging': {
                'pageIndex': 1,
                'pageSize': len(issues),
                'total': len(issues)
            },
            'effortTotal': effort_total,
            'debtTotal': effort_total,
            'issues': issues
        }

        try:
            with open(output_file, 'w', encoding='utf-8') as f:
                json.dump(filtered_data, f, indent=2, ensure_ascii=False)

            print(f"📄 Issues exportados exitosamente a JSON: {output_file}")
            print(f"   Total de registros: {len(issues)}")

        except IOError as e:
            print(f"❌ Error al escribir archivo JSON: {e}", file=sys.stderr)
            sys.exit(1)

    def generate_summary(self, issues: List[Dict[str, Any]]):
        """
        Genera un resumen estadístico de los issues.

        Args:
            issues: Lista de issues
        """
        if not issues:
            return

        print("\n" + "="*60)
        print("📈 RESUMEN ESTADÍSTICO")
        print("="*60)

        # Por tipo
        types = {}
        severities = {}
        rules = {}

        for issue in issues:
            issue_type = issue.get('type', 'UNKNOWN')
            severity = issue.get('severity', 'UNKNOWN')
            rule = issue.get('rule', 'UNKNOWN')

            types[issue_type] = types.get(issue_type, 0) + 1
            severities[severity] = severities.get(severity, 0) + 1
            rules[rule] = rules.get(rule, 0) + 1

        print(f"\n🔹 Por Tipo:")
        for t, count in sorted(types.items(), key=lambda x: x[1], reverse=True):
            print(f"   {t:15} {count:4} ({count/len(issues)*100:.1f}%)")

        print(f"\n🔹 Por Severidad:")
        severity_order = ['BLOCKER', 'CRITICAL', 'MAJOR', 'MINOR', 'INFO']
        for s in severity_order:
            if s in severities:
                count = severities[s]
                print(f"   {s:15} {count:4} ({count/len(issues)*100:.1f}%)")

        print(f"\n🔹 Top 10 Reglas:")
        top_rules = sorted(rules.items(), key=lambda x: x[1], reverse=True)[:10]
        for rule, count in top_rules:
            print(f"   {rule:20} {count:4}")


def main():
    """Función principal del script."""
    parser = argparse.ArgumentParser(
        description='Exporta issues abiertos de SonarQube a CSV',
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Ejemplos de uso:
  python sonar_issues_exporter.py --token abc123 --host https://sonar.company.com --project my-project
  python sonar_issues_exporter.py -t abc123 -H https://sonar.company.com -p my-project -o issues.csv

Nota: El token puede ser un token de usuario o un token de proyecto.
        """
    )

    parser.add_argument(
        '-t', '--token',
        required=True,
        help='Token de autenticación de SonarQube'
    )

    parser.add_argument(
        '-H', '--host',
        required=True,
        help='URL del servidor SonarQube (ej: https://sonar.example.com)'
    )

    parser.add_argument(
        '-p', '--project',
        required=True,
        help='Clave del proyecto (PROJECT_KEY)'
    )

    parser.add_argument(
        '-b', '--branch',
        default=None,
        help='Nombre de la rama (opcional, ej: feat/initial_version)'
    )

    parser.add_argument(
        '-o', '--output',
        default='sonar_issues.csv',
        help='Archivo CSV de salida (default: sonar_issues.csv)'
    )

    parser.add_argument(
        '-j', '--json-output',
        default='sonar_issues_open.json',
        help='Archivo JSON de salida (default: sonar_issues_open.json)'
    )

    parser.add_argument(
        '--no-summary',
        action='store_true',
        help='No mostrar resumen estadístico'
    )

    parser.add_argument(
        '--no-json',
        action='store_true',
        help='No exportar archivo JSON (solo CSV)'
    )

    # Manejo especial para -h/--host vs -h/--help
    args = None
    try:
        args = parser.parse_args()
    except SystemExit:
        # Si hay error, intentar parsear de nuevo
        sys.exit(1)

    # Crear instancia del exportador
    exporter = SonarQubeExporter(
        token=args.token,
        host=args.host,
        project_key=args.project,
        branch=args.branch
    )

    # Obtener todos los issues
    issues = exporter.fetch_all_issues()

    # Generar resumen si se solicita
    if not args.no_summary:
        exporter.generate_summary(issues)

    # Exportar a CSV
    print()
    exporter.export_to_csv(issues, args.output)

    # Exportar a JSON si se solicita
    if not args.no_json:
        print()
        exporter.export_to_json(issues, args.json_output)


if __name__ == '__main__':
    main()
