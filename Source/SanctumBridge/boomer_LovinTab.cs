using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// The lines of the Lovin' tab, while Lovin' is there. The bridge doesn't need that mod,
	/// so it finds its code by name. Adults only: see <see cref="IsAdult"/>.
	/// </summary>
	internal static class boomer_LovinTab
	{
		public const int MinimumAge = 18;

		/// <summary>
		/// The mod has the same rule, and goes by biological age. A card shows both ages, so here
		/// both count: someone grown in a vat can be 20 and 5 at once.
		/// </summary>
		public static bool IsAdult(Pawn pawn) => pawn.DevelopmentalStage.Adult()
			&& pawn.ageTracker.AgeBiologicalYears >= MinimumAge
			&& pawn.ageTracker.AgeChronologicalYears >= MinimumAge;

		/// <summary>
		/// Every line that says something, as the key of its field and a text or a whole number. So
		/// no zeros and no "none". Romantic traits are with the other traits. Only the people whose
		/// tab the player can open: the mod knows this of visitors and enemies too, but doesn't show it.
		/// </summary>
		public static IEnumerable<(string Key, object Value)> Read(Pawn pawn)
		{
			if (!IsKnown(pawn))
				return Enumerable.Empty<(string, object)>();
			object profile = Call("CompLovin", "ProfileOf", pawn);
			return profile == null ? Enumerable.Empty<(string, object)>()
				: Measurements(pawn).Concat(Preferences(pawn, profile)).Concat(History(profile))
					.Where(l => !(l.Value is int number ? number == 0 : ((string)l.Value).NullOrEmpty()))
					.Select(l => (boomer_CardParts.AdultsOnly + l.Key, l.Value));
		}

		private static bool IsKnown(Pawn pawn) => IsAdult(pawn) && (pawn.IsColonist || pawn.IsSlaveOfColony || pawn.IsPrisonerOfColony)
			&& ModLister.GetActiveModWithIdentifier("boomer.Lovin", ignorePostfix: true) != null;

		/// <summary>From 0, an AA, to 10, a J. Null without breasts, and for everyone the tab isn't for.</summary>
		public static int? Cup(Pawn pawn)
		{
			if (!IsKnown(pawn))
				return null;
			object[] args = { pawn, Enum.Parse(TypeOf("Feature"), "Breasts"), 0f };
			return (bool)Call("Measurements", "TryGet", args) ? (int)Call("Measurements", "Cup", args[2]) : (int?)null;
		}

		private static IEnumerable<(string Key, object Value)> Measurements(Pawn pawn)
		{
			foreach (string feature in new[] { "Penis", "Vagina", "Breasts" })
			{
				object kind = Enum.Parse(TypeOf("Feature"), feature);
				object[] args = { pawn, kind, 0f };
				if ((bool)Call("Measurements", "TryGet", args))
					yield return (feature.ToLowerInvariant(), Call("Measurements", "Label", kind, args[2]));
			}
		}

		private static IEnumerable<(string Key, object Value)> Preferences(Pawn pawn, object profile)
		{
			if ((bool)Call("HeroMode", "IsHero", pawn))
				yield return ("hero", "Yes".Translate().ToString());
			yield return ("attracted_to", Call("Attraction", "Label", pawn));
			yield return ("sexual_preference", ((Def)Get(profile, "preference"))?.label);
		}

		private static IEnumerable<(string Key, object Value)> History(object profile)
		{
			yield return ("lovers", Get(profile, "Lovers"));
			yield return ("times", Get(profile, "TimesLovin"));
			foreach (string act in new[] { "Vaginal", "Oral", "Anal" })
			{
				object kind = Enum.Parse(TypeOf("SexAct"), act);
				foreach (bool gave in new[] { true, false })
					yield return ((gave ? "gave_" : "received_") + act.ToLowerInvariant(),
						Call(profile.GetType(), profile, "Times", kind, gave));
			}
			yield return ("masturbation", Get(profile, "masturbation"));
		}

		// ---------- the other mod's code ----------

		private static Type TypeOf(string name) => Member(GenTypes.GetTypeInAnyAssembly("boomer_Lovin.boomer_" + name));

		private static object Call(string type, string method, params object[] args) => Call(TypeOf(type), null, method, args);

		/// <summary>The method that takes these. The other mod can have more of that name.</summary>
		private static object Call(Type type, object of, string method, params object[] args) =>
			Member(AccessTools.FindIncludingBaseTypes(type, t => AccessTools.GetDeclaredMethods(t).FirstOrDefault(m =>
				m.Name == method && m.IsStatic == (of == null) && !m.IsGenericMethodDefinition && Takes(m.GetParameters(), args)))).Invoke(of, args);

		private static bool Takes(ParameterInfo[] wanted, object[] args) => wanted.Length == args.Length
			&& wanted.Zip(args, (w, arg) => (w.ParameterType.IsByRef ? w.ParameterType.GetElementType() : w.ParameterType).IsInstanceOfType(arg))
				.All(fits => fits);

		/// <summary>A property or a field.</summary>
		private static object Get(object of, string name) => AccessTools.Property(of.GetType(), name) is { } property
			? property.GetValue(of) : Member(AccessTools.Field(of.GetType(), name)).GetValue(of);

		/// <summary>When the other mod has changed, the log should say so. The card goes out without these lines.</summary>
		private static T Member<T>(T found) where T : class =>
			found ?? throw new MissingMemberException("This version of Lovin' works in a way the bridge doesn't know.");
	}
}
