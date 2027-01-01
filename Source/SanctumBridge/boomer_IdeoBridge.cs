using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace boomer_SanctumBridge
{
	internal class boomer_Exported
	{
		/// <summary>Whether there is a new lorebook.</summary>
		public bool Created;
		public boomer_IdeoBook.boomer_Changes Changes;
		public int Entries;
		/// <summary>How many cards were given the lorebook.</summary>
		public int Cards;
	}

	/// <summary>
	/// Sends an ideoligion to Sanctum as a lorebook, see <see cref="boomer_IdeoBook"/>. The player starts
	/// that with the button, and from then on it is kept up to date by itself, until it is unlinked on
	/// the plugin's page. So the plugin has the list of those ("ideos"), not the save. Works on any thread.
	/// </summary>
	internal static class boomer_IdeoBridge
	{
		/// <summary>Where the plugin keeps them: { [source]: { book, slot, name, precepts, fluid, gone, at } }.</summary>
		public const string Ideos = "ideos";

		/// <summary>Which ideoligions are in Sanctum, by <see cref="boomer_Beliefs.Source"/>. Not those whose lorebook was deleted.</summary>
		public static async Task<HashSet<string>> Known(int port) =>
			(await new boomer_SanctumClient(port).Stored(Ideos) as JsonObject ?? new JsonObject())
				.Where(i => i.Value is JsonObject about && BookOf(about) != null)
				.Select(i => i.Key).ToHashSet();

		/// <param name="asked">Whether the player pressed the button. Otherwise it only updates what is there.</param>
		/// <returns>Null when it isn't in Sanctum any more, and nobody asked for it.</returns>
		public static async Task<boomer_Exported> Send(int port, boomer_Beliefs beliefs, bool asked)
		{
			boomer_SanctumClient sanctum = new boomer_SanctumClient(port);
			JsonObject about = (await All(sanctum))[beliefs.Source] as JsonObject;
			if (about == null && !asked)
				return null;
			string id = BookOf(about);
			JsonObject book = id == null ? null : await sanctum.Book(id);
			if (book == null && !asked)
			{
				// Deleted in Sanctum. The page says so, and the button makes a new one.
				await Remember(sanctum, beliefs, asked, now => now["gone"] = true);
				return null;
			}
			boomer_Exported sent = new boomer_Exported { Created = book == null };
			int slot = -1;
			// First, so that two ideoligions never get the same place.
			await Remember(sanctum, beliefs, asked, now => slot = SlotOf(now));
			if (slot < 0)
				return null;
			book ??= boomer_IdeoBook.New(beliefs);
			sent.Changes = boomer_IdeoBook.Update(book, beliefs, slot);
			sent.Entries = (book["entries"] as JsonArray).Count;
			if (sent.Created)
				id = await sanctum.CreateBook(book);
			else if (sent.Changes.Any)
				await sanctum.SaveBook(id, book);
			await Remember(sanctum, beliefs, asked, now =>
			{
				now["book"] = id;
				now["name"] = boomer_CardText.Label(beliefs.Name);
				// How many there were, from before 0.14.
				now.Remove("memes");
				now["precepts"] = beliefs.Precepts;
				now["fluid"] = beliefs.Fluid;
				now["at"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				now.Remove("gone");
			});
			if (asked)
				sent.Cards = await Connect(sanctum, beliefs, id);
			return sent;
		}

		/// <summary>Null when there is none, or when it was deleted in Sanctum.</summary>
		public static string BookOf(JsonObject about) => about?["gone"] == null
			&& boomer_CardParts.TextOf(about?["book"]) is string id && boomer_SanctumClient.IsId(id) ? id : null;

		private static async Task<JsonObject> All(boomer_SanctumClient sanctum) =>
			await sanctum.Stored(Ideos) as JsonObject ?? new JsonObject();

		/// <summary>Reads it again first: the page can have unlinked it in the meantime, and then that counts.</summary>
		private static async Task Remember(boomer_SanctumClient sanctum, boomer_Beliefs beliefs, bool asked, Action<JsonObject> change)
		{
			JsonObject all = (await All(sanctum)).DeepClone().AsObject();
			if (!(all[beliefs.Source] is JsonObject about))
			{
				if (!asked)
					return;
				HashSet<int> taken = all.Select(i => i.Value).OfType<JsonObject>().Select(SlotOf).ToHashSet();
				int free = Enumerable.Range(0, boomer_IdeoBook.Slots).Where(s => !taken.Contains(s)).DefaultIfEmpty(all.Count % boomer_IdeoBook.Slots).First();
				all[beliefs.Source] = about = new JsonObject { ["slot"] = free };
			}
			change(about);
			await sanctum.Store(Ideos, all);
		}

		private static int SlotOf(JsonObject about) =>
			about["slot"] is JsonValue value && value.TryGetValue(out int slot) && slot >= 0 && slot < boomer_IdeoBook.Slots ? slot : 0;

		// ---------- cards ----------

		/// <summary>
		/// Links the lorebook to the cards of everyone who believes in it. Someone who is converted has
		/// their old one until they are sent again, like everything else on their card.
		/// </summary>
		private static async Task<int> Connect(boomer_SanctumClient sanctum, boomer_Beliefs beliefs, string book)
		{
			int count = 0;
			JsonObject links = await sanctum.Stored("sent") as JsonObject ?? new JsonObject();
			foreach (JsonObject link in links.Where(l => beliefs.Believers.Contains(l.Key)).Select(l => l.Value).OfType<JsonObject>())
			{
				string first = boomer_CardParts.TextOf(link["kind"]) == boomer_SanctumClient.Personas
					? boomer_SanctumClient.Personas : boomer_SanctumClient.Characters;
				string[] kinds = { first, first == boomer_SanctumClient.Personas ? boomer_SanctumClient.Characters : boomer_SanctumClient.Personas };
				foreach (string id in new[] { link["card"] }.Concat(link["copies"] as JsonArray ?? new JsonArray())
					.Select(boomer_CardParts.TextOf).Where(boomer_SanctumClient.IsId).Distinct())
					foreach (string kind in kinds)
						if (await sanctum.Card(kind, id) is JsonObject card)
						{
							if (Connect(card, book, beliefs.Source))
							{
								await sanctum.Save(kind, id, card);
								count++;
							}
							break;
						}
			}
			return count;
		}

		/// <summary>False when nothing changed on the card.</summary>
		public static bool Connect(JsonObject card, string book, string source)
		{
			bool any = boomer_CardParts.ConnectIdeoligion(card, book);
			return book != null && boomer_CardParts.Uses(card, book) && boomer_CardParts.BookIn(card) is { } own
				&& boomer_IdeoBook.TakeOut(own, source) || any;
		}
	}
}
