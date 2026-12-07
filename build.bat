@echo off
rem Build dist\FileRenamer.exe with the C# compiler that ships with Windows.
cd /d "%~dp0"
if not exist dist mkdir dist
set RES=
if exist data\orgs_default.tsv set RES=/resource:data\orgs_default.tsv,FileRenamer.orgs_default.tsv
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /out:dist\FileRenamer.exe /win32manifest:src\app.manifest /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll %RES% src\*.cs
