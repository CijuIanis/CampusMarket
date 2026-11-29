# Campus Market

Platformă de anunțuri second-hand între studenții din cămin: manuale, calculatoare, mobilier de cămin etc. Produsele se rezervă în aplicație; plata și predarea se fac personal, în afara platformei.

Proiect pentru disciplina *Dezvoltarea Aplicațiilor Web utilizând ASP.NET Core MVC*.

## Echipa

| Membru | Rol | Componentă |
| --- | --- | --- |
| Ianis-Cristian Ciju (IC) | Developer 1 | Vânzător și administrare: roluri, cereri de vânzător, categorii, anunțuri, flux de aprobare, panou admin, seed |
| Maria Alexandra Tuta (MT) | Developer 2 | Cumpărător: listă și detalii anunțuri, review-uri și rating, căutare și filtre, coș și rezervări, favorite, asistent AI |

Board Trello: https://trello.com/b/a2aYakgK/campusmarket

## Tehnologii

- ASP.NET Core MVC 10, C#
- Entity Framework Core 10
- ASP.NET Core Identity
- SQL Server
- Razor views, Bootstrap
- Stocare locală pentru imagini (`wwwroot/uploads`)

## Rulare locală

1. Instalează .NET 10 SDK și SQL Server (sau LocalDB).
2. Clonează repo-ul:
   ```bash
   git clone <URL-repo>
   cd CampusMarket
   ```
3. Setează connection string-ul în user-secrets (nu în `appsettings.json`):
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\mssqllocaldb;Database=CampusMarket;Trusted_Connection=True;TrustServerCertificate=True"
   ```
4. Aplică migrările și pornește aplicația:
   ```bash
   dotnet ef database update
   dotnet run
   ```

## Structura branch-urilor

Vezi [CONTRIBUTING.md](CONTRIBUTING.md).
