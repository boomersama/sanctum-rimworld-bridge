using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;

namespace boomer_SanctumBridge.Tests
{
	public class boomer_PictureTagsTests
	{
		private static readonly string[] None = Array.Empty<string>();

		private static string Of(Action<boomer_PictureTags> add, bool adult = true)
		{
			boomer_PictureTags tags = new boomer_PictureTags();
			add(tags);
			return tags.Text(adult);
		}

		private static boomer_PictureTags Vera()
		{
			boomer_PictureTags tags = new boomer_PictureTags();
			tags.Add("1girl", "muscular", "muscular female", "mature female", "scar on chest", "scar on face", "tattoo");
			tags.AddHairColor("Red");
			tags.AddHairStyle("Long\nlong", new[] { "Urban", "HairLong" });
			tags.AddSkinColor("Blue");
			tags.AddFeature("Eyes_Red\nred eyes", _ => true);
			tags.AddFeature("Tail_Furry\nfurry tail", _ => true);
			tags.AddFeature("Furskin\nfurskin", _ => true);
			tags.AddCup(4);
			return tags;
		}

		[Fact]
		public void FromAToZWithCommasAndNumbersFirst() => Assert.Equal(
			"1girl, blue skin, body fur, colored skin, large breasts, long hair, mature female, muscular, muscular female, red eyes,"
				+ " red hair, scar on chest, scar on face, tail, tattoo", Vera().Text(true));

		[Fact]
		public void UnderEighteenOnlyTheHeadAndColorsAndAlwaysClothed() => Assert.Equal(
			"1girl, blue skin, colored skin, fully clothed, long hair, red eyes, red hair, safe, scar on face, tail",
			Vera().Text(false));

		[Fact]
		public void NothingForAdultsGetsPastTheAge()
		{
			boomer_PictureTags all = new boomer_PictureTags();
			all.Add(boomer_PictureTags.Adults.Concat(boomer_PictureTags.Everyone).ToArray());
			string[] minor = all.Text(false).Split(", ");
			Assert.Empty(minor.Intersect(boomer_PictureTags.Adults));
			Assert.Contains("fully clothed", minor);
			Assert.Contains("safe", minor);
			Assert.Equal("fully clothed, safe", new boomer_PictureTags().Text(false));
			Assert.Equal("", new boomer_PictureTags().Text(true));
		}

		[Fact]
		public void TheListForEveryoneSaysNothingAboutTheBody()
		{
			string[] never = { "breast", "chest", "nipple", "nude", "naked", "ass", "thigh", "penis", "pussy", "pubic", "body",
				"muscular", "fat", "skinny", "curvy", "petite", "mature", "loli", "shota", "child", "sexy", "stomach" };
			foreach (string tag in boomer_PictureTags.Everyone)
				Assert.DoesNotContain(tag.Split(' '), w => never.Contains(w.TrimEnd('s')) || never.Contains(w));
			Assert.Empty(boomer_PictureTags.Everyone.Intersect(boomer_PictureTags.Adults));
		}

		[Fact]
		public void OnlyPlainTagsAndNothingSexualButABreastSize()
		{
			foreach (string tag in boomer_PictureTags.Everyone.Concat(boomer_PictureTags.Adults))
			{
				Assert.False(boomer_Subjects.IsSex(tag) && !tag.EndsWith(" breasts"), tag);
				Assert.Matches("^[a-z0-9 -]+$", tag);
			}
		}

		[Fact]
		public void WhatIsNotOnTheListIsDropped() =>
			Assert.Equal("1boy", Of(t => t.Add("1boy", "nude", "a, b", "{{char}}", "<lora:x:1>", null)));

		[Fact]
		public void AnEarlierPromptBecomesOneForAMinor()
		{
			Assert.Equal(Vera().Text(false), boomer_PictureTags.ForMinor(Vera().Text(true)));
			Assert.Equal("fully clothed, safe", boomer_PictureTags.ForMinor(null));
			Assert.Equal("fully clothed, safe", boomer_PictureTags.ForMinor("nude, large breasts"));
		}

		[Theory]
		[InlineData("Bob\nbob", "", "bob cut")]
		[InlineData("Pigtails\npigtails", "Urban", "twintails")]
		[InlineData("BriefPonytail\nbrief ponytail", "HairShort HairLong", "medium hair, ponytail, short ponytail")]
		[InlineData("FancyBun\nfancy bun", "HairLong", "hair bun, long hair")]
		[InlineData("ShaveTopBraid\nshave top braid", "", "braid, undercut")]
		[InlineData("Bald\nbald", "Bald HairShort", "bald")]
		[InlineData("Shaved\nshaved", "Shaved HairShort", "shaved head")]
		[InlineData("Elder\nelder", "HairShort Balding", "balding, short hair")]
		[InlineData("Locks\nlocks", "HairLong", "dreadlocks, long hair")]
		[InlineData("Cleopatra\ncleopatra", "Soldier", "blunt bangs, bob cut")]
		[InlineData("ABChair19\n19", "", "")]
		[InlineData("Mod_LongWavy\nlong wavy", "", "long hair, wavy hair")]
		[InlineData("Artist\nartist", "Urban", "")]
		public void HairStyles(string names, string kinds, string tags) =>
			Assert.Equal(tags, Of(t => t.AddHairStyle(names, kinds.Split(' '))));

		[Theory]
		[InlineData("boomer_HairGreenMuddy\nmuddy green hair", "green hair")]
		[InlineData("boomer_HairMossBright\nbright moss hair", "green hair")]
		[InlineData("boomer_HairOlive\nolive hair", "green hair")]
		[InlineData("boomer_HairMustard\nmustard hair", "blonde hair")]
		[InlineData("boomer_HairLimestone\nlimestone hair", "grey hair")]
		[InlineData("boomer_HairSandstone\nsandstone hair", "")]
		[InlineData("Hair_DarkReddish\ndark-reddish hair", "")]
		public void SomeHairColorsGoByTheirName(string names, string expected)
		{
			bool named = false;
			Assert.Equal(expected, Of(t => named = t.AddNamedHairColor(names)));
			Assert.Equal(expected != "", named);
		}

		[Fact]
		public void WhatIsForAdultsCanBeForgotten() => Assert.Equal("1boy, scar on face", Of(t =>
		{
			t.Add("1boy", "scar on face", "scar on leg", "prosthetic leg", "muscular", "tattoo");
			t.KeepForEveryone();
		}));

		[Fact]
		public void BaldHasNoHairColor() => Assert.Equal("bald", Of(t =>
		{
			t.AddHairColor("Black");
			t.AddHairStyle("Bald\nbald", new[] { "Bald" });
		}));

		[Theory]
		[InlineData("Moustache\nmoustache", "MoustacheOnly", "facial hair, mustache")]
		[InlineData("Stubble\nstubble", "", "facial hair, stubble")]
		[InlineData("VanDyke\nVanDyke", "", "facial hair, goatee, mustache")]
		[InlineData("TriBraid\ntri-braid", "BeardLong BeardBushy", "beard, braided beard, facial hair, long beard, thick beard")]
		[InlineData("Classy\nclassy", "BeardUrban", "beard, facial hair")]
		public void Beards(string names, string kinds, string tags) =>
			Assert.Equal(tags, Of(t => t.AddBeard(names, kinds.Split(' '))));

		[Theory]
		[InlineData("Ears_Cat\ncat ears", "animal ears, cat ears")]
		[InlineData("Ears_Pointed\npointed ears", "pointy ears")]
		[InlineData("Ears_Floppy\nfloppy ears", "animal ears, floppy ears")]
		[InlineData("Ears_Human\nhuman ears", "")]
		[InlineData("Headbone_Human\nhuman headbone", "")]
		[InlineData("Headbone_MiniHorns\nmini-horns", "horns, small horns")]
		[InlineData("Headbone_CenterHorn\ncenter-horn", "horns, single horn")]
		[InlineData("Nose_Pig\npig nose", "animal nose, pig nose")]
		[InlineData("Hands_Pig\ntrotter hands", "hooves")]
		[InlineData("Tail_Smooth\nsmooth tail", "tail")]
		[InlineData("Mod_FoxTail\nfox tail", "fox tail, tail")]
		[InlineData("Eyes_Gray\ngray eyes", "grey eyes")]
		[InlineData("Eyes_DarkPurple\ndark purple eyes", "purple eyes")]
		[InlineData("Head_Gaunt\ngaunt head", "sunken cheeks")]
		[InlineData("Mod_BatWings\nbat wings", "bat wings, wings")]
		[InlineData("Jaw_Heavy\nheavy jaw", "")]
		public void Genes(string names, string tags) => Assert.Equal(tags, Of(t => t.AddFeature(names, _ => true)));

		[Fact]
		public void ALostPartIsNotInThePicture() => Assert.Equal("horns, small horns", Of(t =>
		{
			t.AddFeature("Tail_Furry\nfurry tail", p => p != "tail");
			t.AddFeature("Headbone_CenterHorn\ncenter-horn", p => p != "headbone");
			t.AddFeature("Headbone_MiniHorns\nmini-horns", p => p != "headbone");
			t.AddFeature("Ears_Cat\ncat ears", p => p != "ear");
		}));

		[Fact]
		public void Tattoos()
		{
			Assert.Equal("facial tattoo, heart tattoo", Of(t => t.AddTattoo("Face_Love\nlove", true, None)));
			Assert.Equal("facepaint", Of(t => t.AddTattoo("Face_Warpaint\nwar paint", true, None)));
			Assert.Equal("skull tattoo, tattoo", Of(t => t.AddTattoo("Body_Skull\nskull", false, None)));
			Assert.Equal("tattoo, tribal tattoo", Of(t => t.AddTattoo("Body_Tiger\ntiger", false, new[] { "TattooBodyTribal" })));
			// One on the body isn't in the picture of a minor, whatever it shows.
			Assert.Equal("fully clothed, safe", Of(t => t.AddTattoo("Body_Heart\nheart", false, None), false));
		}

		[Theory]
		[InlineData(0, "flat chest")]
		[InlineData(1, "small breasts")]
		[InlineData(3, "medium breasts")]
		[InlineData(4, "large breasts")]
		[InlineData(7, "huge breasts")]
		[InlineData(10, "gigantic breasts")]
		public void Cups(int cup, string tag)
		{
			Assert.Equal(tag, Of(t => t.AddCup(cup)));
			Assert.Equal("fully clothed, safe", Of(t => t.AddCup(cup), false));
		}

		[Theory]
		[InlineData("vera-279342", "vera_279342")]
		[InlineData("zoe-d-arc-34ba1b", "zoe_d_arc_34ba1b")]
		[InlineData("card-0a1b2c", "card_0a1b2c")]
		[InlineData("19-34ba1b", "pawn_19_34ba1b")]
		public void MacroNames(string card, string macro) => Assert.Equal(macro, boomer_PictureTags.MacroFor(card));

		[Fact]
		public void LabelsFitInSanctum()
		{
			Assert.Equal("Vera (New Hope)", boomer_PictureTags.LabelFor("Vera", "New Hope"));
			Assert.Equal("Vera", boomer_PictureTags.LabelFor("Vera", ""));
			Assert.Equal("Vera", boomer_PictureTags.LabelFor("Vera", null));
			Assert.Equal("Vera", boomer_PictureTags.LabelFor("Vera", new string('x', 60)));
			Assert.Equal(60, boomer_PictureTags.LabelFor(new string('x', 200), "New Hope").Length);
		}

		// ---------- in Sanctum ----------

		private static boomer_CardParts Pawn(string name, bool minor = false, string age = null)
		{
			boomer_CardParts parts = new boomer_CardParts { ShortName = name, Looks = Vera(), Minor = minor };
			parts.AddLabel("name", name);
			if (age != null)
				parts.AddField("age", age);
			return parts;
		}

		private static Task<boomer_Sent> Send(boomer_FakeSanctum sanctum, boomer_CardParts parts, string source, boomer_Existing existing = boomer_Existing.Ask,
			params string[] minors)
		{
			parts.Minors = minors.ToHashSet();
			return boomer_Bridge.Send(sanctum.Port, parts, null, source, "New Hope", existing);
		}

		private static JsonObject Macros(boomer_FakeSanctum sanctum) => (JsonObject)sanctum.Storage["picture:macros"];

		private static string Prompt(boomer_FakeSanctum sanctum, string macro) => (string)Macros(sanctum)[macro]["text"];

		[Fact]
		public async Task EveryoneGetsAMacroOfTheirOwnThatStays()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			Assert.Equal("card_0", (await Send(sanctum, Pawn("Vera"), "rw-1")).Macro);
			Assert.Equal("card_1", (await Send(sanctum, Pawn("Vera"), "rw-2")).Macro);
			Assert.Equal("Vera (New Hope)", (string)Macros(sanctum)["card_1"]["label"]);
			Assert.Equal(Vera().Text(true), Prompt(sanctum, "card_0"));

			boomer_CardParts renamed = Pawn("Vee");
			renamed.Looks = new boomer_PictureTags();
			renamed.Looks.Add("1girl", "one-eyed");
			Assert.Null((await Send(sanctum, renamed, "rw-1", boomer_Existing.Update)).Macro);
			Assert.Equal("Vee (New Hope)", (string)Macros(sanctum)["card_0"]["label"]);
			Assert.Equal("1girl, one-eyed", Prompt(sanctum, "card_0"));

			// A new card has another file.
			Assert.Equal("card_2", (await Send(sanctum, renamed, "rw-1", boomer_Existing.New)).Macro);
			Assert.Equal(new[] { "card_1", "card_2" }, Macros(sanctum).Select(m => m.Key).OrderBy(k => k));
		}

		[Fact]
		public async Task AMinorsPromptIsSafeWhereverTheAgeComesFrom()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Kid", true), "rw-1");
			Assert.Equal(Vera().Text(false), Prompt(sanctum, "card_0"));
			await Send(sanctum, Pawn("Listed"), "rw-2", boomer_Existing.Ask, "rw-2");
			Assert.Equal(Vera().Text(false), Prompt(sanctum, "card_1"));

			// The player made them younger on the card.
			await Send(sanctum, Pawn("Edited", false, "30"), "rw-3");
			Assert.Equal(Vera().Text(true), Prompt(sanctum, "card_2"));
			string id = (string)sanctum.Storage["sent"]["rw-3"]["card"];
			sanctum.Cards[id]["data"]["extensions"]["sanctum"]["fields"]["age"] = "16";
			await Send(sanctum, Pawn("Edited", false, "30"), "rw-3", boomer_Existing.Update);
			Assert.Equal(Vera().Text(false), Prompt(sanctum, "card_2"));
		}

		[Fact]
		public async Task WhatWasSentOfSomeoneWhoIsAMinorNowIsMadeSafeToo()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Vera"), "rw-1");
			await Send(sanctum, Pawn("Other"), "rw-2", boomer_Existing.Ask, "rw-1");
			Assert.Equal(Vera().Text(false), Prompt(sanctum, "card_0"));
			Assert.Equal(Vera().Text(true), Prompt(sanctum, "card_1"));
		}

		[Fact]
		public async Task NoPromptWhenTheLooksCannotBeRead()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Vera"), "rw-1");
			boomer_CardParts broken = Pawn("Vera", true);
			broken.Looks = null;
			await Send(sanctum, broken, "rw-1", boomer_Existing.Update);
			Assert.Empty(Macros(sanctum));
		}

		private static void Edit(boomer_FakeSanctum sanctum, string macro, string text) => Macros(sanctum)[macro]["text"] = text;

		[Fact]
		public async Task AnEditedPromptStays()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Vera"), "rw-1");
			Assert.Equal(((string)Macros(sanctum)["card_0"]["text"], false),
				((string)Macros(sanctum)["card_0"]["game"], (bool)Macros(sanctum)["card_0"]["minor"]));
			Edit(sanctum, "card_0", "1girl, red coat");
			boomer_CardParts news = Pawn("Vera");
			news.Looks = new boomer_PictureTags();
			news.Looks.Add("1girl", "one-eyed");
			await Send(sanctum, news, "rw-1", boomer_Existing.Update);
			Assert.Equal("1girl, red coat", Prompt(sanctum, "card_0"));
			Assert.Equal("1girl, one-eyed", (string)Macros(sanctum)["card_0"]["game"]);
			news = Pawn("Vera");
			news.Looks = null;
			await Send(sanctum, news, "rw-1", boomer_Existing.Update);
			Assert.Equal("1girl, red coat", Prompt(sanctum, "card_0"));
			// Someone else's update, and a new card.
			await Send(sanctum, Pawn("Other"), "rw-2");
			await Send(sanctum, Pawn("Vera"), "rw-1", boomer_Existing.New);
			Assert.Equal("1girl, red coat", Prompt(sanctum, "card_2"));
			// Back to the game's.
			Edit(sanctum, "card_2", (string)Macros(sanctum)["card_2"]["game"]);
			news = Pawn("Vera");
			news.Looks = new boomer_PictureTags();
			news.Looks.Add("1girl", "blind");
			await Send(sanctum, news, "rw-1", boomer_Existing.Update);
			Assert.Equal("1girl, blind", Prompt(sanctum, "card_2"));
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public async Task AnEditedPromptOfAMinorStays(bool from)
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Kid", true), "rw-1");
			Assert.True((bool)Macros(sanctum)["card_0"]["minor"]);
			Edit(sanctum, "card_0", "1girl, twin braids, red coat");
			if (from)
				await Send(sanctum, Pawn("Kid", true), "rw-1", boomer_Existing.Update);
			else
				await Send(sanctum, Pawn("Other"), "rw-2", boomer_Existing.Ask, "rw-1");
			Assert.Equal("1girl, twin braids, red coat", Prompt(sanctum, "card_0"));
			Assert.Equal(Vera().Text(false), (string)Macros(sanctum)["card_0"]["game"]);
			// But what was written when they were an adult doesn't become theirs.
			await Send(sanctum, Pawn("Vera"), "rw-3");
			string macro = Macros(sanctum).Last().Key;
			Edit(sanctum, macro, "1girl, large breasts, something else");
			await Send(sanctum, Pawn("Other"), "rw-4", boomer_Existing.Ask, "rw-1", "rw-3");
			Assert.Equal(Vera().Text(false), Prompt(sanctum, macro));
			Assert.Equal(Vera().Text(false), (string)Macros(sanctum)[macro]["game"]);
			boomer_CardParts broken = Pawn("Vera", true);
			broken.Looks = null;
			await Send(sanctum, broken, "rw-3", boomer_Existing.Update);
			Assert.False(Macros(sanctum).ContainsKey(macro));
		}

		[Fact]
		public async Task APromptFromAnOlderVersionIsTheGames()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Vera"), "rw-1");
			sanctum.Storage["picture:macros"]["card_0"] = new JsonObject { ["label"] = "Vera", ["text"] = "1girl, old man" };
			await Send(sanctum, Pawn("Vera"), "rw-1", boomer_Existing.Update);
			Assert.Equal(Vera().Text(true), Prompt(sanctum, "card_0"));
		}

		[Fact]
		public async Task UnlinkedPeopleLeaveNoPrompt()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, Pawn("Vera"), "rw-1");
			((JsonObject)sanctum.Storage["sent"]).Remove("rw-1");
			await Send(sanctum, Pawn("Other"), "rw-2");
			Assert.Equal(new[] { "card_1" }, Macros(sanctum).Select(m => m.Key));

			// While an update is going on.
			sanctum.Meanwhile = body =>
			{
				if (body.Contains("storage.set") && body.Contains("picture:macros"))
					((JsonObject)sanctum.Storage["sent"]).Remove("rw-2");
			};
			boomer_CardParts changed = Pawn("Other");
			changed.Looks.Add("one-eyed");
			await Send(sanctum, changed, "rw-2", boomer_Existing.Update);
			Assert.Empty(Macros(sanctum));
		}

		// ---------- the portrait on the plugin's page ----------

		private static string[] Portraits(boomer_FakeSanctum sanctum) =>
			sanctum.Storage.Where(s => s.Value != null).Select(s => s.Key).Where(k => k.StartsWith("portrait:")).OrderBy(k => k).ToArray();

		private static boomer_CardParts WithPortrait(string name, params byte[] png)
		{
			boomer_CardParts parts = Pawn(name);
			parts.SmallPicture = png;
			return parts;
		}

		[Fact]
		public async Task ThePageGetsTheLastPortrait()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, WithPortrait("Vera", 1, 2, 3), "rw-1");
			await Send(sanctum, WithPortrait("Other", 9), "rw-2");
			Assert.Equal("AQID", (string)sanctum.Storage["portrait:card-0"]);
			await Send(sanctum, WithPortrait("Vera", 4), "rw-1", boomer_Existing.Update);
			Assert.Equal("BA==", (string)sanctum.Storage["portrait:card-0"]);
			// None this time, or one that is too large: the last one stays.
			await Send(sanctum, Pawn("Vera"), "rw-1", boomer_Existing.Update);
			await Send(sanctum, WithPortrait("Vera", new byte[30000]), "rw-1", boomer_Existing.Update);
			Assert.Equal("BA==", (string)sanctum.Storage["portrait:card-0"]);
			// A new card has its own.
			await Send(sanctum, WithPortrait("Vera", 5), "rw-1", boomer_Existing.New);
			Assert.Equal(new[] { "portrait:card-1", "portrait:card-2" }, Portraits(sanctum));
		}

		[Fact]
		public async Task AFullStorageCostsOnlyThePortrait()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			sanctum.Meanwhile = body =>
			{
				if (body.Contains("storage.set") && body.Contains("portrait:"))
					sanctum.FailAt = 0;
			};
			await Send(sanctum, WithPortrait("Vera", 1), "rw-1");
			Assert.Empty(Portraits(sanctum));
			Assert.Equal("card-0", (string)sanctum.Storage["sent"]["rw-1"]["card"]);
		}

		[Fact]
		public async Task UnlinkedMeanwhileLeavesNoPortrait()
		{
			using boomer_FakeSanctum sanctum = new boomer_FakeSanctum();
			await Send(sanctum, WithPortrait("Vera", 1), "rw-1");
			sanctum.Meanwhile = body =>
			{
				if (body.Contains("storage.set") && body.Contains("portrait:"))
					((JsonObject)sanctum.Storage["sent"]).Remove("rw-1");
			};
			await Send(sanctum, WithPortrait("Vera", 2), "rw-1", boomer_Existing.Update);
			Assert.Empty(Portraits(sanctum));
		}
	}
}
