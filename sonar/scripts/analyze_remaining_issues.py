#!/usr/bin/env python3
"""Script para analizar issues restantes por tipo."""
import json
import sys
from collections import defaultdict

def analyze_issues(json_file: str):
    """Analiza los issues por tipo de regla."""
    with open(json_file, 'r', encoding='utf-8') as f:
        issues = json.load(f)
    
    by_rule = defaultdict(list)
    for issue in issues:
        rule = issue.get('rule', '')
        by_rule[rule].append(issue)
    
    print("=" * 80)
    print("ANALISIS DE ISSUES RESTANTES")
    print("=" * 80)
    print()
    
    for rule, rule_issues in sorted(by_rule.items(), key=lambda x: len(x[1]), reverse=True):
        print(f"{rule}: {len(rule_issues)} issues")
        if len(rule_issues) <= 10:
            for issue in rule_issues[:5]:
                component = issue.get('component', '').split(':')[-1] if ':' in issue.get('component', '') else issue.get('component', '')
                line = issue.get('line', '')
                message = issue.get('message', '')[:70]
                print(f"  - {component}:{line} - {message}")
        print()
    
    # Análisis específico por regla
    print("\n" + "=" * 80)
    print("DETALLES POR REGLA IMPORTANTE")
    print("=" * 80)
    
    for rule in ['S4487', 'S1192', 'S3776', 'S6674', 'S927']:
        rule_issues = [i for i in issues if rule in i.get('rule', '')]
        if rule_issues:
            print(f"\n{rule}: {len(rule_issues)} issues")
            for issue in rule_issues[:10]:
                component = issue.get('component', '').split(':')[-1] if ':' in issue.get('component', '') else issue.get('component', '')
                line = issue.get('line', '')
                message = issue.get('message', '')[:70]
                print(f"  - {component}:{line} - {message}")

if __name__ == '__main__':
    if len(sys.argv) < 2:
        print("Uso: python analyze_remaining_issues.py <json_file>")
        sys.exit(1)
    
    analyze_issues(sys.argv[1])
