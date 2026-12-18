# ShopEase

Simple Full-Stack E-Commerce application built with .NET.

## Technologies utilisées

- .NET 10 / C#
- ASP.NET Core MVC
- Razor Views, HTML, CSS, Bootstrap
- Git & GitHub

## Fonctionnalités principales

- **Front-Office** (clients) : consultation des produits par catégorie, panier, passage de commande
- **Back-Office** (administrateur) : gestion des produits, des catégories et des commandes
- Gestion des produits
- Gestion des catégories
- Gestion du panier
- Gestion des commandes

## Structure du projet

```
ShopEase/
├── ShopEase.slnx              # Solution
└── src/
    └── ShopEase.Web/          # Application ASP.NET Core MVC
        ├── Controllers/       # Front-Office (clients)
        ├── Models/
        ├── Views/
        ├── Areas/Admin/       # Back-Office (administrateur)
        └── wwwroot/           # Fichiers statiques (CSS, JS, images)
```

## Compte administrateur (Back-Office)

Identifiants de démonstration pour accéder au Back-Office :

| Champ | Valeur |
|---|---|
| URL | `/Admin` (par exemple `https://localhost:xxxx/Admin`) |
| Email | `admin@shopease.com` |
| Mot de passe | `Admin@123` |

Le mot de passe n'est pas écrit dans le code. Au démarrage, l'application crée automatiquement
le rôle `Admin` et ce compte à partir des variables d'environnement `AdminAccount`. Il faut donc
les définir **dans le même terminal, avant** `dotnet run` (après `dotnet ef database update`) :

**Windows (PowerShell)**

```powershell
$env:AdminAccount__Email = "admin@shopease.com"
$env:AdminAccount__Password = "Admin@123"
$env:AdminAccount__FullName = "Administrateur ShopEase"
dotnet run --project src/ShopEase.Web
```

**Linux / macOS (bash)**

```bash
export AdminAccount__Email="admin@shopease.com"
export AdminAccount__Password="Admin@123"
export AdminAccount__FullName="Administrateur ShopEase"
dotnet run --project src/ShopEase.Web
```

Le compte n'est créé qu'une seule fois : les lancements suivants ne le dupliquent pas.

export AdminAccount__Email="admin@shopease.com"
export AdminAccount__Password="Admin@123"
export AdminAccount__FullName="Administrateur ShopEase"
dotnet run --project src/ShopEase.Web

Le compte n'est créé qu'une seule fois : les lancements suivants ne le dupliquent pas et ne modifient jamais son mot de passe. Ces identifiants sont réservés à la démonstration du projet.
