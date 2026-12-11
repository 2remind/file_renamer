#!/bin/sh
# 시험 빌드·실행 (Git Bash): sh tests/helper/run.sh
cd "$(dirname "$0")/../.." || exit 1
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
mkdir -p dist/test
SRC=""
for f in src/*.cs tests/helper/*.cs; do
  [ -f "$f" ] && [ "$f" != src/Program.cs ] && SRC="$SRC $(cygpath -w "$f")"
done

RES="/resource:$(cygpath -w data/orgs.json),FileRenamer.orgs.json /resource:$(cygpath -w data/orgs_1.0.0.tsv),FileRenamer.orgs_1.0.0.tsv"
MSYS_NO_PATHCONV=1 "$CSC" /nologo /utf8output /codepage:65001 /target:exe /main:Tests '/out:dist\test\Tests.exe' /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $RES $SRC || exit 2
dist/test/Tests.exe
