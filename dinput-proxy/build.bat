@echo off
rem Builds bin\dinput.dll (32-bit). Needs Visual Studio 2022 Build Tools with the C++ workload.
setlocal
cd /d "%~dp0"
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvarsall.bat" x86 >nul || exit /b 1
if not exist bin mkdir bin
if not exist obj mkdir obj
rc /nologo /fo obj\dinput.res dinput.rc || exit /b 1
cl /nologo /O2 /W3 /LD /MT /Brepro /Foobj\ dinput.c obj\dinput.res /Fe:bin\dinput.dll /link /DEF:dinput.def /BREPRO /IMPLIB:obj\dinput.lib user32.lib advapi32.lib dxguid.lib || exit /b 1
