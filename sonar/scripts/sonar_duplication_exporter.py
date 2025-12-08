#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
SonarQube Duplication Exporter
Extrae métricas de duplicación de código de SonarQube y las exporta a JSON.

Uso:
    python sonar_duplication_exporter.py --token YOUR_TOKEN --host https://sonar.example.com --project my-project-key
"""

import argparse
import json
import sys
from typing import Dict, Any, List
import requests
from requests.auth import HTTPBasicAuth

# Configurar stdout para UTF-8 en Windows
if sys.platform == 'win32':
    import codecs
    sys.stdout = codecs.getwriter('utf-8')(sys.stdout.buffer, 'strict')


class SonarDuplicationExporter:
    """Extrae métricas de duplicación de SonarQube y las exporta a JSON."""

    def __init__(self, token: str, host: str, project_key: str):
        """
        Inicializa el exportador.

        Args:
            token: Token de autenticación de SonarQube
            host: URL del servidor SonarQube (ej: https://sonar.example.com)
            project_key: Clave del proyecto en SonarQube
        """
        self.token = token
        self.host = host.rstrip('/')
        self.project_key = project_key
        self.session = requests.Session()
        self.session.auth = HTTPBasicAuth(token, '')

    def fetch_duplicates_by_file(self, output_file: str = 'duplicates_by_file.json') -> Dict[str, Any]:
        """
        Obtiene las métricas de duplicación por archivo (component tree).

        Args:
            output_file: Nombre del archivo JSON de salida

        Returns:
            Datos de duplicación por archivo
        """
        print(f"🔍 Consultando duplicación por archivo del proyecto '{self.project_key}'...")

        all_components = []
        page = 1
        page_size = 500

        while True:
            url = (
                f"{self.host}/api/measures/component_tree"
                f"?component={self.project_key}"
                f"&metricKeys=duplicated_lines_density"
                f"&ps={page_size}"
                f"&p={page}"
            )

            try:
                print(f"   Página {page}...", end='', flush=True)
                response = self.session.get(url, timeout=30)
                response.raise_for_status()
                data = response.json()

                components = data.get('components', [])
                all_components.extend(components)

                paging = data.get('paging', {})
                total = paging.get('total', 0)
                page_index = paging.get('pageIndex', page)
                page_size_actual = paging.get('pageSize', page_size)

                print(f" ✓ ({len(components)} componentes)")

                # Verificar si hay más páginas
                if len(all_components) >= total or len(components) < page_size_actual:
                    break

                page += 1

            except requests.exceptions.RequestException as e:
                print(f"\n❌ Error en petición HTTP: {e}", file=sys.stderr)
                sys.exit(1)
            except json.JSONDecodeError as e:
                print(f"\n❌ Error al parsear JSON: {e}", file=sys.stderr)
                sys.exit(1)

        # Actualizar el objeto data con todos los componentes
        data['components'] = all_components
        data['paging']['total'] = len(all_components)

        print(f"✅ Total de componentes obtenidos: {len(all_components)}")

        # Guardar a JSON
        try:
            with open(output_file, 'w', encoding='utf-8') as f:
                json.dump(data, f, indent=2, ensure_ascii=False)
            print(f"📄 Duplicados por archivo exportados a: {output_file}")
        except IOError as e:
            print(f"❌ Error al escribir archivo JSON: {e}", file=sys.stderr)
            sys.exit(1)

        return data

    def fetch_project_duplication(self, output_file: str = 'duplication.json') -> Dict[str, Any]:
        """
        Obtiene las métricas de duplicación del proyecto completo.

        Args:
            output_file: Nombre del archivo JSON de salida

        Returns:
            Datos de duplicación del proyecto
        """
        print(f"\n🔍 Consultando métricas de duplicación del proyecto '{self.project_key}'...")

        url = (
            f"{self.host}/api/measures/component"
            f"?component={self.project_key}"
            f"&metricKeys=duplicated_lines_density,duplicated_blocks,duplicated_files,duplicated_lines"
        )

        try:
            response = self.session.get(url, timeout=30)
            response.raise_for_status()
            data = response.json()

            print(f"✅ Métricas de duplicación obtenidas exitosamente")

            # Guardar a JSON
            with open(output_file, 'w', encoding='utf-8') as f:
                json.dump(data, f, indent=2, ensure_ascii=False)
            print(f"📄 Métricas de duplicación exportadas a: {output_file}")

            return data

        except requests.exceptions.RequestException as e:
            print(f"\n❌ Error en petición HTTP: {e}", file=sys.stderr)
            sys.exit(1)
        except json.JSONDecodeError as e:
            print(f"\n❌ Error al parsear JSON: {e}", file=sys.stderr)
            sys.exit(1)
        except IOError as e:
            print(f"❌ Error al escribir archivo JSON: {e}", file=sys.stderr)
            sys.exit(1)

    def generate_summary(self, project_data: Dict[str, Any], files_data: Dict[str, Any]):
        """
        Genera un resumen estadístico de la duplicación.

        Args:
            project_data: Datos de duplicación del proyecto
            files_data: Datos de duplicación por archivo
        """
        print("\n" + "="*60)
        print("📈 RESUMEN DE DUPLICACIÓN")
        print("="*60)

        # Métricas del proyecto
        component = project_data.get('component', {})
        measures = component.get('measures', [])

        metrics_dict = {}
        for measure in measures:
            metric = measure.get('metric', '')
            value = measure.get('value', 'N/A')
            metrics_dict[metric] = value

        print(f"\n🔹 Métricas del Proyecto:")
        print(f"   Densidad de líneas duplicadas:  {metrics_dict.get('duplicated_lines_density', 'N/A')}%")
        print(f"   Líneas duplicadas:               {metrics_dict.get('duplicated_lines', 'N/A')}")
        print(f"   Bloques duplicados:              {metrics_dict.get('duplicated_blocks', 'N/A')}")
        print(f"   Archivos duplicados:             {metrics_dict.get('duplicated_files', 'N/A')}")

        # Análisis de archivos
        components = files_data.get('components', [])
        files_with_duplication = 0
        total_density = 0.0

        for comp in components:
            measures_comp = comp.get('measures', [])
            for measure in measures_comp:
                if measure.get('metric') == 'duplicated_lines_density':
                    try:
                        density = float(measure.get('value', '0'))
                        if density > 0:
                            files_with_duplication += 1
                        total_density += density
                    except ValueError:
                        pass

        print(f"\n🔹 Análisis por Archivo:")
        print(f"   Total de componentes:            {len(components)}")
        print(f"   Archivos con duplicación:        {files_with_duplication}")
        print(f"   Archivos sin duplicación:        {len(components) - files_with_duplication}")
        if len(components) > 0:
            print(f"   Densidad promedio:               {total_density/len(components):.2f}%")

        # Top archivos con mayor duplicación
        print(f"\n🔹 Top 10 Archivos con Mayor Duplicación:")
        duplicated_files = []
        for comp in components:
            measures_comp = comp.get('measures', [])
            for measure in measures_comp:
                if measure.get('metric') == 'duplicated_lines_density':
                    try:
                        density = float(measure.get('value', '0'))
                        if density > 0:
                            file_name = comp.get('name', 'N/A')
                            file_path = comp.get('path', 'N/A')
                            duplicated_files.append({
                                'name': file_name,
                                'path': file_path,
                                'density': density
                            })
                    except ValueError:
                        pass

        duplicated_files.sort(key=lambda x: x['density'], reverse=True)
        for i, file_info in enumerate(duplicated_files[:10], 1):
            print(f"   {i:2}. {file_info['name']:40} {file_info['density']:6.2f}%")
            if len(file_info['path']) > 43:
                print(f"       {file_info['path']}")


def main():
    """Función principal del script."""
    parser = argparse.ArgumentParser(
        description='Exporta métricas de duplicación de código de SonarQube a JSON',
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Ejemplos de uso:
  python sonar_duplication_exporter.py --token abc123 --host https://sonar.company.com --project my-project
  python sonar_duplication_exporter.py -t abc123 -H https://sonar.company.com -p my-project

Archivos generados:
  - duplicates_by_file.json: Duplicación por archivo (component tree)
  - duplication.json: Métricas de duplicación del proyecto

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
        '--files-output',
        default='duplicates_by_file.json',
        help='Archivo JSON para duplicados por archivo (default: duplicates_by_file.json)'
    )

    parser.add_argument(
        '--project-output',
        default='duplication.json',
        help='Archivo JSON para métricas del proyecto (default: duplication.json)'
    )

    parser.add_argument(
        '--no-summary',
        action='store_true',
        help='No mostrar resumen estadístico'
    )

    args = parser.parse_args()

    # Crear instancia del exportador
    exporter = SonarDuplicationExporter(
        token=args.token,
        host=args.host,
        project_key=args.project
    )

    # Obtener duplicados por archivo
    files_data = exporter.fetch_duplicates_by_file(args.files_output)

    # Obtener métricas del proyecto
    project_data = exporter.fetch_project_duplication(args.project_output)

    # Generar resumen si se solicita
    if not args.no_summary:
        exporter.generate_summary(project_data, files_data)


if __name__ == '__main__':
    main()
