using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RimWorld;
using Verse;

namespace SanctumBridge
{
	/// <summary>
	/// An ideoligion as <see cref="Beliefs"/>: what its page in the game says, in the page's order,
	/// with the text of each tooltip. No names of people, and nothing that changes from day to day,
	/// so that Sanctum only gets news when the ideoligion changed. Only on the game's own thread.
	/// </summary>
	internal static class PawnIdeo
	{
		/// <summary>What is on the page, by section. The rest the game doesn't show either.</summary>
		private static readonly (string Kind, Func<Type, bool> Has)[] Sections =
		{
			("Precept", t => t == typeof(Precept)),
			("Role", typeof(Precept_Role).IsAssignableFrom),
			("Ritual", t => t == typeof(Precept_Ritual)),
			("Building", t => t == typeof(Precept_Building) || t == typeof(Precept_RitualSeat)),
			("Relic", t => t == typeof(Precept_Relic)),
			("Weapons", t => t == typeof(Precept_Weapon)),
			("Animal", t => t == typeof(Precept_Animal)),
			("Xenotype", t => ModsConfig.BiotechActive && t == typeof(Precept_Xenotype)),
			("Apparel", t => t == typeof(Precept_Apparel))
		};

		/// <summary>Whether there are ideoligions to speak of. Without the DLC or in classic mode there is one, and it's empty.</summary>
		public static bool Active => ModsConfig.IdeologyActive && Find.World != null && !Find.IdeoManager.classicMode;

		/// <summary>The same in every save of this world, and nothing to anyone else.</summary>
		public static string SourceOf(Ideo ideo) => "rw-" + Convert.ToHexString(
			SHA256.HashData(Encoding.UTF8.GetBytes(PawnCard.WorldId + "|ideo|" + ideo.id)), 0, 20).ToLowerInvariant();

		public static Beliefs Read(Ideo ideo)
		{
			Beliefs beliefs = new Beliefs
			{
				Source = SourceOf(ideo),
				Name = PawnCard.Label(ideo.name),
				Title = Title("Book", PawnCard.Label(ideo.name)),
				About = "BLSanctumBridge.Ideo.About".Translate(),
				Fluid = ideo.Fluid,
				Believers = PawnsFinder.All_AliveOrDead.Where(p => p.RaceProps.Humanlike && p.Ideo == ideo)
					.Select(PawnCard.SourceOf).ToHashSet()
			};
			Add(beliefs, "ideoligion", Named(ideo.name, Kind("Ideoligion")), Overview(ideo));
			if (!ideo.description.NullOrEmpty())
				Add(beliefs, "description", Named(ideo.name, Kind("Description")), PawnCard.Clean(ideo.description));
			foreach (MemeDef meme in ideo.memes.Where(m => m.category == MemeCategory.Structure))
				Add(beliefs, meme.defName, Named(meme.LabelCap, Kind("Structure")), Tip(meme.description), Words(meme));
			foreach (MemeDef meme in ideo.memes.Where(m => m.category != MemeCategory.Structure))
			{
				Add(beliefs, meme.defName, Named(meme.LabelCap, Kind("Meme")), Tip(meme.description), Words(meme));
				beliefs.Memes++;
			}
			HashSet<string> hints = new[] { "RoleAssignmentTip", "RelicTip" }
				.SelectMany(key => PawnCard.Clean(key.Translate().Resolve()).Split('\n')).Select(CardText.Label)
				.Concat(new[] { "DevelopmentPoints", "UnlockedByMeme" }.Select(key => CardText.Label(PawnCard.Clean(key.Translate()))))
				.Where(line => line.Length > 0).ToHashSet();
			foreach ((string kind, Func<Type, bool> has) in Sections)
				foreach (Precept precept in ideo.PreceptsListForReading.Where(p => p.def.visible && has(p.def.preceptClass)))
				{
					// A mod's precept can break. The rest still goes out, and what Sanctum has of this one stays.
					string id = kind == "Precept" ? precept.def.defName : precept.def.defName + "_" + precept.Id;
					string title = null, text = null;
					try
					{
						title = Named(Head(precept), Kind(kind) + More(precept));
						text = Tip(TextOf(precept), hints.Contains);
					}
					catch (Exception e)
					{
						Log.WarningOnce("[BL] Sanctum Bridge: could not read the precept " + precept.def.defName + ": " + e,
							precept.def.shortHash ^ 0x5a4c);
					}
					Add(beliefs, id, title, text, Words(precept.def) + " " + Words(precept.def.issue));
					beliefs.Precepts++;
				}
			return beliefs;
		}

		private static string Words(Def def) => Subjects.WordsOf(def?.defName);

		private static void Add(Beliefs beliefs, string id, string title, string text, string words = "")
		{
			bool sex = Subjects.IsSex(title + "\n" + text) || Subjects.IsSex(words);
			beliefs.All.Add(new Belief
			{
				Id = string.Concat(id.Where(c => !char.IsWhiteSpace(c))),
				Title = title,
				Text = title == null ? null : text.NullOrEmpty() ? title : title + "\n" + text,
				Explicit = sex
			});
		}

		private static string Kind(string kind) => ("BLSanctumBridge.Ideo." + kind).Translate();

		/// <summary>"Cannibalism: Abhorrent (precept)".</summary>
		private static string Named(string name, string kind) => Title("Named", PawnCard.Label(name).CapitalizeFirst(), kind);

		/// <summary>The names go in after the translation, which would read marks in them.</summary>
		private static string Title(string key, string name, string kind = "") =>
			("BLSanctumBridge.Ideo." + key).Translate("\u0001", "\u0002").Resolve().Replace("\u0001", name).Replace("\u0002", kind);

		private static string Tip(string tip, Func<string, bool> leaveOut = null) =>
			string.Join("\n", CardText.Sections(PawnCard.Clean(tip), leaveOut));

		private static string Overview(Ideo ideo)
		{
			List<string> lines = new List<string>
			{
				Title("Members", PawnCard.Label(ideo.MemberNamePlural).CapitalizeFirst())
			};
			if (ideo.culture != null)
				lines.Add(Title("Culture", PawnCard.Label(ideo.culture.LabelCap)));
			if (ideo.foundation is IdeoFoundation_Deity { DeitiesListForReading: { Count: > 0 } deities })
				lines.Add(Title("Deities", string.Join("; ", deities.Select(d => PawnCard.Label(d.name) + " ("
					+ string.Join(", ", new[] { PawnCard.Label(d.type), d.gender == Gender.None ? "" : d.gender.GetLabel() }
						.Where(part => part.Length > 0)) + ")"))));
			return string.Join("\n", lines);
		}

		/// <summary>What a precept is called on the page.</summary>
		private static string Head(Precept precept) => precept switch
		{
			Precept_Ritual ritual => ritual.TipLabel.Split('\n')[0],
			Precept_Role role => role.LabelCap,
			Precept_Building building => building.LabelCap,
			Precept_Relic relic => relic.LabelCap,
			Precept_Weapon weapon => weapon.UIInfoFirstLine + ", " + weapon.UIInfoSecondLine,
			Precept_Apparel apparel => apparel.UIInfoFirstLine + ", " + apparel.UIInfoSecondLine,
			Precept_Animal or Precept_Xenotype => precept.UIInfoFirstLine,
			Precept_ThingDef thing => thing.UIInfoSecondLine,
			_ => precept.TipLabel
		};

		/// <summary>What the page has under that, such as the kind of ritual and when it is.</summary>
		private static string More(Precept precept)
		{
			IEnumerable<string> more = precept switch
			{
				Precept_Ritual ritual => ritual.TipLabel.Split('\n').Skip(1),
				Precept_Role role => new[] { role.def.LabelCap.ToString() },
				Precept_Building building => new[] { building.ThingDef.LabelCap.ToString() },
				Precept_Relic relic => new[] { relic.ThingDef.LabelCap.ToString() },
				_ => Array.Empty<string>()
			};
			return string.Concat(more.Select(PawnCard.Label).Where(m => m.Length > 0).Select(m => ", " + m.UncapitalizeFirst()));
		}

		/// <summary>The tooltip, without what is only about building or starting it.</summary>
		private static string TextOf(Precept precept)
		{
			switch (precept)
			{
				case Precept_Building building:
					return building.ThingDef.description ?? building.Description;
				case Precept_Ritual ritual:
					string tip = ritual.TipMainPart();
					// First comes a warning, for as long as it was held a short time ago.
					int warning = ritual.RepeatPenaltyActive ? tip.IndexOf("</color>", StringComparison.Ordinal) : -1;
					return warning < 0 ? tip : tip.Substring(warning + "</color>".Length);
				default:
					return precept.GetTip();
			}
		}
	}
}
