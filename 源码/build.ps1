# 重新编译外壳程序（需要 .NET Framework 4.x 自带的 csc）
# 用法：在 PowerShell 里执行  .\build.ps1
# 依赖：本目录上一级需要的三个文件
#   Microsoft.Web.WebView2.Core.dll
#   Microsoft.Web.WebView2.WinForms.dll
#   WebView2Loader.dll
# 来自 NuGet 包 Microsoft.Web.WebView2（lib\net462 与 runtimes\win-x64\native）

$root = Split-Path -Parent $PSScriptRoot
$csc  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
  /out:"$root\极简闹钟.exe" `
  /win32icon:"$PSScriptRoot\app.ico" `
  /win32manifest:"$PSScriptRoot\app.manifest" `
  /r:"$root\Microsoft.Web.WebView2.Core.dll" `
  /r:"$root\Microsoft.Web.WebView2.WinForms.dll" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.dll `
  "$PSScriptRoot\Program.cs"

if ($LASTEXITCODE -eq 0) { "编译完成：$root\极简闹钟.exe" }
