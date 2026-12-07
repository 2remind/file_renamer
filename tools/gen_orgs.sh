#!/bin/sh
# 기본 직제 생성 (Git Bash): sh tools/gen_orgs.sh [xlsx 경로]
cd "$(dirname "$0")/.." || exit 1
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
XLSX="${1:-../cbe_pa_summary/기관현황.xlsx}"
mkdir -p dist/tools data
MSYS_NO_PATHCONV=1 "$CSC" /nologo /utf8output /codepage:65001 /target:exe '/out:dist\tools\GenOrgs.exe' /r:System.Core.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$(cygpath -w tools/GenOrgs.cs)" "$(cygpath -w src/XlsxReader.cs)" "$(cygpath -w src/OrgData.cs)" || exit 2
dist/tools/GenOrgs.exe "$(cygpath -w "$XLSX")" "$(cygpath -w data/orgs_default.tsv)"
