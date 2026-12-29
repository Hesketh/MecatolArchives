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

Public objectives have a name, a description and the points that they are worth, and are set by admins under Data > Public Objectives. Each can belong to an expansion, and those that do not are from the base game. Secret objectives are set in the same way under Data > Secret Objectives, but have no points, as they are always worth 1. They also have the phase in which they can be scored, and can be succeeded by another secret objective, such as the Omega version from a codex. The companion of a game does not offer an objective when a later version of it comes with the expansions of the game.

Agendas are set by admins under Data > Agendas. Each is a law or a directive, and has what is voted for, such as for or against, a player or a kind of planet. Those voted for or against have an effect for each, and any can have a description as well. They can belong to an expansion like objectives do, and can be removed by any number of expansions, as Prophecy of Kings does to some from the base game. The companion of a game offers those that are left with its expansions.

An agenda can also change points, by up to 3 at a time. Each change has when it happens, whose points it is for and how many, which can be negative:

- **For** and **Against** are for those voted for or against, and change the points of everybody who voted for, or of whoever has the most or fewest points.
- **Gained**, **Lost** and **Repealed** are for those that elect something, and change the points of the owner: the player that is elected, or whoever controls the planet that is. An owner gains a law when it is voted for or taken from somebody else, who then loses it. Only laws can be lost or repealed.

For example, Mutiny has +1 for those who voted for when the outcome is For, and -1 for them when it is Against. Shard of the Throne has +1 when it is gained and -1 when it is lost, and Political Censure also has -1 when it is repealed. A new database has no agendas, so these are entered along with them.

Faction icons are kept in the database. Admins can add or replace them by editing a faction under Data > Factions, so new content for the game does not need an update to the site. A new database starts without any icons.

The reference cards that Thunder's Edge added for every faction are kept in the same way, as one PNG, WebP or JPEG image of up to 5 MB for each faction. The list under Data > Factions has a button to open the card of each faction that has one. None come with the site. On the page of a draft, the card is shown while the mouse is over the name of a faction, and clicking the name opens it in a dialog, with the link of the faction below it. The companion opens cards in the same way. The name of a faction without a card leads straight to its link.

Map strings, as made by [the TI4 map generator](https://keeganw.github.io/ti4/) or Tabletop Simulator, are drawn on the page of a game. Hovering over a tile, or tapping it on a phone, shows it larger. The pictures of the tiles are also kept in the database and none come with the site. Admins add them under Data > Tiles, as PNG or WebP images of up to 1 MB, at least 364 pixels wide and 1.05 to 1.17 times as wide as they are high, named after their tile number.

For drafting, admins can record what is on each tile under Data > Tiles: whether it is a home system, its anomalies and wormholes, and for each planet or space station its resources, influence, traits, technology specialties and whether it is legendary. A tile needs an image before this can be recorded, and deleting the tile deletes it.

Hyperlanes, including homebrew ones, have the sides that they join recorded there instead, by choosing them in pairs on the picture of the tile. Those of the game, 83A to 91B, are filled in when they are added. This is used to work out which systems are adjacent.

Maps can be designed under Maps, for 3 to 8 players, by choosing expansions and dragging tiles into place. Home systems can be shown and placed in the home positions, or in any other for factions that nobody plays, such as for the Minor Factions galactic event. A tile numbered 9000 that is marked as a home system can stand for any of those, and be placed more than once. Hidden expansions are not offered. Anyone can design one, and admins can save them with a name, description and tags. Tags can be anything, and those already on other maps are suggested before adding a new one. The expansions that a saved map needs are worked out from its tiles. Only tiles with images are offered. A map string can also be imported, which replaces the tiles on the map. The number of players is worked out from where its home systems are, and any expansions that its tiles need are chosen. A map does not have to follow the standard layout for its players: if it has a home for each of them, but in other places, or Mecatol Rex is not in the centre, then the designer and drafts take the layout from the map. The Mecatol Rex of Thunder's Edge, tile 112, can be used in place of tile 18. Choosing another number of players goes back to a standard layout. Hyperlanes, including homebrew ones, can also be shown, placed in any open position and turned, and are kept as they were turned when the map is saved. The slices follow what they join, and Randomise fills in around them. Saved maps can be filtered by player count, and by the expansions and tags that they do or do not have.

Randomise fills the map using the tiles that have been recorded under Data > Tiles. It does not put anomalies next to each other unless there is no other way, and avoids the same for wormholes of one kind and a wormhole with no other of its kind. It then makes the slices of the players as even as it can. A slice is what is within two moves of a home, with systems as close to several homes shared, as in [the TI4 map generator](https://github.com/KeeganW/ti4). Its resources and influence count each planet for the higher of the two, as in [Milty Draft](https://milty.shenanigans.be/), and are compared along with planets, anomalies, technology specialties and legendary planets.

Admins can set up a draft under Drafts, by choosing 3 to 8 players, the expansions in use, which of their factions can be picked, the settings of the game and the map. The settings are the point goal, rules version, variants, house rules and galactic events, which are shown on the page of the draft, along with what the galactic events do, and used for the game that is started from it. The map is either a saved one for that many players, or a [Milty draft](https://milty.shenanigans.be/), for which two more slices than there are players are generated. The page of a draft warns of anomalies, and wormholes of one kind, that end up adjacent. A Milty draft is not offered when the chosen expansions do not have enough tiles recorded under Data > Tiles, as each slice takes three blue and two red ones. For any number of players other than six, the map has the hyperlanes that Milty Draft uses.

Starting a draft puts the players in a random order and gives a link to share. Players do not log in: anybody with the link is asked who they are, and can choose a name and pick for them or only watch as a spectator. Their browser remembers the answer, which can be changed on the page. The order turns around after each round, and on their turn a player picks any one thing that they do not have yet: a slice (in a Milty draft), a position on the board, a faction or a place in the speaker order. When only one thing is left that they could pick, it is picked for them, without them having to open the page. Admins can undo the latest pick, as many times as needed, which also takes back any that were made for players since the last one that was a choice. Once everything has been picked, they can start the game, which adds it with its players, factions, expansions and map. Players are given their default colour, and the draft order of the game is the order that they first picked in. The speaker order and positions stay on the page of the draft, which then has buttons for the player page and TV display of the companion and for the page of the game. Admins also get one for the control page, to open on a tablet.

A game that was started from a draft is in progress until an admin finishes it by choosing who won, or abandons it. Only finished games count towards statistics. Until then, the companion of the game keeps track of its points, and its players cannot be edited other than for their colours. Finished and abandoned games can be reopened, which puts the points back to those of the companion. Games that are added by hand are finished from the start.

The companion follows a game as it is played. It has three pages, which admins can open from the page of the game or the list of games while it is in progress:

- **Control** changes anything about the game, and is made for a tablet on its side. Everything fits on the screen without scrolling, other than lists such as the history. Tabs switch between the current turn, objectives, laws, points, factions, the map and history. A button at the bottom shows the map on the TV display, until it is pressed again. Pressing a tile in the map tab magnifies it until it is pressed again, both there and on the TV display while that shows the map. While **Outline tiles** is on, pressing a tile gives it an outline in the chosen colour, out of those under Data > Colours, and the TV display shows these on its map too. Tiles of the same colour that are next to each other share one outline around all of them. Pressing a tile again with the same colour, or with Remove chosen, takes its outline away, and Clear all does so for every tile. Outlines are not kept when the website restarts. The factions tab opens the reference card of each faction, and shows those of any number of them on the TV display, or of all at once. Votes are entered with a numpad, and agendas, laws, secret objectives and planets are chosen by their first letter, so the keyboard is only needed for notes and for things that are not listed. Planets are those on the map of the game, or all that are recorded if there are none.
- **Player** is for everybody else, and is also opened from the page of the draft. It has a link and QR code to share. As with drafts, players do not log in: anybody with the link can say who they are. They can see everything about the game, including what all of the points of each player are for, such as agendas and whose Support for the Throne they have, what the secret objectives that they scored say, the map and the reference cards of all of the factions, and on their own turn pick a strategy card, take their actions and what follows from those, such as choosing the speaker, take the custodians token, and pass. They can take back the last thing that they did until something else happens. Scoring in the status phase and voting are done from the control page.
- **TV display** shows the game on a screen next to the table. While the link for players is being shared from the control page, its QR code covers the game here as well. While the map is chosen on the control page, it takes the place of the point track, objectives, laws and votes, next to the players and their points. Reference cards that are chosen there cover the whole screen instead, as large as fits. Only one of the two is shown, whichever was chosen last.

The games in progress are also listed at `/tv`, for anybody to open the TV display of one without being given a link. This is what the app for TVs uses, so they show the QR code for players as well while it is being shared. Anybody who is looking at the game there at that moment can use it, so the links can be replaced from the page of the game if somebody should not have.

The control page has a link of its own, so that it goes on working without staying logged in. Anybody with that link can change the game, so it is only shown to admins. The link for players only allows what the player whose turn it is can do, but not that it really is them, as they only choose their name. Admins can replace both links from the page of the game, or stop the page of the draft from leading to the companion. Everybody else only sees what has happened in the game on its page. Nothing but the objectives at the start of the game can be recorded until it is started from the control page, which should be done once the table has been set up. Rounds follow the rules:

- **Strategy phase:** players take strategy cards in the drafted speaker order in the first round, and then clockwise from the speaker. With three or four players, each takes two. While the law Checks and Balances is in play, whoever picks a card then gives it to another player that does not have enough of them yet, and only keeps it if there is nobody. The law is known by its name. Once they all have theirs, whoever controls the game can swap cards or give them to somebody else, such as for Imperial Arbiter, before starting the action phase. Cards that nobody has by then gain a trade good.
- **Action phase:** turns go in initiative order until everybody has passed, which players can only do once they have used their strategy cards. After an action, the companion shows which strategy card was popped, or which other action was taken, until the end of the turn is confirmed. When a strategy card is popped, every player is asked on their own page whether they are done with it, including whoever popped it, and the turn ends by itself once they all are. The control page shows who is done, can say so for somebody else, and can end the turn without waiting for the rest. Whoever uses Politics must choose the new speaker before that, and whoever uses Imperial first scores their points and confirms that its primary is complete. The Naalu Collective go first, unless they give that away before the first action.
- **Status phase:** players score the revealed public objectives and their secret ones in initiative order, followed by the other steps. Revealing a public objective in its step moves on to the next one, and those from drawing action cards to repairing units are confirmed together.
- **Agenda phase:** once the custodians token has been taken, players vote on two agendas, clockwise from the left of the speaker. Each is chosen from those under Data, or typed in if it is not there.

Public objectives are chosen from those under Data as they are revealed, out of the ones from the base game and the expansions of the game, including the ones at the start of the game. One worth 1 or 2 points can also be revealed at random. They are shown around a point track, with those worth 1 point above it and the rest below, along with who has scored each of them. Each player can score a public objective once, and the same goes for secret objectives. It is rare for more than one player to score the same secret objective, so those that others have scored are listed below the rest. Names are kept with the game, so objectives can still be changed or deleted.

A law stays in play once it has passed, unless it was voted against, along with who or what was elected. It can be repealed at any time, such as when its owner discards it or another agenda repeals it. A law can also be added without a vote, or have who or what was elected changed, such as when The Crown of Emphidia is taken by another player. An agenda that is typed in is only taken for a law if that is chosen.

When an agenda changes points, the companion shows who should gain or lose them before the outcome is confirmed, and the same goes for adding, changing or repealing a law. That can be corrected first. Everybody who is tied for the most or fewest points is chosen, and nobody can have fewer than 0. The app does not know who controls a planet, so that has to be chosen, and the laws have a button for when such a planet changes hands. The points are recorded together with the outcome or the law, so taking that back takes back both. The points tab lists these agendas as well, and moves the law along with its points. Agendas that are typed in, or that are decided by another one such as Covert Legislation, have their points recorded by hand.

The TV display has the point track, the objectives and the laws in play, and for each player their strategy cards, total points, how many secret objectives they have scored and their points for anything else. What the laws do is left out when there are more than four, and while a strategy card is being used. While one is, it says who popped it and how long that has taken, with the time of the card in the whole game beside it. The time of each player is below their points, and that of the whole game is at the top. Nothing can be changed from it, and it follows the game by itself. It fits any landscape screen, and is made for 1080p.

When a strategy card is used, the TV display plays its audio cue. Admins upload those under Data > Strategy Cards, as WAV, MP3, Ogg or M4A files of up to 2 MB, and a card without one is silent. They are kept in the database and none come with the site. Browsers can refuse to play sounds on a page that nobody has clicked on, so press the full screen button of the TV display once at the start of a game. The app for TVs does not need that from version 1.1.

The companion also times the game. Time counts for one of these at a time, along with the game as a whole:

- **A player**, while it is their turn to pick a strategy card, take an action or score objectives.
- **A strategy card**, from when it is used until the turn ends or another action is taken, instead of the player who used it. The primary of Imperial still counts for the player.
- **Checking the strategy cards**, once they have all been picked and until the action phase starts.
- **The status phase**, for the steps that everybody does together.
- **The agenda phase**, instead of the players that are voting.

Games can be paused, and nothing can be recorded until they are resumed. Taking something back gives its time to what was happening before it, and keeps any pauses since then. A finished game stops at the last thing that was recorded, and is paused if it is reopened. Games from before they could be started count from the first strategy card that was picked.

Points say what they were for, and can also be recorded outside of the status phase. Support for the Throne also says whose it is, and each player can only support one other player at a time. Whoever first reaches the point goal is suggested as the winner. If an agenda takes several players there at once, that is the first of them in speaker order, or in initiative order outside of the agenda phase. Units, planets, technologies, command tokens and the text of cards are not kept track of.

### App for TVs
`AndroidTv` is an app for Google TV and Android TV, such as a Chromecast with Google TV. It opens the list at `/tv`, where games are chosen with the arrows and middle button of a remote or gamepad, and back returns to the list. The pages come from the website, so the app rarely needs an update itself.

It needs the Android workload of .NET 11, and is not part of the solution, as the build server does not have that:

```
dotnet publish AndroidTv/AndroidTv.csproj
adb connect <address of the TV>:<port>
adb install -r AndroidTv/bin/Release/net11.0-android/publish/dev.hesketh.mecatolarchives.tv-Signed.apk
```

It shows https://ti.hesketh.dev/ unless built with another address, such as `-p:WebsiteUrl=http://192.168.1.10:8080/`. It is signed with the debug key of whoever builds it, and an update has to be signed with the same key as what is already installed. `ApplicationVersion` in the project should go up with each update.

### Factions and pictures
Each faction can be given the tile of its home system under Data > Factions. Where that tile is on the map of a game, the player of the faction is shown on it.

Admins can add pictures to a game from its page, as PNG, WebP or JPEG images of up to 10 MB. Only admins can see them. They are kept in the database.

Logging in uses Microsoft Entra ID. See [docs/authentication.md](docs/authentication.md) for how to set up the app registrations, run the site locally and configure other environments.

The technology and legendary planet icons are by [Polarstern](https://boardgamegeek.com/profile/Polarstern).
