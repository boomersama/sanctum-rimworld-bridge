using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>The rows of a pawn's Social tab, picked and sorted as SocialCardUtility does it.</summary>
	internal static class boomer_PawnSocial
	{
		public static List<boomer_Relationships.boomer_Person> Read(Pawn pawn)
		{
			// The game reuses this list.
			List<Pawn> near = SocialCardUtility.PawnsForSocialInfo(pawn).ToList();
			return pawn.relations.RelatedPawns.Where(p => IsShown(p, pawn)).Union(near)
				.Select(p => (Pawn: p, Relations: pawn.GetRelations(p).OrderByDescending(r => r.importance).ToList(),
					Opinion: pawn.relations.OpinionOf(p)))
				.OrderByDescending(e => e.Relations.Count > 0 ? e.Relations[0].importance : float.MinValue)
				.ThenByDescending(e => e.Opinion).ThenBy(e => e.Pawn.thingIDNumber)
				.Select(e => Row(pawn, e.Pawn, e.Relations, e.Opinion)).ToList();
		}

		/// <summary>Not those the player has never seen, and no animals without a name of their own.</summary>
		private static bool IsShown(Pawn other, Pawn pawn) =>
			!(other.RaceProps.Animal && other.Dead && other.Corpse == null) && other.Name != null && !other.Name.Numerical
			&& !other.relations.hidePawnRelations && !pawn.relations.hidePawnRelations && other.relations.everSeenByPlayer;

		private static boomer_Relationships.boomer_Person Row(Pawn pawn, Pawn other, List<PawnRelationDef> relations, int opinion)
		{
			// Animals have none, and no one has one of them.
			bool opinions = other.RaceProps.Humanlike;
			return new boomer_Relationships.boomer_Person
			{
				Source = boomer_PawnCard.SourceOf(other),
				IsMinor = other.RaceProps.Humanlike && !boomer_LovinTab.IsAdult(other),
				Name = boomer_PawnCard.Label(other.Name?.ToStringFull ?? other.LabelCapNoCount),
				Relation = boomer_PawnCard.Clean(Relation(other, relations, opinion)),
				Family = boomer_PawnCard.Clean(Relation(other, relations.Where(r => !IsLove(r, other)).ToList(), opinion)),
				Opinion = opinions ? opinion.ToStringWithSign() : "",
				Theirs = opinions ? other.relations.OpinionOf(pawn).ToStringWithSign() : "",
				Status = boomer_PawnCard.Clean(SocialCardUtility.GetPawnSituationLabel(other, pawn))
			};
		}

		private static string Relation(Pawn other, List<PawnRelationDef> relations, int opinion) => relations.Count > 0
			? string.Join(", ", relations.Select(r => r.GetGenderSpecificLabel(other))).CapitalizeFirst()
			: (opinion < -20 ? "Rival" : opinion > 20 ? "Friend" : "Acquaintance").Translate().ToString();

		/// <summary>The game's own, and what other mods add, going by its name.</summary>
		private static bool IsLove(PawnRelationDef relation, Pawn other)
		{
			string name = boomer_Subjects.WordsOf(relation.defName), label = relation.GetGenderSpecificLabel(other);
			return LovePartnerRelationUtility.IsLovePartnerRelation(relation)
				|| LovePartnerRelationUtility.IsExLovePartnerRelation(relation)
				|| boomer_Subjects.IsRomance(name, label) || boomer_Subjects.IsSex(name) || boomer_Subjects.IsSex(label);
		}
	}
}
