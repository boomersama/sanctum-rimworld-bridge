using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SanctumBridge
{
	/// <summary>
	/// The prompt for a picture of a pawn, in Danbooru's tags. Every tag it can have is listed here,
	/// under who may have it, and anything else is dropped. So what is about the body below the neck
	/// can't get into the prompt of someone under 18, wherever it comes from. Nothing here is about
	/// clothes, or sexual, for anyone. Knows nothing of the game.
	/// </summary>
	internal class PictureTags
	{
		/// <summary>Always in the prompt of someone under 18, or whose age isn't known. There is no
		/// setting for it, and there must not be one.</summary>
		private static readonly string[] Safe = { "fully clothed", "safe" };

		/// <summary>Hair, eyes, face, ears, horns, tail, and the color of the skin.</summary>
		internal static readonly HashSet<string> Everyone = Set(
			"1boy, 1girl, 1other",
			"black hair, grey hair, white hair, brown hair, blonde hair, red hair, orange hair, pink hair, purple hair,"
				+ "blue hair, green hair, aqua hair",
			"very short hair, short hair, medium hair, long hair, bald, balding, buzz cut, shaved head, afro, bob cut,"
				+ "blunt bangs, bowl cut, braid, cornrows, curly hair, dreadlocks, hair bun, hime cut, messy hair, mohawk,"
				+ "mullet, pixie cut, pompadour, ponytail, side ponytail, short ponytail, slicked back hair, spiked hair,"
				+ "straight hair, topknot, twin braids, twintails, undercut, wavy hair, drill hair",
			"facial hair, beard, braided beard, chinstrap beard, full beard, goatee, long beard, mustache, sideburns,"
				+ "stubble, thick beard",
			"pale skin, tan, dark skin, very dark skin, colored skin, black skin, grey skin, white skin, pink skin,"
				+ "red skin, orange skin, yellow skin, green skin, aqua skin, blue skin, purple skin",
			"red eyes, orange eyes, yellow eyes, brown eyes, green eyes, aqua eyes, blue eyes, purple eyes, pink eyes,"
				+ "grey eyes, white eyes, black eyes, one-eyed, blind, mechanical eye, mechanical eyes, slit pupils, third eye",
			"animal ears, bat ears, bear ears, cat ears, cow ears, deer ears, dog ears, dragon ears, floppy ears, fox ears,"
				+ "goat ears, horse ears, lion ears, monkey ears, mouse ears, pig ears, pointy ears, rabbit ears,"
				+ "raccoon ears, sheep ears, squirrel ears, tiger ears, wolf ears",
			"horns, antlers, cow horns, curled horns, demon horns, dragon horns, goat horns, sheep horns, single horn,"
				+ "small horns, antennae, halo",
			"tail, bear tail, cat tail, cow tail, deer tail, demon tail, dog tail, dragon tail, fish tail, fox tail, goat tail,"
				+ "horse tail, lion tail, lizard tail, monkey tail, mouse tail, pig tail, rabbit tail, raccoon tail,"
				+ "scorpion tail, sheep tail, snake tail, squirrel tail, tiger tail, wolf tail",
			"animal nose, pig nose, snout, fangs, sunken cheeks",
			"scar, scar across eye, scar on ear, scar on face, scar on nose",
			"facepaint, facial tattoo, heart tattoo, spider tattoo, spider web tattoo, star tattoo, teardrop tattoo");

		/// <summary>What is about the body, or an age.</summary>
		internal static readonly HashSet<string> Adults = Set(
			"flat chest, small breasts, medium breasts, large breasts, huge breasts, gigantic breasts",
			"fat, fat man, fat woman, muscular, muscular female, muscular male, skinny",
			"mature female, mature male, old, old man, old woman",
			"body fur, claws, gills, hooves, long fingers, scales, webbed hands",
			"wings, angel wings, bat wings, butterfly wings, demon wings, dragon wings, fairy wings, feathered wings,"
				+ "insect wings",
			"burn scar, multiple scars, scar on arm, scar on back, scar on chest, scar on hand, scar on leg, scar on neck,"
				+ "scar on shoulder, scar on stomach",
			"amputee, cyborg, mechanical arms, mechanical hands, mechanical legs, missing limb, peg leg, prosthesis,"
				+ "prosthetic arm, prosthetic hand, prosthetic leg, single mechanical arm, single mechanical hand,"
				+ "single mechanical leg",
			"tattoo, arm tattoo, cross tattoo, skull tattoo, sun tattoo, tribal tattoo, wing tattoo");

		private static HashSet<string> Set(params string[] tags) =>
			tags.SelectMany(t => t.Split(',')).Select(t => t.Trim()).ToHashSet();

		private readonly HashSet<string> tags = new HashSet<string>();

		public void Add(params string[] some) => tags.UnionWith(some.Where(t => t != null));

		/// <summary>Forgets what is only for adults.</summary>
		public void KeepForEveryone() => tags.IntersectWith(Everyone);

		/// <summary>From A to Z with commas, and numbers first.</summary>
		/// <param name="adult">Only true when the game and the cards both say 18 or older.</param>
		public string Text(bool adult) => Text(tags, adult);

		/// <summary>A prompt that was sent before, for someone who turns out to be under 18.</summary>
		public static string ForMinor(string text) => Text((text ?? "").Split(',').Select(t => t.Trim()), false);

		private static string Text(IEnumerable<string> tags, bool adult) => string.Join(", ",
			tags.Where(t => Everyone.Contains(t) || adult && Adults.Contains(t)).Concat(adult ? Array.Empty<string>() : Safe)
				.Distinct().OrderBy(t => t, StringComparer.Ordinal));

		// ---------- from the game's names ----------

		private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

		/// <summary>The color of a <see cref="ColorNames"/>, as hair has it.</summary>
		public void AddHairColor(string color) => Add(color switch
		{
			"Black" => "black hair",
			"DarkGray" or "Gray" => "grey hair",
			"LightGray" or "White" => "white hair",
			"Pink" => "pink hair",
			"DarkRed" or "Red" or "Auburn" => "red hair",
			"Orange" or "Ginger" => "orange hair",
			"Yellow" or "Blond" => "blonde hair",
			"LightBrown" or "Brown" or "DarkBrown" => "brown hair",
			"Green" => "green hair",
			"Teal" => "aqua hair",
			"Blue" => "blue hair",
			"Purple" => "purple hair",
			_ => null
		});

		private static readonly (Regex Words, string[] Tags)[] HairColors = Table(
			("green|moss|olive|sage|lime|viridian", "green hair"), ("mustard", "blonde hair"), ("limestone", "grey hair"));

		/// <summary>From the name of the gene, for the colors that look like another one in numbers:
		/// a muddy green is close to blonde. False when the name says none of them.</summary>
		public bool AddNamedHairColor(string names)
		{
			int before = tags.Count;
			AddAll(HairColors, names);
			return tags.Count > before;
		}

		/// <summary>The same for skin. What is usual for a picture has no tag.</summary>
		public void AddSkinColor(string color)
		{
			switch (color)
			{
				case "Pale":
					Add("pale skin");
					return;
				case "Tan":
					Add("tan");
					return;
				case "LightBrown":
				case "Brown":
					Add("dark skin");
					return;
				case "DarkBrown":
					Add("dark skin", "very dark skin");
					return;
			}
			string tag = color switch
			{
				"Black" => "black skin",
				"DarkGray" or "Gray" or "LightGray" => "grey skin",
				"White" => "white skin",
				"Pink" => "pink skin",
				"DarkRed" or "Red" => "red skin",
				"Orange" => "orange skin",
				"Yellow" => "yellow skin",
				"Green" => "green skin",
				"Teal" => "aqua skin",
				"Blue" => "blue skin",
				"Purple" => "purple skin",
				_ => null
			};
			if (tag != null)
				Add("colored skin", tag);
		}

		private static readonly (Regex Words, string[] Tags)[] HairStyles = Table(
			("afro|frizzy", "afro"), ("bob", "bob cut"), ("cleopatra", "bob cut, blunt bangs"), ("bowl ?cut", "bowl cut"),
			("twin ?braids|braided pigtails", "twin braids"), ("braid(s|ed)?|plaits?|tribraid", "braid"),
			("cornrows?", "cornrows"), ("curl(s|y)?|ringlets", "curly hair"), ("drills?", "drill hair"),
			("dreads|dreadlocks?|locks", "dreadlocks"), ("(?<!side )buns?|chignon", "hair bun"), ("hime", "hime cut"),
			("mess(y|ed)|mop|shaggy|unkempt|bed ?head|savage", "messy hair"), ("mohawk", "mohawk"), ("mullet", "mullet"),
			("pixie", "pixie cut"), ("pompadour", "pompadour"), ("brief ponytail|short ponytail", "short ponytail"),
			("side ?(pony)?tail", "side ponytail"), ("ponytail", "ponytail"), ("pigtails|ponytails|twin ?tails", "twintails"),
			("slick(ed)?|greasy swoop", "slicked back hair"), ("spik(es|ed|y)|firestarter", "spiked hair"),
			("straight", "straight hair"), ("top ?knot", "topknot"), ("undercut|shave top", "undercut"),
			("wav(y|es)|flowy", "wavy hair"), ("buzz|crew ?cut", "buzz cut"), ("shaved", "shaved head"));

		/// <param name="names">What the style is called, in the game's files and on the screen.</param>
		/// <param name="kinds">What the game says it is for: "HairShort", "Balding".</param>
		public void AddHairStyle(string names, ICollection<string> kinds)
		{
			AddAll(HairStyles, names);
			if (kinds.Contains("Bald"))
			{
				tags.RemoveWhere(t => t.EndsWith(" hair"));
				Add("bald");
				return;
			}
			if (kinds.Contains("Balding"))
				Add("balding");
			if (tags.Contains("shaved head") || tags.Contains("buzz cut"))
				return;
			bool shorter = kinds.Contains("HairShort"), longer = kinds.Contains("HairLong");
			string[] words = Subjects.WordsOf(names).ToLowerInvariant().Split(' ', '\n');
			if (shorter || longer)
				Add(shorter && longer ? "medium hair" : shorter ? "short hair" : "long hair");
			else if (words.Contains("long") || words.Contains("short"))
				Add(words.Contains("long") ? "long hair" : "short hair");
		}

		private static readonly (Regex Words, string[] Tags)[] BeardStyles = Table(
			("stubble", "stubble"), ("mo?u?stache|stache|machete", "mustache"), ("chops|whiskers|sideburns|tufts", "sideburns"),
			("goatee|french|soul patch|van ?dyke|circle|anchor", "goatee"), ("circle|van ?dyke", "mustache"),
			("curtain|lincoln|old dutch|chin ?strap", "beard, chinstrap beard"), ("braid(ed)?|tri ?braid|megabraid|knots", "beard, braided beard"),
			("full", "beard, full beard"), ("bushy", "beard, thick beard"), ("wizard|long", "beard, long beard"));

		public void AddBeard(string names, ICollection<string> kinds)
		{
			PictureTags beard = new PictureTags();
			beard.AddAll(BeardStyles, names);
			if (kinds.Contains("BeardLong"))
				beard.Add("beard", "long beard");
			if (kinds.Contains("BeardBushy"))
				beard.Add("beard", "thick beard");
			if (beard.tags.Count == 0)
				beard.Add("beard");
			Add("facial hair");
			tags.UnionWith(beard.tags);
		}

		private static readonly (Regex Words, string[] Tags)[] Tattoos = Table(
			("hearts?|love", "heart tattoo"), ("spider", "spider tattoo"), ("cobweb|web", "spider web tattoo"),
			("stars?", "star tattoo"), ("tears?|teardrop", "teardrop tattoo"), ("war ?paint", "facepaint"),
			("cross", "cross tattoo"), ("skull", "skull tattoo"), ("sun", "sun tattoo"), ("wings?", "wing tattoo"));

		public void AddTattoo(string names, bool face, ICollection<string> kinds)
		{
			PictureTags tattoo = new PictureTags();
			tattoo.AddAll(Tattoos, names);
			// A body has the tag that keeps all of it from those under 18: a heart can be on a face too.
			if (!face)
				tattoo.tags.RemoveWhere(Everyone.Contains);
			if (face && !tattoo.tags.Contains("facepaint"))
				tattoo.Add("facial tattoo");
			else if (!face)
				tattoo.Add("tattoo");
			if (!face && kinds.Any(k => k.Contains("Tribal")))
				tattoo.Add("tribal tattoo");
			tags.UnionWith(tattoo.tags);
		}

		private static readonly (string Words, string Color)[] EyeColors =
		{
			("red|crimson|scarlet|blood", "red"), ("orange", "orange"), ("yellow|gold(en)?|amber", "yellow"),
			("brown|hazel", "brown"), ("green|emerald", "green"), ("teal|aqua|cyan|turquoise", "aqua"), ("blue|azure", "blue"),
			("purple|violet", "purple"), ("pink|magenta", "pink"), ("gr[ae]y|silver", "grey"), ("white", "white"), ("black", "black")
		};

		private const string Beasts = "bat|bear|bunny|cat|cow|deer|demon|dog|dragon|fish|fox|goat|horse|lion|lizard"
			+ "|monkey|mouse|pig|rabbit|raccoon|scorpion|sheep|snake|squirrel|tiger|wolf";
		private const string WingsOf = "angel|bat|butterfly|demon|dragon|fairy|feathered|insect";

		/// <summary>What a gene or an implant that shows gives someone.</summary>
		/// <param name="names">What it is called, in the game's files and on the screen.</param>
		/// <param name="has">Whether the pawn still has a part of the body: "ear", "headbone", "tail".</param>
		public void AddFeature(string names, Func<string, bool> has)
		{
			string words = Subjects.WordsOf(names).ToLowerInvariant();
			bool Is(string what) => Regex.IsMatch(words, @"\b(" + what + @")\b", Options);
			void Beast(string part, string of)
			{
				foreach (Match beast in Regex.Matches(words, @"\b(" + of + @")\b", Options))
					Add((beast.Value == "bunny" ? "rabbit" : beast.Value) + " " + part);
			}

			// "Human ears" are what everyone has.
			if (Is("human|baseline|baseliner"))
				return;
			if (Is("eyes?"))
			{
				if (EyeColors.FirstOrDefault(c => Is(c.Words)).Color is { } color)
					Add(color + " eyes");
				if (Is("slit|slitted|cat|snake|reptile|reptilian"))
					Add("slit pupils");
			}
			if (Is("ears?") && has("ear"))
			{
				if (Is("pointed|pointy|elf|elven|elvish"))
					Add("pointy ears");
				else if (Is(Beasts + "|floppy|animal|furry"))
				{
					Add("animal ears", Is("floppy") ? "floppy ears" : null);
					Beast("ears", Beasts);
				}
			}
			if (Is("tails?") && has("tail"))
			{
				Add("tail");
				Beast("tail", Beasts);
			}
			if (Is("antlers?") && has("horn"))
				Add("antlers");
			bool single = Is("center|single|unicorn");
			if (Is("horns?|headbone") && has(single ? "headbone" : "horn"))
			{
				Add("horns", single ? "single horn" : null, Is("mini|small") ? "small horns" : null,
					Is("curled|ram") ? "curled horns" : null);
				Beast("horns", "cow|demon|dragon|goat|sheep");
			}
			if (Is("nose|snout") && has("nose"))
				Add("animal nose", Is("pig") ? "pig nose" : null, Is("snout") ? "snout" : null);
			if (Is("antennae?"))
				Add("antennae");
			if (Is("halo"))
				Add("halo");
			if (Is("fangs?"))
				Add("fangs");
			if (Is("gaunt"))
				Add("sunken cheeks");
			if (Is("wings?"))
			{
				Add("wings");
				Beast("wings", WingsOf);
			}
			if (Is("furskin|fur"))
				Add("body fur");
			if (Is("scales|scaled|scaly"))
				Add("scales");
			if (Is("gills?"))
				Add("gills");
			if (Is("claws?"))
				Add("claws");
			if (Is("hands?") && Is("pig|trotter") || Is("hoof|hooves"))
				Add("hooves");
			if (Is("elongated fingers"))
				Add("long fingers");
			if (Is("webbed"))
				Add("webbed hands");
		}

		/// <summary>From 0, an AA, to 10, a J: the steps of [RCP] Lovin'.</summary>
		public void AddCup(int cup) => Add(cup <= 0 ? "flat chest" : cup <= 2 ? "small breasts" : cup == 3 ? "medium breasts"
			: cup <= 6 ? "large breasts" : cup <= 8 ? "huge breasts" : "gigantic breasts");

		private static (Regex, string[])[] Table(params (string Words, string Tags)[] rows) => rows
			.Select(r => (new Regex(@"\b(" + r.Words + @")\b", Options), r.Tags.Split(',').Select(t => t.Trim()).ToArray())).ToArray();

		private void AddAll((Regex Words, string[] Tags)[] table, string names)
		{
			string words = Subjects.WordsOf(names);
			foreach ((Regex Words, string[] Tags) row in table)
				if (row.Words.IsMatch(words))
					Add(row.Tags);
		}

		// ---------- the macro ----------

		private const int MaxName = 24;

		/// <summary>A macro that no one else has: "pawn_vera", then "pawn_vera_2".</summary>
		public static string MacroFor(string name, ICollection<string> taken)
		{
			StringBuilder slug = new StringBuilder("pawn");
			bool gap = true;
			foreach (char c in (name ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant())
			{
				if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9')
				{
					slug.Append(gap ? "_" : "").Append(c);
					gap = false;
				}
				// An accent is a sign of its own here, and the word goes on after it.
				else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
					gap = true;
			}
			string first = slug.ToString(0, Math.Min(slug.Length, MaxName)).TrimEnd('_'), free = first;
			for (int n = 2; taken.Contains(free); n++)
				free = first + "_" + n;
			return free;
		}

		/// <summary>Sanctum leaves out a macro with a longer one.</summary>
		private const int MaxLabel = 60;

		/// <summary>What stands beside the macro: "Vera (New Hope)". Two colonies can both have a Vera.</summary>
		public static string LabelFor(string name, string colony)
		{
			if (name.Length > MaxLabel)
				return name.Substring(0, MaxLabel - 3).TrimEnd() + "...";
			string both = name + " (" + colony + ")";
			return string.IsNullOrEmpty(colony) || both.Length > MaxLabel ? name : both;
		}

		public static bool IsMacro(string name) => name != null && Regex.IsMatch(name, "^pawn(_[a-z0-9]+)*$", RegexOptions.CultureInvariant);
	}
}
