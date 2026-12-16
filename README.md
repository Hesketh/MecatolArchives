# Mecatol Archives

Mecatol Archives is a REST API and website for tracking play history of the Board Game Twilight Imperium IV.

A live version is available at https://ti.hesketh.dev/

## Features
- Track game results and statistics
- Manage teams and player data
- API integration for external applications

## Setup
The API needs to know which database to use. The database is created and kept up to date when the API starts.

| Setting | Environment variable | Value |
| --- | --- | --- |
| `DatabaseMode` | `DatabaseMode` | `sqlite`, `mssql` or `memory` (nothing is kept after a restart) |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | The connection string, not needed for `memory` |

Faction icons are kept in the database. Admins can add or replace them by editing a faction under Data > Factions, so new content for the game does not need an update to the site. A new database starts without any icons.

Logging in uses Microsoft Entra ID. See [docs/authentication.md](docs/authentication.md) for how to set up the app registrations, run the site locally and configure other environments.
