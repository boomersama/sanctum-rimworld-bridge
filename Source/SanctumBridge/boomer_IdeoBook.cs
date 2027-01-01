using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace boomer_SanctumBridge
{
	/// <summary>One line about an ideoligion: a precept, a role, a relic, or its name.</summary>
	internal class boomer_Belief
	{
		/// <summary>The same for as long as the ideoligion has it. Has no spaces.</summary>
		public string Id;
		/// <summary>Null when it couldn't be read. Then what was sent before has to do.</summary>
		public string Title;
		public string Text;
		/// <summary>About sex or nudity, so only for a chat between two adults.</summary>
		public bool Explicit;
	}

	/// <summary>An ideoligion as it is in the game now. Knows nothing of the game.</summary>
	internal class boomer_Beliefs
	{
		/// <summary>Its own id, made like <see cref="boomer_PawnCard.Source"/>.</summary>
		public string Source;
		public string Name;
		/// <summary>What the lorebook is called.</summary>
		public string Title;
		/// <summary>What the lorebook is.</summary>
		public string About;
		public bool Fluid;
		public int Precepts;
		/// <summary>In the game's order.</summary>
		public List<boomer_Belief> All = new List<boomer_Belief>();
		/// <summary>Everyone who believes in it, by <see cref="boomer_PawnCard.Source"/>.</summary>
		public HashSet<string> Believers = new HashSet<string>();
	}

	/// <summary>
	/// An ideoligion as a lorebook in Sanctum, an entry for each of its <see cref="boomer_Belief"/>s, in their order.
	/// All of them are always in the chat, and always fit. The order numbers are lower than those of
	/// any <see cref="boomer_LogBook"/>: first what someone believes, then what happened.
	///
	/// - What the ideoligion hasn't any more goes, and a precept that changed is another entry.
	/// - What was edited in Sanctum stays as it was written, but is off while the ideoligion hasn't it.
	/// - What was deleted in Sanctum stays away, until the ideoligion drops it and takes it up again.
	/// </summary>
	internal static class boomer_IdeoBook
	{
		private const string Extension = "sanctum_bridge", Id = "belief", Title = "title", Text = "text", Order = "order",
			Gone = "gone", Sent = "sent", Of = "ideoligion";

		/// <summary>How many places for entries each ideoligion has, so that those of two don't mix.</summary>
		private const int Places = 1000;
		/// <summary>From the next one on, they share places. The logs start above all of them.</summary>
		public const int Slots = 9;

		public static JsonObject New(boomer_Beliefs beliefs) => new JsonObject
		{
			["name"] = "",
			["description"] = boomer_CardText.Plain(beliefs.About),
			["recursive_scanning"] = false,
			["extensions"] = new JsonObject { [Extension] = new JsonObject { [Of] = beliefs.Source } },
			["entries"] = new JsonArray()
		};

		public struct boomer_Changes
		{
			public bool Any;
			public int Added, Changed, Removed;
		}

		/// <param name="slot">Which of the <see cref="Slots"/> it has.</param>
		public static boomer_Changes Update(JsonObject book, boomer_Beliefs beliefs, int slot)
		{
			boomer_Changes changes = new boomer_Changes();
			JsonObject ours = Inner(Inner(book, "extensions"), Extension);
			if (!(book["entries"] is JsonArray entries))
				book["entries"] = entries = new JsonArray();
			string name = boomer_CardText.Label(beliefs.Title);
			if (name.Length > 0 && Renew(book, "name", name, ours, "name"))
				changes.Any = true;

			HashSet<string> sent = Ids(ours[Sent]).ToHashSet();
			Dictionary<string, JsonObject> there = entries.OfType<JsonObject>().Where(e => IdOf(e) != null)
				.GroupBy(IdOf).ToDictionary(e => e.Key, e => e.First());
			int order = slot % Slots * Places, next = entries.OfType<JsonObject>().Select(e => Number(e["id"]))
				.DefaultIfEmpty(-1).Max() + 1;
			HashSet<string> now = new HashSet<string>(), unread = new HashSet<string>();
			foreach (boomer_Belief belief in beliefs.All.Where(b => now.Add(b.Id)))
			{
				order++;
				if (belief.Title == null)
				{
					if (!there.ContainsKey(belief.Id) && !sent.Contains(belief.Id))
						unread.Add(belief.Id);
					continue;
				}
				if (there.TryGetValue(belief.Id, out JsonObject entry))
				{
					if (Renew(entry, belief, order, out bool news))
						changes.Any = true;
					if (news)
						changes.Changed++;
				}
				else if (!sent.Contains(belief.Id))
				{
					entries.Add(Entry(belief, beliefs.Source, order, next++));
					changes.Added++;
				}
			}
			foreach ((string id, JsonObject entry) in there.Where(e => !now.Contains(e.Key)))
				if (IsAsSent(entry))
				{
					entries.Remove(entry);
					changes.Removed++;
				}
				else if (About(entry)[Gone] == null)
				{
					// Theirs, so it isn't lost. Whether it was on is for when it comes back.
					About(entry)[Gone] = IsOn(entry);
					entry["enabled"] = false;
					changes.Removed++;
				}
			string all = string.Join(' ', now.Except(unread));
			if (boomer_CardParts.TextOf(ours[Sent]) != all)
			{
				ours[Sent] = all;
				changes.Any = true;
			}
			changes.Any |= changes.Added + changes.Changed + changes.Removed > 0;
			return changes;
		}

		/// <summary>
		/// Takes an ideoligion out of a card's own book, for a card that uses the one in the library:
		/// an exported card has all its books in it. What was edited there stays, and is what is told.
		/// </summary>
		public static bool TakeOut(JsonObject own, string source)
		{
			List<JsonObject> copies = (own?["entries"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
				.Where(e => IdOf(e) != null && boomer_CardParts.TextOf(About(e)[Of]) == source && IsAsSent(e)).ToList();
			foreach (JsonObject entry in copies)
				((JsonArray)own["entries"]).Remove(entry);
			return copies.Count > 0;
		}

		private static JsonObject Entry(boomer_Belief belief, string source, int order, int id)
		{
			JsonObject entry = new JsonObject
			{
				["id"] = id,
				["keys"] = new JsonArray(),
				["secondary_keys"] = new JsonArray(),
				["comment"] = "",
				["content"] = "",
				["constant"] = true,
				["selective"] = false,
				["insertion_order"] = order,
				["enabled"] = true,
				["position"] = "after_char",
				["use_regex"] = false,
				["extensions"] = new JsonObject
				{
					["position"] = 1,
					["depth"] = 4,
					["role"] = 0,
					["selectiveLogic"] = 0,
					["probability"] = 100,
					["useProbability"] = true,
					["ignore_budget"] = true,
					["display_index"] = id,
					[Extension] = new JsonObject { [Id] = belief.Id, [Of] = source, [Order] = order }
				}
			};
			Renew(entry, belief, order, out _);
			return entry;
		}

		/// <summary>
		/// Brings an entry up to date, each part of it for itself: the text also when only its order
		/// was changed in Sanctum, and the order also when the text was.
		/// </summary>
		/// <param name="news">Whether it says something else now.</param>
		private static bool Renew(JsonObject entry, boomer_Belief belief, int order, out bool news)
		{
			JsonObject about = About(entry);
			string text = boomer_CardText.Plain(belief.Text);
			if (belief.Explicit)
				text = boomer_LogBook.ForAdults(text);
			news = Renew(entry, "comment", boomer_CardText.Label(belief.Title), about, Title);
			news |= Renew(entry, "content", text, about, Text);
			bool any = news;
			if (about[Gone] != null)
			{
				entry["enabled"] = IsSet(about, Gone);
				about.Remove(Gone);
				any = news = true;
			}
			if (Number(about[Order]) != order)
			{
				if (Number(entry["insertion_order"]) == Number(about[Order]))
					entry["insertion_order"] = order;
				about[Order] = order;
				any = true;
			}
			return any;
		}

		/// <summary>Writes a text, unless it was edited in Sanctum. False when nothing changed.</summary>
		private static bool Renew(JsonObject of, string part, string now, JsonObject about, string mark)
		{
			string was = boomer_CardParts.TextOf(about[mark]), news = Mark(now);
			if (was == news || was != null && was != Mark(boomer_CardParts.TextOf(of[part])))
				return false;
			of[part] = now;
			about[mark] = news;
			return true;
		}

		private static string Mark(string text) => boomer_CardParts.Mark(JsonValue.Create(text ?? "")).Substring(0, 12);

		private static bool IsAsSent(JsonObject entry) =>
			boomer_CardParts.TextOf(About(entry)[Title]) == Mark(boomer_CardParts.TextOf(entry["comment"]))
			&& boomer_CardParts.TextOf(About(entry)[Text]) == Mark(boomer_CardParts.TextOf(entry["content"]));

		// ---------- reading ----------

		private static JsonObject About(JsonObject entry) => (entry["extensions"] as JsonObject)?[Extension] as JsonObject;

		private static string IdOf(JsonObject entry) => boomer_CardParts.TextOf(About(entry)?[Id]);

		private static bool IsOn(JsonObject entry) => entry["enabled"] == null || IsSet(entry, "enabled");

		private static bool IsSet(JsonObject of, string name) =>
			of[name] is JsonValue value && value.TryGetValue(out bool set) && set;

		private static string[] Ids(JsonNode list) =>
			(boomer_CardParts.TextOf(list) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

		private static int Number(JsonNode node) => !(node is JsonValue value) ? 0 : value.TryGetValue(out int whole) ? whole
			: value.TryGetValue(out double number) && Math.Abs(number) < int.MaxValue ? (int)number : 0;

		private static JsonObject Inner(JsonObject outer, string name)
		{
			if (!(outer[name] is JsonObject inner))
				outer[name] = inner = new JsonObject();
			return inner;
		}
	}
}
