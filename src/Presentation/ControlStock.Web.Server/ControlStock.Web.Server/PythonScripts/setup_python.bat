@echo off
echo ====================================
echo Configurando entorno Python...
echo ====================================

cd /d "%~dp0"

REM Verificar si Python está instalado
python --version >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: Python no está instalado. Por favor instala Python 3.8+ desde https://www.python.org/
    exit /b 1
)

REM Crear entorno virtual si no existe
if not exist ".venv" (
    echo Creando entorno virtual...
    python -m venv .venv
)

REM Activar entorno virtual
echo Activando entorno virtual...
call .venv\Scripts\activate.bat

REM Instalar dependencias
echo Instalando dependencias...
python -m pip install --upgrade pip
pip install -r requirements.txt

echo ====================================
echo Entorno Python configurado exitosamente
echo ====================================
pause