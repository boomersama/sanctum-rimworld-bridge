# Changelog

What changed in the RimWorld mod Sanctum Bridge, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the version numbers follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html). Below 1.0.0, an update can still break something. Those lines start with **Breaking**.

The plugin for Sanctum has its own numbers and [its own changelog](Plugin/CHANGELOG.md).

## Unreleased

### Changed

- **Breaking:** Renamed from [BL] Sanctum Bridge to Sanctum Bridge, with the new package ID `boomer.SanctumBridge`. The game sees it as a new mod, so turn it on again in the mod list.
- **Breaking:** All of the mod's code has new names, so its settings go back to their defaults, and a save forgets what the mod remembered of its log. What is in Sanctum already stays. Loading such a save shows an error about the old names once.
- **Breaking:** Works together with Lovin' only from its version with the package ID `boomer.Lovin`. With an older one, cards have no Lovin' fields, and its log entries count as sexual only if their words say so.
- Marked as incompatible with this mod's own earlier versions, which had another package ID.

## 0.15.0 - 2026-12-30

### Changed

- Cards have fewer records: time as a colonist, as a prisoner, drafted and as a child in the community, kills of humanlikes, animals, entities and mechanoids, headshots and people captured. The rest comes off with the next update, unless you edited the field. The Lovin' records stay.

### Fixed

- The Lovin' lines of every slave are on the card, also of those who might rebel.

## 0.14.0 - 2026-12-29

### Changed

- Lorebooks of ideoligions are shorter: one line for each precept, role, relic and preference, without the descriptions.

## 0.13.0 - 2026-12-29

### Added

- **Export** in the Ideoligions tab sends an ideoligion to Sanctum as a lorebook, and keeps it up to date after that.
- Genes come with everything the game says about them. Genes about sex are in a field of their own, only for people who are 18 or older.

### Changed

- A picture prompt you edited in Sanctum stays as you wrote it.

## 0.12.0 - 2026-12-28

### Added

- Relationships on the card: the people of the Social tab, how they are related and what the two think of each other. Lovers, spouses and exes are left out when either is under 18.

## 0.11.0 - 2026-12-28

### Added

- A small copy of the portrait for the plugin's page.

## 0.10.1 - 2026-12-28

### Changed

- The macro of a pawn is named after the card's file, so two pawns with the same name never share one.

## 0.10.0 - 2026-12-28

### Added

- A prompt for pictures of each pawn, in Danbooru tags, with a macro for it in Illustrate and Studio. For anyone under 18, or of unknown age, it has only the head, the tail and the skin color, and always says fully clothed.

## 0.9.0 - 2026-12-27

### Added

- Lasting health conditions on the card, such as scars, missing parts and implants. Nothing that passes, such as a flu.

## 0.8.0 - 2026-12-26

### Changed

- The plugin is called RimWorld and has a new id once more. Leave the old plugin on until you press **Test connection** or send someone: that takes the links to your cards along.

## 0.7.0 - 2026-12-26

### Changed

- **Breaking:** The plugin has a new id. Remove the old plugin and install it again. Pawns you send after that get new cards.

## 0.6.0 - 2026-12-25

### Added

- Cards are tagged RimWorld, with the xenotype and the gender. Your own tags stay.

## 0.5.0 - 2026-12-25

### Added

- A pawn's log as a lorebook, with an entry for each interaction and battle in the order they happened. The mod keeps logs longer than the game does.
- Updates also reach personas made from a card, and cards that were exported and imported again.
- The portrait is refreshed with each update, and a picture of your own stays on the card.

## 0.4.0 - 2026-12-25

### Added

- Each card brings a context template that lists its fields for the model.

### Changed

- One format for all fields: each fact in one place, short titles, names on one line, and things with a description on a line each. An update brings older cards to it and keeps your edits.
- Description, personality, temperament and likes stay empty for you.
- A field that the game has nothing for any more comes off the card.

## 0.3.0 - 2026-12-24

### Added

- With [RCP] Lovin' installed, the lines of its tab, each as a field. Only for people who are 18 or older.

### Changed

- Records take the place of stats, without those that are zero. An update takes the old stats off a card, unless you edited or use them.

## 0.2.0 - 2026-12-23

### Changed

- **Breaking:** The mod works with a plugin in Sanctum, from this same repository, instead of code in Sanctum itself. Install the plugin and turn it on.
- What you edited or deleted in Sanctum stays that way when a pawn is sent again.

## 0.1.0 - 2026-12-23

### Added

- A card button on a pawn's Bio tab sends the pawn to Sanctum as a character card: portrait, bio, skills, traits, backstories, genes and stats.
- Sending the same pawn again updates the card and keeps what you changed in Sanctum.
