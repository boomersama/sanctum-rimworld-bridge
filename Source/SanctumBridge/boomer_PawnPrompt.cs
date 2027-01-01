using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// Reads what <see cref="boomer_PictureTags"/> has tags for: what the game draws of a pawn, without the
	/// clothes, and what is lastingly different about the body.
	/// </summary>
	internal static class boomer_PawnPrompt
	{
		private const int Mature = 40, Old = 60;

		public static boomer_PictureTags Read(Pawn pawn)
		{
			boomer_PictureTags tags = new boomer_PictureTags();
			Gender gender = pawn.gender;
			tags.Add(Of(gender, "1boy", "1girl", "1other"));
			List<Gene> genes = ModsConfig.BiotechActive && pawn.genes != null
				? pawn.genes.GenesListForReading.Where(g => g.Active).ToList() : new List<Gene>();
			foreach (Gene gene in genes.Where(g => Shows(g.def)))
				tags.AddFeature(Names(gene.def), part => Has(pawn, part));
			// Fur has the color of the hair, and the game says that this is the color of the skin.
			if (genes.All(g => g.def.fur == null))
				tags.AddSkinColor(boomer_ColorNames.Name(pawn.story.SkinColor, true));
			Hair(pawn, genes, tags);
			Tattoo(pawn.style?.FaceTattoo, true, tags);
			Health(pawn, tags);

			// The prompt leaves the body out for anyone under 18. Here it isn't even read, and what
			// a scar or a prosthesis said about it goes.
			if (!boomer_LovinTab.IsAdult(pawn))
			{
				tags.KeepForEveryone();
				return tags;
			}
			Tattoo(pawn.style?.BodyTattoo, false, tags);
			if (pawn.story.bodyType == BodyTypeDefOf.Fat)
				tags.Add("fat", Of(gender, "fat man", "fat woman", null));
			else if (pawn.story.bodyType == BodyTypeDefOf.Hulk)
				tags.Add("muscular", Of(gender, "muscular male", "muscular female", null));
			else if (pawn.story.bodyType == BodyTypeDefOf.Thin)
				tags.Add("skinny");
			int age = pawn.ageTracker.AgeBiologicalYears;
			// Those who don't grow old don't look it.
			if (age >= Mature && genes.All(g => g.def.defName != "Ageless"))
				tags.Add(age >= Old ? "old" : null, age >= Old ? Of(gender, "old man", "old woman", null)
					: Of(gender, "mature male", "mature female", null));
			if (boomer_LovinTab.Cup(pawn) is int cup)
				tags.AddCup(cup);
			return tags;
		}

		private static string Of(Gender gender, string male, string female, string other) =>
			gender == Gender.Male ? male : gender == Gender.Female ? female : other;

		private static string Names(Def def) => def.defName + "\n" + def.label;

		private static List<string> Kinds(StyleItemDef style) => style.styleTags ?? new List<string>();

		private static bool Shows(GeneDef gene) => gene.HasDefinedGraphicProperties || gene.fur != null
			|| gene.endogeneCategory == EndogeneCategory.Ears || gene.endogeneCategory == EndogeneCategory.Nose
			|| gene.endogeneCategory == EndogeneCategory.Jaw || gene.endogeneCategory == EndogeneCategory.Hands
			|| gene.endogeneCategory == EndogeneCategory.Headbone
			|| gene.exclusionTags?.Any(t => t == "EyeColor" || t == "Tail") == true;

		private static void Hair(Pawn pawn, List<Gene> genes, boomer_PictureTags tags)
		{
			// Babies have hair on paper, but the game doesn't draw it yet.
			HairDef hair = pawn.DevelopmentalStage.Baby() ? null : pawn.story.hairDef;
			if (hair != null)
			{
				// Not when it was dyed over.
				Gene color = genes.FirstOrDefault(g => g.def.hairColorOverride != null && IsFrom(g.def, pawn.story.HairColor));
				if (color == null || !tags.AddNamedHairColor(Names(color.def)))
					tags.AddHairColor(boomer_ColorNames.Name(pawn.story.HairColor, false));
				tags.AddHairStyle(Names(hair), Kinds(hair));
			}
			BeardDef beard = pawn.style?.beardDef;
			if (beard != null && !beard.noGraphic && beard != BeardDefOf.NoBeard)
				tags.AddBeard(Names(beard), Kinds(beard));
		}

		/// <summary>The game makes a gene's color a bit lighter or darker for each pawn, and never very dark or bright.</summary>
		private static bool IsFrom(GeneDef gene, Color hair)
		{
			Color own = gene.hairColorOverride.Value;
			float Bright(float change) => (own * (1f + change)).ClampToValueRange(GeneTuning.HairColorValueRange).maxColorComponent;
			float bright = hair.maxColorComponent, scale = own.maxColorComponent > 0f ? bright / own.maxColorComponent : 1f;
			return bright > Bright(-gene.randomBrightnessFactor) - 0.01f && bright < Bright(gene.randomBrightnessFactor) + 0.01f
				&& Mathf.Abs(own.r * scale - hair.r) < 0.02f && Mathf.Abs(own.g * scale - hair.g) < 0.02f && Mathf.Abs(own.b * scale - hair.b) < 0.02f;
		}

		private static void Tattoo(TattooDef tattoo, bool face, boomer_PictureTags tags)
		{
			if (tattoo != null && !tattoo.noGraphic && tattoo != TattooDefOf.NoTattoo_Face && tattoo != TattooDefOf.NoTattoo_Body)
				tags.AddTattoo(Names(tattoo), face, Kinds(tattoo));
		}

		// ---------- the body's parts ----------

		private static bool Is(BodyPartRecord part, string word) =>
			boomer_Subjects.WordsOf(part.def.defName).ToLowerInvariant().Split(' ').Contains(word);

		/// <summary>True as well for a part the game doesn't have, such as a tail without Hediffs.</summary>
		private static bool Has(Pawn pawn, string word)
		{
			List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts.Where(p => Is(p, word)).ToList();
			return parts.Count == 0 || parts.Any(p => !pawn.health.hediffSet.PartIsMissing(p));
		}

		/// <summary>The first of these words that is what a part is, or what it is a part of.</summary>
		private static string Place(BodyPartRecord part, params string[] words)
		{
			for (; part != null; part = part.parent)
				if (words.FirstOrDefault(w => Is(part, w)) is { } word)
					return word;
			return null;
		}

		private static void Health(Pawn pawn, boomer_PictureTags tags)
		{
			HediffSet health = pawn.health.hediffSet;
			List<BodyPartRecord> scars = health.hediffs.Where(h => h is Hediff_Injury && h.Visible && h.IsPermanent() && h.Part != null
				&& (h.Part.depth != BodyPartDepth.Inside || Is(h.Part, "eye")) && !boomer_Subjects.IsPrivate(boomer_Subjects.WordsOf(h.Part.def.defName)))
				.Select(h => h.Part).ToList();
			foreach (BodyPartRecord part in scars)
				tags.Add(ScarOn(Place(part, "eye", "ear", "nose", "head", "neck", "shoulder", "arm", "hand", "leg", "foot", "torso")));
			if (scars.Count >= 5)
				tags.Add("multiple scars");

			List<string> gone = health.GetMissingPartsCommonAncestors()
				.Select(h => Is(h.Part, "eye") ? "eye" : h.Part.def.defName is "Shoulder" or "Arm" or "Hand" or "Leg" or "Foot" ? "limb" : null)
				.ToList();
			if (gone.Contains("limb"))
				tags.Add("amputee", "missing limb");
			if (gone.Contains("eye"))
				tags.Add(gone.Count(g => g == "eye") > 1 ? "blind" : "one-eyed");

			List<Hediff> made = health.hediffs.Where(h => h is Hediff_AddedPart && h.Visible && h.Part != null && IsMade(h.def)).ToList();
			foreach (IGrouping<string, Hediff> parts in made.Where(h => IsMachine(h.def))
				.GroupBy(h => Place(h.Part, "eye", "hand", "arm", "shoulder", "leg", "foot")))
				Machine(parts.Key == "shoulder" ? "arm" : parts.Key == "foot" ? "leg" : parts.Key, parts.Count() == 1, tags);
			foreach (Hediff part in made.Where(h => !IsMachine(h.def)))
			{
				string limb = Place(part.Part, "hand", "arm", "shoulder", "leg", "foot");
				if (limb != null)
					tags.Add("prosthesis", limb == "hand" ? "prosthetic hand" : limb != "leg" && limb != "foot" ? "prosthetic arm"
						: part.def.defName.Contains("Peg") ? "peg leg" : "prosthetic leg");
			}
		}

		private static string ScarOn(string place) => place switch
		{
			null => null,
			"eye" => "scar across eye",
			"head" => "scar on face",
			"foot" => "scar on leg",
			"torso" => "scar on chest",
			_ => "scar on " + place
		};

		private static void Machine(string limb, bool one, boomer_PictureTags tags)
		{
			if (limb == null)
				return;
			tags.Add(limb == "eye" ? one ? "mechanical eye" : "mechanical eyes"
				: one ? "single mechanical " + limb : "mechanical " + limb + "s");
			if (limb != "eye")
				tags.Add("cyborg");
		}

		/// <summary>Not one of flesh, that grew or was somebody's.</summary>
		private static bool IsMade(HediffDef part) =>
			!new[] { "Natural", "Flesh", "Tentacle" }.Any(part.defName.Contains);

		private static bool IsMachine(HediffDef part) => part.addedPartProps?.betterThanNatural == true;
	}
}
