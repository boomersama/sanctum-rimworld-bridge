using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// What is lastingly different about a body: scars, missing parts, implants, and conditions that
	/// don't heal by themselves. A flu or a fresh wound says nothing about who someone is.
	/// </summary>
	internal static class boomer_PawnHealth
	{
		/// <summary>Lasting ones that nothing in their def says so of.</summary>
		private static readonly HashSet<string> Unmarked = new HashSet<string>
			{ "TraumaSavant", "ChemicalDamageModerate", "ChemicalDamageSevere", "Cirrhosis" };

		private static readonly HashSet<string> Reproductive = new HashSet<string>
			{ "Sterilized", "Vasectomy", "TubalLigation", "ImplantedIUD" };

		/// <summary>
		/// Each part of the body with what is up with it, in the order of the Health tab.
		/// </summary>
		/// <param name="intimate">What is about private parts, sex or having children, instead of the rest.</param>
		public static IEnumerable<(string Part, IEnumerable<string> What)> Read(Pawn pawn, bool intimate) =>
			// A hand that went with the arm isn't in that list, nor what an artificial part has replaced.
			pawn.health.hediffSet.GetMissingPartsCommonAncestors()
				.Concat(pawn.health.hediffSet.hediffs.Where(h => h.Visible && IsLasting(h)))
				.Where(h => IsIntimate(h) == intimate)
				.GroupBy(h => h.Part)
				.OrderByDescending(g => g.Key == null).ThenByDescending(g => g.Key?.height)
				.ThenByDescending(g => g.Key?.coverageAbsWithChildren)
				.Select(g => (g.Key?.LabelCap ?? "WholeBody".Translate().ToString(), g.Select(LabelOf)));

		private static bool IsLasting(Hediff hediff) => !(hediff is Hediff_MissingPart)
			&& (hediff.IsPermanent() || hediff.def.chronic || hediff.def.countsAsAddedPartOrImplant
				|| hediff is Hediff_Implant || hediff is Hediff_Level
				|| Unmarked.Contains(hediff.def.defName) || Reproductive.Contains(hediff.def.defName));

		private static bool IsIntimate(Hediff hediff)
		{
			if (Reproductive.Contains(hediff.def.defName))
				return true;
			for (BodyPartRecord part = hediff.Part; part != null; part = part.parent)
				if (boomer_Subjects.IsPrivate(boomer_Subjects.WordsOf(part.def.defName)) || boomer_Subjects.IsPrivate(part.Label))
					return true;
			return boomer_Subjects.IsSex(boomer_Subjects.WordsOf(hediff.def.defName) + "\n" + hediff.Label + "\n" + hediff.def.description);
		}

		/// <summary>As the Health tab has it, but without what passes: a fresh wound, or being tended.</summary>
		private static string LabelOf(Hediff hediff)
		{
			if (hediff is Hediff_Injury || hediff is Hediff_Level)
				return hediff.LabelCap;
			string stage = hediff is Hediff_MissingPart ? null : hediff.CurStage?.label;
			return hediff.LabelBaseCap + (stage.NullOrEmpty() ? "" : " (" + stage + ")");
		}
	}
}
