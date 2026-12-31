# [BL] Sanctum Bridge

Sends your RimWorld pawns to Sanctum as character cards, with a lorebook of what happened to them, so you can chat and roleplay with the people from your save. This repository holds both halves: a mod for RimWorld 1.7, and a plugin for Sanctum. Sanctum itself doesn't include either.

Open a pawn's **Bio** tab and click the card button at the top right, next to Banish. Sanctum gets a portrait of the pawn as the game draws it, on a clear background, and these fields:

| What | Field |
| --- | --- |
| Name, nickname, first and last name, age, sex, pronouns, race, appearance | Sanctum's own fields |
| Birthday, chronological age (when it isn't the same as the age) | `born`, `chronological_age` |
| Title given by you, what they are in another faction, prisoner or slave | `colony_title`, `kind`, `status` |
| Faction, other factions, royal titles, quests | `faction`, `other_factions`, `royal_titles`, `quests` |
| Ideoligion | `ideoligion`, `ideoligion_role`, `ideoligion_certainty` |
| Health: scars, missing parts, implants, and conditions that don't heal by themselves, such as a bad back. Nothing that passes, such as a flu, a fresh wound, an addiction or a pregnancy | `health` |
| The same for private parts, and what is about sex or being able to have children, such as a vasectomy. Only for people who are 18 or older, both biologically and chronologically | `lovin_intimate_health` |
| Backstories, traits | `childhood`, `adulthood`, `traits` |
| The Social tab: who they know, how they are related, and what the two think of each other | `relationships` |
| Skills, passions, work they can't do | `medicine_skill` and so on, `passions`, `incapable_of` |
| Abilities, favorite color, unwavering loyalty | `abilities`, `favorite_color`, `unwaveringly_loyal` |
| Xenotype (nothing for baseliners), genes (without those that only set a color or build, which the appearance has), each with all the game says about it | `xenotype`, `genes` |
| Genes that are about sex, such as `High libido`. Only for people who are 18 or older, both biologically and chronologically | `lovin_intimate_genes` |
| `RimWorld`, the xenotype (`Human` for baseliners) and the gender | Tags |
| From the Records tab of the info card: time as a colonist, as a prisoner, drafted and as a child in the community | `records_time` |
| Kills (humanlikes, animals, entities, mechanoids), headshots and people captured | `records_misc` |
| With [RCP] Lovin': the lines of a pawn's Lovin' tab. Only for people who are 18 or older, both biologically and chronologically | `lovin_lovers` and so on |

Use any of them in Sanctum with a macro, such as `{{char::medicine_skill}}`.

Every field follows the same rules:

- Each fact is in one field only. **Description** and **personality** stay empty, for you to write or to draft in Sanctum.
- A field is text, or a number when it is only a number, such as a skill level.
- Several names are on one line, with commas: `Violent, Hauling`.
- Things that each have something to say get a line each, with a colon after the name: `Kind: Vera is an exceptionally kind person.`
- A gene has its whole description and its effects on one line: `Deathless: Carriers of this gene never die of old age. Effects: ...`. What it costs to make isn't in it. The card of someone under 18 leaves out genes that are about love.
- Everything starts with a capital letter: `Medicine: Burning passion`.
- Records and Lovin' lines with a zero are left out.
- Relationships are a table in Markdown, with the same people and in the same order as in the game:

  ```
  | Name | Relationship | {{char}}'s opinion of them | Their opinion of {{char}} | Status |
  | - | - | - | - | - |
  | Ann 'Red' Lee | Wife | +72 | +64 |  |
  | Bo 'Bo' Stone | Brother | -12 | +5 | Dead |
  ```

  **Status** is what the game says at the end of a row, such as `Dead` or `Hostile, The Red Fangs`. The column is left out when it has nothing for anyone. On a persona, the table says `{{user}}`. Animals have no opinions. When either of the two is under 18, in the game or on their card, the table doesn't say that they are lovers, spouses or exes, and an edited table that would say so is written anew.

### What the model sees

By itself, a chat in Sanctum only gives the model the description, personality and scenario. So the card brings a context template of its own, which lists its fields for the model once. A field that you use in one of those three texts isn't listed again, and a field that you add is listed too. In chats, Records, Lovin', intimate health and intimate genes fields are left out until you put their macros in one of the texts.

You find the template in the card's editor, under **System overrides**, with a preview of the result. Change it as you like, or clear it to send only what you write.

- In a group chat, the template of whoever speaks also lists the other pawns, and your persona if it is a copy of a pawn.
- When a character that isn't a pawn speaks, Sanctum uses that one's template, so the model only gets the texts you wrote for the pawns. The same goes for all chats when Sanctum is set to ignore the templates of cards. Put what matters in the description then, with macros such as `{{char::traits}}`.
- In a field that the template lists, only `{{char}}` and `{{user}}` work. Other macros work in the three texts.
- A field titled `mood` isn't listed, because Sanctum's Emotions plugin makes one in chats. Use `{{char::mood}}` for it.
- Drafting in Sanctum has its own list of what to send, with every field on it. Untick the Records, Lovin' and intimate fields there if the draft shouldn't have them.

### The log

What the **Log** tab says about a pawn becomes a lorebook in Sanctum, linked to the pawn's card. Each interaction is an entry, and so is each battle, with the pawn's part in it.

- The order of an entry is the tick it happened on, and Sanctum sorts the entries of all books in a chat together. When the character and your persona are from the same save, their logs become one story, from the oldest event to the newest. An interaction between them is told once, and a battle from each side.
- The last events are always in the chat: up to 12, or fewer when they are long. Small talk, animals and hunts don't count for that. Older events come up when one of the last 4 messages has the name of someone else who was part of them. Of the small talk, only the last 10 can. The entries before that are switched off, or there would be room for nothing else.
- Those older events use up to 10% of the context, and the newest go first. That is the book's own budget, so you can change it in Sanctum.
- The first entry says what day it is in the game.

The game itself only remembers the last 150 interactions of the whole colony, and about 20 battles. The mod remembers up to 1000 events for each colonist, slave and prisoner, and 200 more of small talk and the like, in your save. When that is full, the oldest go, but what you sent before is still in Sanctum, up to 1500 events for each pawn. It starts when you first load a save with the mod, with what the game still knows by then.

Entries that you edit or delete in Sanctum stay that way. When you go back to an earlier save, the next update takes out what now never happened, except for entries you edited. When an event is in the logs of two people who talk to each other, the entry you edited is the one that is told, from the next update on. If you delete the whole lorebook, it isn't made again until you choose **Start a new log** on the plugin's page, which has that button after the next update.

All of this goes along for people of any age, also what mods add to the log. The one exception is romance and sex: romance attempts, proposals and breakups, everything from [RCP] Lovin', and what is about it going by its words, such as a hookup from another mod or an insult about someone's lovers. For the game's other languages, the mod knows the words that the game itself uses for these.

- It only goes along when everyone in it was 18 or older at the time, and still is, both biologically and chronologically. The rest of a child's log is complete, but for one thing: when a mod gives people private parts, a fight doesn't say that a child was hit there.
- When someone in it is under 18 in the game or on one of their cards, the next update takes it out of the lorebook, edited or not. That includes a card made with **Duplicate**, for as long as it uses the same lorebook. An age that isn't written as a number counts as under 18 here.
- What is about sex is never in every chat. It only comes up in a chat of two whose cards both say 18 or older. So it stays out of group chats, and of chats where your persona has no age. Around the text of such an entry is the condition that sees to this.

Don't want any of this? Turn off **Send what happens to people too** in the mod's settings. Then the mod remembers and sends nothing new.

### Ideoligions

Open the **Ideoligions** tab in the game, choose one, and click **Export** left of **Save**. Sanctum gets a lorebook with one short line per entry, without descriptions:

- its name
- each precept and the option chosen, such as "Cannibalism: Abhorrent"
- roles and specialists
- relics
- noble and despised weapons
- desired apparel
- preferred xenotypes
- venerated animals

Who has a role has it in the field `ideoligion_role` on their own card.

- Every entry is constant, and doesn't count for the book's budget. So all of it is in every chat with someone who has the book, and takes its part of the context. Switch off what you don't need, and it stays off.
- The book is linked to the cards and personas of everyone who believes in it, now and when you send them later. A convert gets the other book with their next update, if you exported that one. If you take a book off a card, it doesn't come back.
- From then on it stays in sync by itself: at once when a fluid ideoligion is reformed, and otherwise when you load a game and once a day. New precepts are added in their place, and those that are gone are taken out. Nothing is said when Sanctum is off, and the next time makes up for it.
- An entry that you edited keeps your text. When the ideoligion drops that precept, the entry is switched off, and it is back on when the precept returns. An entry that you deleted stays away, until the precept was dropped and is taken up again.
- Precepts about sex or nudity only come up in a chat of two whose cards both say 18 or older, with the same condition as in the log.
- What someone believes comes before what happened: the order of these entries is lower than that of a log.

The plugin's page lists them under **Ideoligions**. **Unlink** there stops the sync and leaves the book. If you delete the book, **Export** makes a new one.

### Prompts for pictures

Every pawn you send gets a prompt for Stable Diffusion, in Danbooru tags with commas, from A to Z. It is a macro of their own, named after the card's file: `vera-279342.png` gives `{{vera_279342}}`. So two pawns called Vera never share one, and it stays the same when the pawn's name changes. In Sanctum, type `{{` in the prompt of **Illustrate** or **Studio**, or in the style of Illustrate's pictures in chats, and choose someone by name. The tags go in when the picture is made, so the gallery shows the real prompt. The plugin's page shows everyone's macro and prompt, with buttons to copy them. The prompt is made anew with every update.

**Edit** a prompt on the plugin's page to add clothes or anything else. Then it says **Edited**, the macro gives your text, and updates from the game leave it alone. **Use the game's** brings the game's prompt back, and has an Undo.

- `1boy`, `1girl` or `1other`, by gender.
- The colors of hair and skin, and eyes, ears, horns, tail, nose, fur, wings and the like from genes. A tail that was cut off isn't in it. Genes of other mods count when they show, going by their names: `Fox tail` gives `fox tail`. A hair gene that says green, moss or olive gives `green hair`, also where the color itself is closer to blonde.
- The kind of hair and beard as far as its name says it (`Ponytails`, `Mohawk`), its length, and tattoos.
- Scars, lost eyes and limbs, and implants.
- The build, and from 40 on that someone is `mature` or `old`, unless a gene keeps them from aging.
- With [RCP] Lovin', the size of the breasts.

There are no clothes in it, and nothing about genitals or being nude. All tags are from the list of the Anima model, apart from the two below.

For anyone under 18, biologically or chronologically, in the game or on their card, and for anyone whose age isn't known, the game's prompt has only the head, the tail and the color of the skin. Build, breasts, limbs, scars and tattoos below the neck are left out, and it has `fully clothed` and `safe`. You can edit it like any other. If you edited one before the game or the card said that someone is under 18, the next update replaces it with the game's.

The macros need a Sanctum from 28 December 2026 or later. An older one has the prompts on the plugin's page only.

### Updating a card

Send the same pawn again to update its card, portrait and log. Anything you changed or deleted in Sanctum stays that way, and the game tells you what it left alone. When a pawn no longer has something, such as a title, that field comes off the card. If you gave the field another title, or a macro on the card uses it, it stays and is empty.

**Tags.** The tags you add stay. When a pawn's xenotype or gender changes, only that tag does. A tag from the game that you delete or rewrite doesn't come back.

**Personas.** A persona that you make from a pawn's card with **Copy to persona** is updated along with it, and keeps being updated when you delete the character. You find it in the pawn's ⋯ on the plugin's page, and in the card editor. It works the other way around too, with **Copy to character**. A card made with **Duplicate** is yours alone, and the game leaves it as it is. Only when nothing else is left of a pawn, the game asks if you want to go on with that one. Before the first update, only the name tells the two apart. So when you make both a persona and a duplicate in the card editor right after sending someone, leave the persona its name until you have updated it once.

**Exported cards.** Sanctum puts the log in the file when you export a card. If you delete the card and import that file later on, the next update links it to the log in Sanctum's library again. Entries that you edited in the card stay, and what you deleted or switched off in there is gone or off in the library too. The game knows such a card by its name and the log in it.

**Pictures.** The card gets a new portrait on every update. If you gave the card a picture of your own, that one stays, and the portrait goes in an image set named **RimWorld** on the card. You can switch to it in a chat with Sanctum's Alternate images plugin. If you take that set off the card, it doesn't come back. The plugin's page shows a small copy of the last portrait from the game beside each name, whatever picture the card has.

Cards from earlier versions change to this format when you update them. The old description, personality and doubled fields go, unless you edited them or your own texts use them. If such a card has a context template of your own, its old description and personality stay, because only they tell the model about the pawn. Clear that template and update again to change to the new one.

The Lovin', intimate health and intimate genes fields come off the card, edited or not, when someone is under 18 in the game or on the card, or when you wrote an age that isn't a number.

## Setup

1. In Sanctum 0.17.0 or newer, open **Plugins**, paste `https://github.com/boomersama/sanctum-rimworld-bridge`, choose **Install from git** and turn on **RimWorld**.
2. Get the mod: choose **Code > Download ZIP** on this page and put the `sanctum-rimworld-bridge-main` folder from it in RimWorld's `Mods` folder, or clone this repository there. `About` has to be directly inside that folder. To update the mod, replace the folder, or use `git pull`. The plugin has its own **Update** button in Sanctum.
3. In RimWorld, turn on **[BL] Sanctum Bridge** and [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077). If Sanctum doesn't use its usual port (3033), change it in **Options > Mod settings > [BL] Sanctum Bridge**. **Test connection** there tells you if everything is in place.

Sanctum and RimWorld have to run on the same computer.

The plugin has its own page in Sanctum's menu, **RimWorld**. It lists who you sent, with the latest from their log. Filter them by name, colony or log, sort them by when they were last sent, by name or by the length of their log, and pick a colony, or only characters or personas. It says who is a character, a persona or both, also right after you copied one in the card editor. Choose **Copy to persona** in someone's ⋯, with a right-click or by holding their row, to make them a persona as well. For that, tick the box under **Optional permissions** in the ⋯ of the page first. Choose **Unlink** there to get a new card and a new log the next time you send them. Sanctum asks first, and you can undo it for 8 seconds.

Coming from version 0.7 of the mod? The plugin has a new id, `rimworld`, so Sanctum can't update the old one, **RimWorld Bridge**. Update the mod, install the plugin again as in step 1, and leave the old one on for now. Then press **Test connection** in the mod settings, or send someone: that takes the links to your cards along. After that, remove the old plugin under **Plugins**. From older versions of the mod, your cards and lorebooks stay but the links don't: the next time you send someone, they get a new card.

If **Characters** is already open in Sanctum, reload it to see new and updated cards. Also reload a card that's open in the editor before you save it. Otherwise the editor puts the old values back, until the next update from the game.

## Privacy and security

- The mod only talks to `127.0.0.1`, uses no proxy and follows no redirects. It sends something only when you click a button, and to test the connection when you press **Test connection**. The one exception is an ideoligion that you exported, which it keeps in sync. For that it asks Sanctum which ones it has when you load a game, once a day in the game and after a reform.
- The mod uses the same local address as Sanctum's own pages, which Sanctum opens to programs on your computer. There is no extra way in, and nothing changes for other devices and websites.
- Turn the plugin off, and the mod sends nothing.
- The plugin asks for a place in Sanctum's menu (`nav.page`), and for making new cards (`cards.save`), which is optional and only for **Copy to persona**. It keeps a list of who was sent (name, colony, time, cards, lorebook and the titles of their last 5 log entries) and hashes of what was sent for each part of their card, to tell your edits from the game's. For an exported ideoligion it has the name, the lorebook, how many precepts there are, and when it was last sent.
- The card itself has the number of its last update, the id of its lorebook, and a random id that it shares with a persona made from it. An entry in a lorebook that is for adults only has a hash for each person in it. A card that you export brings its lorebook along, as Sanctum does with every linked lorebook. Take the lorebook off the card first if the log is not for others.
- Text from the game can't run as a macro or a template in Sanctum: curly braces are left out. The `{{char}}` in the relationships comes from the mod. The card's context template, and the condition around what is about sex, are always the same and have nothing from the game in them.
- A pawn, and each event in a log, is recognized by a hash. World seeds and save names are not sent. The colony's name and the in-game date are.

## Performance

Every 250 ticks (about 4 seconds at normal speed) the mod looks for new lines in the game's log, and turns only those into text. It changes nothing about the log or anything else in the game. The logs are packed in the save. While a Bio tab or the Ideoligions tab is open, there is one more button. An ideoligion that you exported is read once a day. Reading a pawn and taking its portrait happens once, on the click, and packing and sending it happens in the background.

## Building

Needs the .NET 10 SDK. The game's signatures come from NuGet, so you can build without the game:

```sh
dotnet build -c Release Source/SanctumBridge
```

The result goes to `1.7/Core/Assemblies`. These test everything that doesn't need the game:

```sh
dotnet test Source/SanctumBridge.Tests
```

You can take the mod out of a save. The game then says once that it doesn't know `SanctumBridge.PawnLogs`, and drops what the mod remembered.

`manifest.json` and `Plugin/` are the plugin for Sanctum. The rest is the mod. Each has its own version number and changelog: [the mod](CHANGELOG.md) and [the plugin](Plugin/CHANGELOG.md).
