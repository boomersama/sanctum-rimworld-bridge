using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;

namespace boomer_SanctumBridge.Tests
{
	public sealed class boomer_IdeoTests : IDisposable
	{
		private readonly boomer_FakeSanctum sanctum = new boomer_FakeSanctum();

		public void Dispose() => sanctum.Dispose();

		private static boomer_Beliefs Ideo(params string[] ids) => new boomer_Beliefs
		{
			Source = "rw-ideo", Name = "Rustism", Title = "Rustism: ideoligion", About = "What it believes", Fluid = true,
			Precepts = ids.Length, Believers = new HashSet<string> { "rw-1" },
			All = ids.Select(id => new boomer_Belief { Id = id, Title = id + " (precept)", Text = "About " + id }).ToList()
		};

		private static IEnumerable<JsonObject> Entries(JsonObject book) => book["entries"].AsArray().Cast<JsonObject>();
		private static string Titles(JsonObject book) => string.Join(' ', Entries(book)
			.OrderBy(e => (int)e["insertion_order"]).Select(e => ((string)e["comment"]).Replace(" (precept)", "")));
		private static JsonObject Entry(JsonObject book, string title) =>
			Entries(book).Single(e => ((string)e["comment"]).StartsWith(title));

		private Task<boomer_Exported> Export(boomer_Beliefs beliefs, bool asked = true) => boomer_IdeoBridge.Send(sanctum.Port, beliefs, asked);
		private JsonObject Book => sanctum.Books["book-0"];
		private JsonObject About => (JsonObject)sanctum.Storage["ideos"]["rw-ideo"];

		private Task<boomer_Sent> SendPawn(string ideo, string pawn = "rw-1", boomer_Existing existing = boomer_Existing.Update)
		{
			boomer_CardParts parts = new boomer_CardParts { Ideoligion = ideo };
			parts.AddLabel("name", pawn);
			parts.AddField("age", "30");
			return boomer_Bridge.Send(sanctum.Port, parts, null, pawn, "New Hope", existing);
		}
		private string[] BooksOf(string card) =>
			(sanctum.Cards[card]["data"]["extensions"]["sanctum"]["lorebooks"] as JsonArray ?? new JsonArray())
				.Select(b => (string)b).ToArray();

		[Fact]
		public async Task EveryEntryIsConstantAndInOrder()
		{
			boomer_Exported sent = await Export(Ideo("a", "b", "c"));
			Assert.True(sent.Created);
			Assert.Equal(3, sent.Entries);
			Assert.Equal("Rustism: ideoligion", (string)Book["name"]);
			Assert.Equal("a b c", Titles(Book));
			Assert.All(Entries(Book), e => Assert.True((bool)e["constant"] && (bool)e["enabled"]
				&& (bool)e["extensions"]["ignore_budget"]));
			Assert.Equal(new[] { 1, 2, 3 }, Entries(Book).Select(e => (int)e["insertion_order"]));
			Assert.Equal("About b", (string)Entry(Book, "b")["content"]);
			Assert.Equal((true, 3), ((bool)About["fluid"], (int)About["precepts"]));
			boomer_Beliefs other = Ideo("x");
			other.Source = "rw-other";
			await Export(other);
			Assert.Equal(1001, (int)Entry(sanctum.Books["book-1"], "x")["insertion_order"]);
		}

		[Fact]
		public async Task AReformAddsChangesAndRemoves()
		{
			await Export(Ideo("a", "b", "c"));
			boomer_Beliefs now = Ideo("a", "d", "c");
			now.All[2].Text = "Something else";
			boomer_Exported sent = await Export(now, false);
			Assert.Equal((1, 1, 1), (sent.Changes.Added, sent.Changes.Changed, sent.Changes.Removed));
			Assert.Equal("a d c", Titles(Book));
			Assert.Equal("Something else", (string)Entry(Book, "c")["content"]);
			int asked = sanctum.Asked.Count(a => a.StartsWith("PUT"));
			Assert.False((await Export(now, false)).Changes.Any);
			Assert.Equal(asked, sanctum.Asked.Count(a => a.StartsWith("PUT")));
		}

		[Fact]
		public async Task WhatWasEditedStaysAndIsOffWhileItIsGone()
		{
			await Export(Ideo("a", "b", "c"));
			Entry(Book, "b")["content"] = "Mine";
			boomer_Beliefs news = Ideo("a", "b", "c");
			news.All[1].Text = "News";
			await Export(news);
			Assert.Equal("Mine", (string)Entry(Book, "b")["content"]);
			await Export(Ideo("a", "c"));
			Assert.False((bool)Entry(Book, "b")["enabled"]);
			await Export(Ideo("a", "c"));
			await Export(Ideo("b", "a", "c"));
			Assert.True((bool)Entry(Book, "b")["enabled"]);
			Assert.Equal("Mine", (string)Entry(Book, "b")["content"]);
			Assert.Equal("b a c", Titles(Book));
		}

		[Fact]
		public async Task WhatWasSwitchedOrMovedInSanctumStaysButGetsNews()
		{
			await Export(Ideo("a", "b"));
			JsonObject a = Entry(Book, "a");
			(a["enabled"], a["constant"], a["insertion_order"]) = (false, false, 77);
			boomer_Beliefs news = Ideo("x", "a", "b");
			news.All[1].Text = "News";
			await Export(news);
			a = Entry(Book, "a");
			Assert.Equal((false, false, 77, "News"), ((bool)a["enabled"], (bool)a["constant"], (int)a["insertion_order"], (string)a["content"]));
		}

		[Fact]
		public async Task WhatWasDeletedStaysAwayUntilItIsTakenUpAgain()
		{
			await Export(Ideo("a", "b"));
			Book["entries"].AsArray().Remove(Entry(Book, "a"));
			Book["entries"].AsArray().Add(new JsonObject { ["comment"] = "my own", ["insertion_order"] = 5000 });
			await Export(Ideo("a", "b"));
			Assert.Equal("b my own", Titles(Book));
			await Export(Ideo("b"));
			await Export(Ideo("a", "b"));
			Assert.Equal("a b my own", Titles(Book));
		}

		[Fact]
		public async Task WhatCannotBeReadStays()
		{
			await Export(Ideo("a", "b"));
			boomer_Beliefs broken = Ideo("a", "b", "c");
			broken.All[0].Title = broken.All[2].Title = broken.All[0].Text = null;
			Assert.False((await Export(broken)).Changes.Any);
			Assert.Equal("a b", Titles(Book));
			await Export(Ideo("a", "b", "c"));
			Assert.Equal("a b c", Titles(Book));
		}

		[Fact]
		public async Task OnlyTheButtonMakesABook()
		{
			Assert.Null(await Export(Ideo("a"), false));
			Assert.Empty(sanctum.Books);
			await Export(Ideo("a"));
			Assert.Equal(new[] { "rw-ideo" }, await boomer_IdeoBridge.Known(sanctum.Port));
			sanctum.Books.Clear();
			Assert.Null(await Export(Ideo("a"), false));
			Assert.True((bool)About["gone"]);
			Assert.Empty(await boomer_IdeoBridge.Known(sanctum.Port));
			Assert.True((await Export(Ideo("a"))).Created);
			Assert.Null(About["gone"]);
			// Unlinked on the page.
			sanctum.Storage["ideos"] = new JsonObject();
			Assert.Null(await Export(Ideo("a", "b"), false));
			Assert.Equal("a", Titles(Book));
		}

		[Fact]
		public async Task UnlinkingInTheMiddleCounts()
		{
			await Export(Ideo("a"));
			sanctum.Meanwhile = body =>
			{
				if (body.Contains("\"comment\""))
					sanctum.Storage["ideos"] = new JsonObject();
			};
			await Export(Ideo("a", "b"), false);
			Assert.Empty((JsonObject)sanctum.Storage["ideos"]);
		}

		[Fact]
		public async Task WhatIsAboutSexIsOnlyForAdults()
		{
			boomer_Beliefs ideo = Ideo("a", "b");
			ideo.All[1].Explicit = true;
			ideo.All[1].Text = "Free}} \\{{love";
			await Export(ideo);
			Assert.Equal("About a", (string)Entry(Book, "a")["content"]);
			string text = (string)Entry(Book, "b")["content"];
			Assert.StartsWith("{{if::", text);
			Assert.Contains(">=18", text);
			Assert.EndsWith("::::Free /love}}", text);
		}

		[Fact]
		public async Task BelieversGetTheBookOnTheirCards()
		{
			await SendPawn("rw-ideo", existing: boomer_Existing.New);
			await SendPawn("", "rw-2", boomer_Existing.New);
			Assert.Equal(1, (await Export(Ideo("a"))).Cards);
			Assert.Equal(new[] { "book-0" }, BooksOf("card-0"));
			Assert.Empty(BooksOf("card-1"));
			// Sent later on.
			await SendPawn("rw-ideo", "rw-3", boomer_Existing.New);
			Assert.Equal(new[] { "book-0" }, BooksOf("card-2"));
			// Taken off the card, it stays off.
			sanctum.Cards["card-0"]["data"]["extensions"]["sanctum"]["lorebooks"] = new JsonArray("mine");
			await SendPawn("rw-ideo");
			Assert.Equal(0, (await Export(Ideo("a", "b"))).Cards);
			Assert.Equal(new[] { "mine" }, BooksOf("card-0"));
		}

		[Fact]
		public async Task AConvertGetsTheOtherBook()
		{
			await Export(Ideo("a"));
			boomer_Beliefs other = Ideo("x");
			other.Source = "rw-other";
			await Export(other);
			await SendPawn("rw-ideo", existing: boomer_Existing.New);
			await SendPawn(null);
			Assert.Equal(new[] { "book-0" }, BooksOf("card-0"));
			await SendPawn("rw-other");
			Assert.Equal(new[] { "book-1" }, BooksOf("card-0"));
			// That one was unlinked, so it is the player's now.
			((JsonObject)sanctum.Storage["ideos"]).Remove("rw-other");
			await SendPawn("rw-none");
			Assert.Equal(new[] { "book-1" }, BooksOf("card-0"));
			await SendPawn("rw-ideo");
			Assert.Equal(new[] { "book-0" }, BooksOf("card-0"));
			await SendPawn("rw-none");
			Assert.Empty(BooksOf("card-0"));
		}

		[Fact]
		public async Task AnExportedCardDoesNotSayItTwice()
		{
			await Export(Ideo("a", "b"));
			await SendPawn("rw-ideo", existing: boomer_Existing.New);
			JsonObject own = Book.DeepClone().AsObject();
			Entry(own, "b")["content"] = "Mine";
			sanctum.Cards["card-0"]["data"]["character_book"] = own;
			await SendPawn("rw-ideo");
			Assert.Equal("b", Titles((JsonObject)sanctum.Cards["card-0"]["data"]["character_book"]));
		}

		[Fact]
		public async Task AFailedExportCanBeRepeated()
		{
			for (int step = 0; ; step++)
			{
				sanctum.Storage.Clear();
				sanctum.Books.Clear();
				sanctum.FailAt = step;
				if (await Record.ExceptionAsync(() => Export(Ideo("a", "b"))) == null)
					break;
				sanctum.FailAt = -1;
				await Export(Ideo("a", "b"));
				string last = sanctum.Books.Last().Key;
				Assert.Equal("a b", Titles(sanctum.Books[last]));
				Assert.Equal(last, (string)About["book"]);
			}
		}
	}
}
