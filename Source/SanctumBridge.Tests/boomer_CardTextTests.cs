using System.Text.Json.Nodes;
using Xunit;

namespace boomer_SanctumBridge.Tests
{
	public class boomer_CardTextTests
	{
		[Theory]
		[InlineData(null, "")]
		[InlineData("  a\r\nb\rc  ", "a\nb\nc")]
		[InlineData("a\u0000b\u0007c\ue000d\u007f", "abcd")]
		[InlineData("whole \ud83d\ude00", "whole \ud83d\ude00")]
		public void Tidies(string text, string expected) => Assert.Equal(expected, boomer_CardText.Tidy(text));

		[Fact]
		public void MendsHalvesOfCharacters() =>
			Assert.Equal("half \ufffd done", boomer_CardText.Tidy("half \ud83d done"));

		[Theory]
		[InlineData("{{user}}", "user")]
		[InlineData("{{char::description}}\n{% raw %} {# x #} \\{", "char::description\n% raw % # x # \\")]
		[InlineData("{\u0001{char}\ue004}", "char")]
		public void ValuesNeverRun(string text, string expected) => Assert.Equal(expected, boomer_CardText.Plain(text));

		[Fact]
		public void LabelsHaveNoBracesAndNoLineBreaks() =>
			Assert.Equal("Vera setvar::a::b Doc", boomer_CardText.Label(" Vera\n{{setvar::a::b}}\tDoc "));

		[Fact]
		public void ATooltipInAFewLines()
		{
			const string Tip = "Carriers never need sleep\nand rest.\n\nRequires: Hemogenic\n\nComplexity: +1\nMetabolism: -4\n\n"
				+ "Effects:\n  - Pain x50%\n  -  Move speed +0.2\n\nImmune to:\n  - Flu\n\nEmpty:\n\nNoble:\nRevolver, Knife\n\nA hint";
			Assert.Equal(new[] { "Carriers never need sleep. and rest. Requires: Hemogenic. A hint.",
				"Effects: Pain x50%, Move speed +0.2", "Noble: Revolver, Knife" },
				boomer_CardText.Sections(Tip, line => line == "Immune to" || line.StartsWith("Complexity:") || line.StartsWith("Metabolism:")));
			Assert.Empty(boomer_CardText.Sections(null));
			Assert.Equal(new[] { "Effects: Never fights, Never breaks..., Never flees" },
				boomer_CardText.Sections("Effects:\n - Never fights.\n - Never breaks...\n - Never flees."));
			Assert.Equal(new[] { "Effects: b" }, boomer_CardText.Sections("Effects:\n - {{a}}\n - b", line => line == "a"));
		}

		[Fact]
		public void AMinorsCardSaysLess()
		{
			boomer_CardParts parts = new boomer_CardParts();
			parts.AddLabel("name", "Vera");
			parts.AddField("age", "30");
			parts.AddEither("genes", "Genes", "Tail: Has a tail.\nLibido: Lovin'.", "Tail: Has a tail.");
			parts.AddEither("xenotype", "Xenotype", "Something for adults", "");
			static string Genes(JsonObject card) => card["data"]["extensions"]["sanctum"]["custom_fields"].ToJsonString();
			JsonObject card = parts.ToCard(), kid = parts.ToCard();
			boomer_CardHistory history = parts.History();
			Assert.Contains("Libido", Genes(card));
			Assert.Contains("for adults", Genes(card));
			// The age was changed in Sanctum. The other card stays as it is.
			kid["data"]["extensions"]["sanctum"]["fields"]["age"] = "16";
			parts.Update(kid, parts.History());
			Assert.Contains("Has a tail.", Genes(kid));
			Assert.DoesNotContain("Libido", Genes(kid));
			Assert.DoesNotContain("for adults", Genes(kid));
			Assert.False(parts.Update(card, history).Any);
			boomer_CardParts minor = new boomer_CardParts { Minor = true };
			minor.AddLabel("name", "Kit");
			minor.AddEither("genes", "Genes", "Libido: Lovin'.", "");
			Assert.DoesNotContain("Libido", minor.ToCard().ToJsonString());
		}
	}
}
