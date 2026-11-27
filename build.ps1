$ErrorActionPreference = 'Stop'
$files = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
$output = Join-Path $PSScriptRoot 'GlassCalendar.exe'
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ "/out:$output" /r:System.Xml.Linq.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll $files
exit $LASTEXITCODE
