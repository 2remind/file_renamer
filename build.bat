@echo off
rem Build dist\FileRenamer.exe with the C# compiler that ships with Windows.
cd /d "%~dp0"
if not exist dist mkdir dist
set RES=/resource:data\orgs.json,FileRenamer.orgs.json /resource:data\orgs_1.0.0.tsv,FileRenamer.orgs_1.0.0.tsv
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /out:dist\FileRenamer.exe /win32manifest:src\app.manifest /win32icon:file_renamer.ico /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll %RES% src\*.cs
