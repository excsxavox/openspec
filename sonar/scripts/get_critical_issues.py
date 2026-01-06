#!/usr/bin/env python3
# -*- coding: utf-8 -*-
import csv
import sys

if len(sys.argv) < 2:
    print("Uso: python get_critical_issues.py <csv_file>")
    sys.exit(1)

csv_file = sys.argv[1]
critical_issues = []

with open(csv_file, 'r', encoding='utf-8') as f:
    reader = csv.DictReader(f)
    for row in reader:
        if row['severity'] == 'CRITICAL':
            critical_issues.append(row)

print(f"Total CRITICAL: {len(critical_issues)}\n")
print("Issues CRITICAL:")
for i, row in enumerate(critical_issues[:20], 1):
    print(f"{i}. {row['file_path']}:{row['line']} - {row['rule']}")
    print(f"   {row['message'][:100]}...")
    print()
