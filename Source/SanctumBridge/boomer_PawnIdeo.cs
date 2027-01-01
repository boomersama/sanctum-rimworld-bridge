using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RimWorld;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// An ideoligion as <see cref="boomer_Beliefs"/>: what it's called, its precepts, and what it wants of
	/// roles, relics, weapons, apparel, xenotypes and animals. Only names, a line each, as all of it is
	/// in every chat. Nothing that changes from day to day, so Sanctum only gets news when there is some.
	/// Only on the game's own thread.
	/// </summary>
	internal static class boomer_PawnIdeo
	{
		/// <summary>What goes along, in this order, and what the line says.</summary>
		private static readonly (string Kind, Func<Precept, bool> Has, Func<Precept, string> Says)[] Sections =
		{
			("Precept", p => p.def.preceptClass == typeof(Precept), p => p.TipLabel),
			("Role", p => p is Precept_Role, p => Also(p.LabelCap, p.def.label)),
			("Relic", p => p is Precept_Relic, p => Also(p.LabelCap, ((Precept_Relic)p).ThingDef.label)),
			("Weapons", p => p is Precept_Weapon, p => Also(((Precept_Weapon)p).noble.LabelCap, "Noble".Translate())
				+ ", " + Also(((Precept_Weapon)p).despised.label, "Despised".Translate())),
			("Apparel", p => p is Precept_Apparel, p => Also(p.UIInfoFirstLine, p.UIInfoSecondLine)),
			("Xenotype", p => p is Precept_Xenotype && ModsConfig.BiotechActive, p => p.UIInfoFirstLine),
			("Animal", p => p is Precept_Animal, p => p.UIInfoFirstLine)
		};

		/// <summary>Whether there are ideoligions to speak of. Without the DLC or in classic mode there is one, and it's empty.</summary>
		public static bool Active => ModsConfig.IdeologyActive && Find.World != null && !Find.IdeoManager.classicMode;

		/// <summary>The same in every save of this world, and nothing to anyone else.</summary>
		public static string SourceOf(Ideo ideo) => "rw-" + Convert.ToHexString(
			SHA256.HashData(Encoding.UTF8.GetBytes(boomer_PawnCard.WorldId + "|ideo|" + ideo.id)), 0, 20).ToLowerInvariant();

		public static boomer_Beliefs Read(Ideo ideo)
		{
			boomer_Beliefs beliefs = new boomer_Beliefs
			{
				Source = SourceOf(ideo),
				Name = boomer_PawnCard.Label(ideo.name),
				Title = Line("Book", ideo.name),
				About = "boomer_SanctumBridge.Ideo.About".Translate(),
				Fluid = ideo.Fluid,
				Believers = PawnsFinder.All_AliveOrDead.Where(p => p.RaceProps.Humanlike && p.Ideo == ideo)
					.Select(boomer_PawnCard.SourceOf).ToHashSet()
			};
			Add(beliefs, "ideoligion", Line("Name", ideo.name));
			foreach ((string kind, Func<Precept, bool> has, Func<Precept, string> says) in Sections)
				foreach (Precept precept in ideo.PreceptsListForReading.Where(p => p.def.visible && has(p)))
				{
					// A mod's precept can break. The rest still goes out, and what Sanctum has of this one stays.
					bool own = kind == "Precept";
					string line = null, about = null;
					try
					{
						about = own ? boomer_PawnCard.Clean(precept.GetTip()) : precept.Description;
						line = Line(kind, says(precept));
					}
					catch (Exception e)
					{
						Log.WarningOnce("Sanctum Bridge: could not read the precept " + precept.def.defName + ": " + e,
							precept.def.shortHash ^ 0x5a4c);
					}
					Add(beliefs, own ? precept.def.defName : precept.def.defName + "_" + precept.Id, line,
						about, boomer_Subjects.WordsOf(precept.def.defName) + " " + boomer_Subjects.WordsOf(precept.def.issue?.defName));
					beliefs.Precepts += own ? 1 : 0;
				}
			return beliefs;
		}

		/// <param name="about">What it means. That and its name in the code only tell whether it's about sex.</param>
		private static void Add(boomer_Beliefs beliefs, string id, string line, string about = "", string words = "") =>
			beliefs.All.Add(new boomer_Belief
			{
				Id = string.Concat(id.Where(c => !char.IsWhiteSpace(c))),
				Title = line,
				Text = line,
				Explicit = boomer_Subjects.IsSex(line + "\n" + about) || boomer_Subjects.IsSex(words)
			});

		/// <summary>"Relic: The Ignoble Cube (persona core)". The names go in after the translation, which would read marks in them.</summary>
		private static string Line(string kind, string says) =>
			("boomer_SanctumBridge.Ideo." + kind).Translate("\u0001").Resolve().Replace("\u0001", boomer_PawnCard.Label(says).CapitalizeFirst());

		/// <summary>A name, and in brackets what it is, unless the name says so.</summary>
		public static string Also(string name, string what) => what.NullOrEmpty() || name.EqualsIgnoreCase(what)
			? name : name + " (" + what.UncapitalizeFirst() + ")";
	}
}
