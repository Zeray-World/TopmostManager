@echo off
chcp 936 >nul 2>&1
setlocal enabledelayedexpansion
title 一键编译 - 置顶窗口管理

REM ============================================================
REM   编译 GUI 版：置顶窗口管理.exe
REM   编译 CLI 版：NoTopmost.exe
REM   只用 Windows 自带的 .NET 编译器，不需要 Visual Studio
REM ============================================================

cd /d "%~dp0"

echo ========================================
echo        一键编译 置顶窗口管理
echo ========================================
echo.

REM ---- 1) 找 csc.exe：优先 v3.5(目标 .NET 2.0)，退到 v4.0 ----
set "CSC="
set "CV="
for %%V in (v3.5 v4.0.30319) do (
    if exist "%SystemRoot%\Microsoft.NET\Framework\%%V\csc.exe" (
        if not defined CSC (
            set "CSC=%SystemRoot%\Microsoft.NET\Framework\%%V\csc.exe"
            set "CV=%%V"
        )
    )
)

if not defined CSC (
    echo [错误] 没有找到 csc.exe。
    echo        请确认系统已安装 .NET Framework 3.5 或 4.x。
    echo.
    pause
    exit /b 1
)
echo [信息] 编译器 : !CSC!
echo [信息] 版本   : !CV!
echo.

REM ---- 2) 检查源码 ----
if not exist "src\Program.cs" (
    echo [错误] 找不到 src\Program.cs
    echo        请在解压后的完整目录里运行本脚本。
    pause
    exit /b 1
)
if not exist "src\MainForm.cs" (
    echo [错误] 找不到 src\MainForm.cs
    pause
    exit /b 1
)
if not exist "src\Scanner.cs" (
    echo [错误] 找不到 src\Scanner.cs
    pause
    exit /b 1
)
if not exist "src\Native.cs" (
    echo [错误] 找不到 src\Native.cs
    pause
    exit /b 1
)
echo [信息] 源码检查通过 ^(4 个 .cs^)
echo.

REM ---- 3) 生成响应文件（中文路径必须走 rsp，命令行直接传会乱码）----
set "RSP_GUI=%TEMP%\tmg_gui_%RANDOM%.rsp"
set "RSP_CLI=%TEMP%\tmg_cli_%RANDOM%.rsp"

> "%RSP_GUI%" echo /nologo
>>"%RSP_GUI%" echo /target:winexe
>>"%RSP_GUI%" echo /platform:x86
>>"%RSP_GUI%" echo /optimize+
>>"%RSP_GUI%" echo /warn:3
>>"%RSP_GUI%" echo /out:"%~dp0置顶窗口管理.exe"
if exist "app.ico" >>"%RSP_GUI%" echo /win32icon:"%~dp0app.ico"
>>"%RSP_GUI%" echo /reference:System.dll
>>"%RSP_GUI%" echo /reference:System.Drawing.dll
>>"%RSP_GUI%" echo /reference:System.Windows.Forms.dll
for %%F in ("%~dp0src\*.cs") do >>"%RSP_GUI%" echo "%%~fF"

REM ---- 4) 编译 GUI ----
echo [信息] 正在编译 置顶窗口管理.exe ...
"%CSC%" "@%RSP_GUI%"
if errorlevel 1 (
    echo.
    echo [失败] GUI 版编译出错，见上方信息。
    del "%RSP_GUI%" >nul 2>&1
    pause
    exit /b 1
)
del "%RSP_GUI%" >nul 2>&1
echo [成功] 置顶窗口管理.exe
for %%F in ("%~dp0置顶窗口管理.exe") do echo         大小: %%~zF 字节
echo.

REM ---- 5) 编译 CLI 版（可选，源码存在才编）----
if exist "NoTopmost.cs" (
    > "%RSP_CLI%" echo /nologo
    >>"%RSP_CLI%" echo /target:exe
    >>"%RSP_CLI%" echo /platform:x86
    >>"%RSP_CLI%" echo /optimize+
    >>"%RSP_CLI%" echo /warn:0
    >>"%RSP_CLI%" echo /out:"%~dp0NoTopmost.exe"
    >>"%RSP_CLI%" echo /reference:System.dll
    >>"%RSP_CLI%" echo "%~dp0NoTopmost.cs"

    echo [信息] 正在编译 NoTopmost.exe ^(命令行版^) ...
    "%CSC%" "@%RSP_CLI%"
    if errorlevel 1 (
        echo [警告] 命令行版编译失败，GUI 版不受影响。
    ) else (
        echo [成功] NoTopmost.exe
        for %%F in ("%~dp0NoTopmost.exe") do echo         大小: %%~zF 字节
    )
    del "%RSP_CLI%" >nul 2>&1
    echo.
)

REM ---- 6) 收尾 ----
echo ========================================
echo                  完成
echo ========================================
echo.
echo 产物:
echo   置顶窗口管理.exe   图形界面版，双击即用
if exist "NoTopmost.exe" echo   NoTopmost.exe      命令行版，配合 一键取消置顶.bat
echo.
echo 目标平台: 32 位 PE32
echo 运行环境: .NET Framework 2.0 及以上
echo           Win7 自带 3.5.1，Win10/11 自带 4.x
echo.
pause
