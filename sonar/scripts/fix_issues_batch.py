#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script para procesar y corregir issues de SonarQube en batch
"""

import csv
import json
from collections import defaultdict

def get_issues_by_file():
    """Obtiene issues agrupados por archivo"""
    with open('sonar_report/sonar_issues_filtered.csv', 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        issues = [i for i in reader if any(rule in i['rule'] for rule in ['CA1873', 'S1192', 'S6664'])]
    
    files = defaultdict(list)
    for issue in issues:
        files[issue['file_path']].append(issue)
    
    return dict(sorted(files.items(), key=lambda x: len(x[1]), reverse=True))

if __name__ == '__main__':
    files = get_issues_by_file()
    print(f"Total archivos a procesar: {len(files)}")
    print("\nTop 30 archivos con más issues:")
    for i, (file, issues) in enumerate(list(files.items())[:30], 1):
        ca1873 = len([i for i in issues if 'CA1873' in i['rule']])
        s1192 = len([i for i in issues if 'S1192' in i['rule']])
        s6664 = len([i for i in issues if 'S6664' in i['rule']])
        print(f"{i:2}. {file}")
        print(f"    CA1873: {ca1873}, S1192: {s1192}, S6664: {s6664}, Total: {len(issues)}")
