# Guide Prisca – installer XAMPP et créer la base NetPress

## 1. Installer XAMPP
1. Télécharge XAMPP sur apachefriends.org (version avec PHP 8.x) et installe-le dans `C:\xampp`.
2. Ouvre **XAMPP Control Panel** et clique sur **Start** à côté de **MySQL** (et d'**Apache** pour phpMyAdmin).
3. Le nom MySQL doit passer au vert. Si le port 3306 est pris, change-le dans **Config > my.ini** et dans la chaîne de connexion.

## 2. Créer la base et l'utilisateur
1. Ouvre `http://localhost/phpmyadmin`.
2. Onglet **SQL**, colle et exécute (remplace le mot de passe) :

```sql
CREATE DATABASE netpress CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER 'netpress_user'@'localhost' IDENTIFIED BY 'CHOISIS_UN_MOT_DE_PASSE';
GRANT ALL PRIVILEGES ON netpress.* TO 'netpress_user'@'localhost';
FLUSH PRIVILEGES;
```

## 3. Chaîne de connexion
Dans `01-Backend/NetPress.API/appsettings.Development.json` (ce fichier ne doit contenir aucun vrai mot de passe dans Git : chacun garde le sien en local, ou utilise les secrets utilisateur) :

```json
{
  "ConnectionStrings": {
    "NetPress": "Server=localhost;Port=3306;Database=netpress;User=netpress_user;Password=CHOISIS_UN_MOT_DE_PASSE;"
  }
}
```

## 4. Migrations (après le DbContext, étape 10)
Dans le dossier de la solution :

```powershell
dotnet ef migrations add Initial --project 01-Backend/NetPress.Infrastructure --startup-project 01-Backend/NetPress.API
dotnet ef database update --project 01-Backend/NetPress.Infrastructure --startup-project 01-Backend/NetPress.API
```

Chaque membre exécute `dotnet ef database update` après un `git pull` qui contient une nouvelle migration.
