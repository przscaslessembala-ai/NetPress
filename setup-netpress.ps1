# ============================================================
# NetPress - création de la solution et des projets
# À lancer UNE SEULE FOIS, par Prisca, à la racine du dépôt cloné
# (le dossier qui contient le README.md), sur la branche
# feature/prisca-donnees.
#
# Prérequis : SDK .NET 10 installé (dotnet --version affiche 10.x)
# ============================================================
$ErrorActionPreference = "Stop"
$fw = "net10.0"

if (-not (Test-Path "README.md")) {
    Write-Error "Lance ce script à la racine du dépôt NetPress (là où se trouve README.md)."
}

# 1) Solution au format classique .sln (le SDK .NET 10 crée .slnx par défaut)
dotnet new sln -n NetPress --format sln

function New-NetPressProject($template, $name, $folder, $extra = @()) {
    $path = "$folder/$name"
    dotnet new $template -n $name -o $path -f $fw @extra
    dotnet sln NetPress.sln add "$path/$name.csproj" --solution-folder $folder
    Remove-Item "$path/Class1.cs" -ErrorAction SilentlyContinue
    Remove-Item "$path/UnitTest1.cs" -ErrorAction SilentlyContinue
}

# 2) Les projets
New-NetPressProject "classlib" "NetPress.Domain"         "01-Backend"
New-NetPressProject "classlib" "NetPress.Application"    "01-Backend"
New-NetPressProject "classlib" "NetPress.Infrastructure" "01-Backend"
New-NetPressProject "webapi"   "NetPress.API"            "01-Backend" @("--use-controllers")

New-NetPressProject "blazorwasm" "NetPress.Admin"    "02-Frontends"
New-NetPressProject "blazorwasm" "NetPress.Employee" "02-Frontends"
New-NetPressProject "blazorwasm" "NetPress.Customer" "02-Frontends"

New-NetPressProject "classlib" "NetPress.Shared" "03-Shared"
New-NetPressProject "xunit"    "NetPress.Tests"  "04-Tests"

# 3) Les références entre projets (règle d'or : les frontends ne voient jamais la base)
dotnet add 01-Backend/NetPress.Application    reference 01-Backend/NetPress.Domain 03-Shared/NetPress.Shared
dotnet add 01-Backend/NetPress.Infrastructure reference 01-Backend/NetPress.Application 01-Backend/NetPress.Domain
dotnet add 01-Backend/NetPress.API            reference 01-Backend/NetPress.Application 01-Backend/NetPress.Infrastructure 03-Shared/NetPress.Shared
dotnet add 02-Frontends/NetPress.Admin        reference 03-Shared/NetPress.Shared
dotnet add 02-Frontends/NetPress.Employee     reference 03-Shared/NetPress.Shared
dotnet add 02-Frontends/NetPress.Customer     reference 03-Shared/NetPress.Shared
dotnet add 04-Tests/NetPress.Tests            reference 01-Backend/NetPress.Domain 01-Backend/NetPress.Application

# 4) Les paquets MySQL (Pomelo 9 + EF Core 9, utilisables sur .NET 10)
dotnet add 01-Backend/NetPress.Infrastructure package Microsoft.EntityFrameworkCore --version 9.0.0
dotnet add 01-Backend/NetPress.Infrastructure package Pomelo.EntityFrameworkCore.MySql --version 9.0.0
dotnet add 01-Backend/NetPress.API            package Microsoft.EntityFrameworkCore.Design --version 9.0.0

# 5) L'outil de migrations, dans la même version qu'EF Core
dotnet tool uninstall --global dotnet-ef
dotnet tool install --global dotnet-ef --version 9.0.0

# 6) Vérification : tout doit compiler
dotnet build NetPress.sln

Write-Host ""
Write-Host "Terminé. Si la compilation affiche 0 erreur, fais le premier commit :" -ForegroundColor Green
Write-Host "  git add ."
Write-Host "  git commit -m `"Création de la solution NetPress`""
Write-Host "  git push"
