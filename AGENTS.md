# For agents that change this repository

Read this before you change anything. boomer owns it and decides what it does. It holds two things with a version number and a changelog each:

- the mod for RimWorld (`About/`, `Source/`, `1.7/`, [CHANGELOG.md](CHANGELOG.md))
- the plugin for Sanctum (`manifest.json`, `Plugin/`, [Plugin/CHANGELOG.md](Plugin/CHANGELOG.md)). How plugins work is in `extensions/README.md` of Sanctum's repository.

## Never without boomer's yes

- **Give a version a MAJOR number**, or move either of them to 1.0.0.
- **Connect to anything but `127.0.0.1`.** The mod only sends after a click, apart from the ideoligions that someone exported.
- **Ask for another permission.** An update of the plugin that does turns it off until it's approved again. What it works without goes into `optionalPermissions`, which doesn't.

## Rules

- People update the mod and the plugin on different days, so each keeps working with the one before of the other. What the two keep in Sanctum is listed at the top of `Plugin/page.js`.
- Cards and lorebooks belong to the person: an update from the game never writes over what they changed in Sanctum.
- Every prompt can be edited, macros in it too. Never check what is in a text box, only its syntax.
- Nothing sexual for anyone who is under 18 or of no known age: not on the card, in a lorebook or in a prompt for pictures.
- Names from the game and its mods are untrusted text. They never become HTML, a macro or a template.
- In the plugin, never import anything from Sanctum but `/ext-ui.js` and `/ext-ui.css`. The other `/ext-` files are only for the plugins that come with Sanctum.
- When a change needs a newer Sanctum, raise `needs` in `manifest.json`, and push it after that version of Sanctum is out.
- Sanctum shows the first line of each commit to the person who updates the plugin. Write it for them.

## Before you push

1. Run `dotnet test Source/SanctumBridge.Tests`, and build the mod when its code changed: `1.7/Core/Assemblies` is in the repository.
2. Open the plugin's page on a desktop and a phone screen.
3. Add a line under **Unreleased** in the right changelog. Fetch first, so you don't write over someone else's lines. A line about something that stops working starts with **Breaking:** and says what to do. Leave the version number to boomer.
