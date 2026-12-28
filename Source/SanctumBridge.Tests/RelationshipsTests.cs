using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using SanctumBridge;
using Xunit;

namespace SanctumBridge.Tests
{
	public class RelationshipsTests
	{
		private static readonly string[] Columns = { "Name", "Relationship", Relationships.Someone + "'s opinion of them",
			"Their opinion of " + Relationships.Someone, "Status" };

		private const string Top = "| Name | Relationship | {{char}}'s opinion of them | Their opinion of {{char}} |\n| - | - | - | - |";

		private static Relationships.Person Person(string source, string name, string relation, string family = null,
			string status = "") => new Relationships.Person
			{
				Source = source, Name = name, Relation = relation, Family = family ?? relation, Opinion = "+45", Theirs = "-7", Status = status
			};

		private static Relationships.Person Wife => Person("rw-2", "Ann 'Red' Lee", "Wife, cousin", "Cousin");

		private static CardParts Pawn(params Relationships.Person[] people)
		{
			CardParts parts = new CardParts { ShortName = "Vera" };
			parts.AddLabel("name", "Vera Stone");
			parts.AddField("age", "34");
			parts.AddRelationships("Relationships", new Relationships(Columns, people));
			return parts;
		}

		private static JsonArray Fields(JsonObject card) => card["data"]["extensions"]["sanctum"]["custom_fields"] as JsonArray;

		private static string Table(JsonObject card) =>
			(string)Fields(card)?.SingleOrDefault(f => (string)f["key"] == "relationships")?["value"];

		private static void SetTable(JsonObject card, string text) =>
			Fields(card).Single(f => (string)f["key"] == "relationships")["value"] = text;

		[Fact]
		public void ATableWithTheColumnsOfTheSocialTab()
		{
			Assert.Equal(Top + "\n| Ann 'Red' Lee | Wife, cousin | +45 | -7 |\n| Bo | Rival | +45 | -7 |",
				Table(Pawn(Wife, Person("rw-3", "Bo", "Rival")).ToCard()));
			Assert.Equal("| Name | Relationship | {{char}}'s opinion of them | Their opinion of {{char}} | Status |\n| - | - | - | - | - |"
				+ "\n| Ann | Friend | +45 | -7 |  |\n| Bo | Brother | +45 | -7 | Dead |",
				Table(Pawn(Person("rw-2", "Ann", "Friend"), Person("rw-3", "Bo", "Brother", status: "Dead")).ToCard()));
			Assert.Null(Table(Pawn().ToCard()));
		}

		[Fact]
		public void NothingFromTheGameRunsOrBreaksTheTable()
		{
			string row = Table(Pawn(Person("rw-2", "A|b\n{{user::age}} {% x %}", "Fri\uffFCend")).ToCard()).Split('\n')[2];
			Assert.Equal("| A\\|b user::age % x % | Fri\ufffcend | +45 | -7 |", row);
		}

		[Fact]
		public void ALongTableEndsWithAWholeRow()
		{
			string table = Table(Pawn(Enumerable.Range(0, 2000).Select(n => Person("rw-" + n, "Someone " + n, "Friend")).ToArray()).ToCard());
			Assert.InRange(table.Length, 19000, 20000);
			Assert.EndsWith("| +45 | -7 |", table);
		}

		[Fact]
		public void NoLoversWhenEitherIsUnder18()
		{
			CardParts parts = Pawn(Wife);
			parts.Relationships.Minors = new HashSet<string> { "rw-2" };
			Assert.Contains("| Cousin |", parts.Relationships.Table());
			parts.Relationships.Minors = new HashSet<string> { "rw-9" };
			Assert.Contains("| Wife, cousin |", parts.Relationships.Table());
			parts.Relationships.Minor = true;
			Assert.DoesNotContain("Wife", parts.Relationships.Table());
		}

		[Fact]
		public void EditsStayUnlessALoverHasToGo()
		{
			JsonObject card = Pawn(Wife).ToCard();
			CardHistory history = Pawn(Wife).History();
			SetTable(card, "Mine, with a Wife");
			Assert.Contains("custom.relationships", Pawn(Wife, Person("rw-3", "Bo", "Rival")).Update(card, history).Kept);
			Assert.Equal("Mine, with a Wife", Table(card));
			// Written on the card: not an adult.
			card["data"]["extensions"]["sanctum"]["fields"]["age"] = "17";
			Assert.DoesNotContain("custom.relationships", Pawn(Wife).Update(card, history).Kept);
			Assert.Equal(Top + "\n| Ann 'Red' Lee | Cousin | +45 | -7 |", Table(card));
			// Deleted stays deleted.
			Fields(card).Clear();
			Pawn(Wife).Update(card, history);
			Assert.Null(Table(card));
		}

		[Fact]
		public void NoOneLeftTakesTheFieldOff()
		{
			JsonObject card = Pawn(Wife).ToCard();
			Pawn().Update(card, Pawn(Wife).History());
			Assert.Null(Table(card));
		}

		[Fact]
		public async Task APersonaSaysUser()
		{
			using FakeSanctum sanctum = new FakeSanctum();
			await Bridge.Send(sanctum.Port, Pawn(Wife), null, "rw-1", "Ash", Existing.Update);
			sanctum.Cards["persona-0"] = sanctum.Cards["card-0"].DeepClone().AsObject();
			sanctum.Pictures["persona-0"] = sanctum.Pictures["card-0"];
			sanctum.Personas.Add("persona-0");
			await Bridge.Send(sanctum.Port, Pawn(Wife), null, "rw-1", "Ash", Existing.Update);
			Assert.Equal(Top, string.Join("\n", Table(sanctum.Cards["card-0"]).Split('\n').Take(2)));
			Assert.StartsWith("| Name | Relationship | {{user}}'s opinion of them | Their opinion of {{user}} |", Table(sanctum.Cards["persona-0"]));
			Assert.Empty((await Bridge.Send(sanctum.Port, Pawn(Wife), null, "rw-1", "Ash", Existing.Update)).Kept);
		}

		[Fact]
		public async Task ALoverWhoseCardSaysUnder18()
		{
			using FakeSanctum sanctum = new FakeSanctum();
			CardParts ann = new CardParts { ShortName = "Ann" };
			ann.AddLabel("name", "Ann Lee");
			ann.AddField("age", "30");
			await Bridge.Send(sanctum.Port, ann, null, "rw-2", "Ash", Existing.Update);
			await Bridge.Send(sanctum.Port, Pawn(Wife), null, "rw-1", "Ash", Existing.Update);
			Assert.Contains("Wife", Table(sanctum.Cards["card-1"]));
			sanctum.Cards["card-0"]["data"]["extensions"]["sanctum"]["fields"]["age"] = "16";
			await Bridge.Send(sanctum.Port, Pawn(Wife), null, "rw-1", "Ash", Existing.Update);
			Assert.Contains("| Cousin |", Table(sanctum.Cards["card-1"]));
		}
	}
}
