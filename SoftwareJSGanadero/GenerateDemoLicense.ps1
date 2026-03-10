#!/usr/bin/env pwsh
<#
.SYNOPSIS
Genera una licencia de demostración para Hacienda Sinaí

.DESCRIPTION
Script que genera una licencia firmada de demostración para testing.
La licencia se guarda en el directorio AppData correcto para que la app la encuentre.

.PARAMETER Days
Número de días de validez de la licencia (default: 365)

.PARAMETER OutputPath
Ruta donde guardar el archivo de licencia (default: %AppData%\Local\JSGanadero\)

.EXAMPLE
.\GenerateDemoLicense.ps1 -Days 90
Genera licencia válida por 90 días

.EXAMPLE
.\GenerateDemoLicense.ps1 -Days 365 -OutputPath "C:\Backup\"
Genera licencia válida por 365 días y la guarda en C:\Backup\
#>

param(
    [int]$Days = 365,
    [string]$OutputPath = ""
)

# Determinar ruta de salida
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $AppDataPath = Join-Path $env:LOCALAPPDATA "JSGanadero"
    $OutputPath = $AppDataPath
}

Write-Host "===================================================" -ForegroundColor Cyan
Write-Host "  Generador de Licencia Demo - Hacienda Sinai" -ForegroundColor Cyan
Write-Host "===================================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "Parametros:" -ForegroundColor Green
Write-Host "  Dias de validez: $Days"
Write-Host "  Ruta de salida: $OutputPath"
Write-Host ""

try {
    # Crear directorio si no existe
    if (-not (Test-Path $OutputPath)) {
        New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
        Write-Host "Directorio creado: $OutputPath" -ForegroundColor Yellow
    }

    # Ejecutar LicenseGenerator
    $generatorProject = "JSGanadero.LicenseGenerator"
    $licensee = "Hacienda Sinai - DEMO"
    $email = "demo@haciendasinai.local"
    $licenseFile = Join-Path $OutputPath "license.json"

    Write-Host "Generando licencia..." -ForegroundColor Yellow

    # Ejecutar el generador de licencias
    & dotnet run --project $generatorProject -- `
        $licensee `
        $email `
        $Days `
        $licenseFile | Out-Null

    # Verificar que se creó el archivo
    if (Test-Path $licenseFile) {
        Write-Host "EXITO: Licencia generada!" -ForegroundColor Green
        Write-Host ""
        Write-Host "Archivo guardado en:" -ForegroundColor Cyan
        Write-Host "   $licenseFile" -ForegroundColor White
        Write-Host ""

        # Mostrar contenido
        $licenseContent = Get-Content $licenseFile | ConvertFrom-Json
        Write-Host "Detalles:" -ForegroundColor Green
        Write-Host "  Licenciatario: $($licenseContent.licensee)"
        Write-Host "  Email: $($licenseContent.email)"
        Write-Host "  Valida por: $Days dias"
        Write-Host "  Edicion: $($licenseContent.edition)"
        Write-Host "  Fincas (max): $($licenseContent.maxFarms)"
        Write-Host "  Animales (max): $($licenseContent.maxAnimals)"
        Write-Host "  Vencimiento: $($licenseContent.expiresAt)"
        Write-Host ""
        Write-Host "YA PUEDES INICIAR HACIENDA SINAI!" -ForegroundColor Green
    } else {
        Write-Host "ERROR: No se genero el archivo de licencia" -ForegroundColor Red
        exit 1
    }
}
catch {
    Write-Host "ERROR:" -ForegroundColor Red
    Write-Host "   $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Asegurate de estar en el directorio raiz del proyecto" -ForegroundColor Yellow
    exit 1
}
