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

Factions and tiles can each be part of any number of expansions, set by admins under Data > Factions and Data > Tiles. Those with none are from the base game. When adding a game, the factions offered are those of the base game and of the expansions chosen for it. A faction with more than one expansion, such as the Council Keleres, is offered when any of them is chosen. A warning is shown if the map has tiles from expansions that are not chosen.

Galactic events each belong to one or more expansions, can have a description, and are set by admins under Data > Galactic Events. When adding a game, the events of any of the chosen expansions can be recorded as having been in play.

Faction icons are kept in the database. Admins can add or replace them by editing a faction under Data > Factions, so new content for the game does not need an update to the site. A new database starts without any icons.

Map strings, as made by [the TI4 map generator](https://keeganw.github.io/ti4/) or Tabletop Simulator, are drawn on the page of a game. The pictures of the tiles are also kept in the database and none come with the site. Admins add them under Data > Tiles, as PNG or WebP images of up to 1 MB, at least 364 pixels wide and 1.05 to 1.17 times as wide as they are high, named after their tile number.

For drafting, admins can record what is on each tile under Data > Tiles: whether it is a home system, its anomalies and wormholes, and for each planet or space station its resources, influence, traits, technology specialties and whether it is legendary. A tile needs an image before this can be recorded, and deleting the tile deletes it.

Maps can be designed under Maps, for 3 to 8 players, by choosing expansions and dragging tiles into place. Home systems can be shown and placed in the home positions. Every expansion with tiles can be chosen, including hidden ones. Anyone can design one, and admins can save them with a name and description. The expansions that a saved map needs are worked out from its tiles. Only tiles with images are offered. Saved maps can be filtered by player count, and by the expansions that they do or do not need.

Randomise fills the map using the tiles that have been recorded under Data > Tiles. It does not put anomalies next to each other unless there is no other way, and avoids the same for wormholes of one kind and a wormhole with no other of its kind. It then makes the slices of the players as even as it can. A slice is what is within two moves of a home, with systems as close to several homes shared, as in [the TI4 map generator](https://github.com/KeeganW/ti4). Its resources and influence count each planet for the higher of the two, as in [Milty Draft](https://milty.shenanigans.be/), and are compared along with planets, anomalies, technology specialties and legendary planets.

Each faction can be given the tile of its home system under Data > Factions. Where that tile is on the map of a game, the player of the faction is shown on it.

Admins can add pictures to a game from its page, as PNG, WebP or JPEG images of up to 10 MB. Only admins can see them. They are kept in the database.

Logging in uses Microsoft Entra ID. See [docs/authentication.md](docs/authentication.md) for how to set up the app registrations, run the site locally and configure other environments.
