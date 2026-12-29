using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace SanctumBridge
{
	/// <summary>
	/// The button on the Ideoligion tab, and what keeps an exported ideoligion up to date after that:
	/// at once when one is reformed, and otherwise when a game is loaded and once a day. That second part
	/// is quiet when Sanctum isn't there, and asks Sanctum which ones to send, so nothing is in the save.
	/// <see cref="PawnLogs"/> calls it, as the save has that one already.
	/// </summary>
	internal static class SendIdeo
	{
		private static bool due;

		/// <summary>What was exported goes out again, as soon as nothing else is on its way.</summary>
		public static void Due() => due = true;

		public static void Tick()
		{
			if (GenTicks.TicksGame % GenDate.TicksPerDay == GenDate.TicksPerDay / 2)
				due = true;
		}

		/// <summary>Every frame, also while the game is paused, as it is when a fluid ideoligion is reformed.</summary>
		public static void Update()
		{
			if (!due || SendPawn.Busy)
				return;
			due = false;
			if (PawnIdeo.Active)
				_ = SendPawn.Run(Sync, null);
		}

		private static async Task Sync()
		{
			int port = SanctumBridgeMod.Settings.port;
			Game game = Current.Game;
			try
			{
				HashSet<string> known = await Task.Run(() => IdeoBridge.Known(port));
				// The player can have left for the menu meanwhile.
				if (known.Count == 0 || Current.Game != game || !PawnIdeo.Active)
					return;
				List<Beliefs> all = Find.IdeoManager.IdeosListForReading.Where(i => known.Contains(PawnIdeo.SourceOf(i)))
					.Select(PawnIdeo.Read).ToList();
				foreach (Beliefs beliefs in all)
					if (await Task.Run(() => IdeoBridge.Send(port, beliefs, false)) is { Changes: { Any: true } } sent
						&& Current.Game == game)
						Messages.Message(Text(beliefs, sent), MessageTypeDefOf.SilentInput, false);
			}
			catch (SanctumException e)
			{
				// Sanctum or the plugin is mostly just off. The next time, everything there is by then goes out.
				if (e.Problem == Problem.Refused)
					Log.Warning("[BL] Sanctum Bridge: could not update an ideoligion: " + e.Message);
			}
		}

		public static void Clicked(Ideo ideo) => _ = SendPawn.Run(async () =>
		{
			int port = SanctumBridgeMod.Settings.port;
			Beliefs beliefs = PawnIdeo.Read(ideo);
			try
			{
				Exported sent = await Task.Run(() => IdeoBridge.Send(port, beliefs, true));
				string text = Text(beliefs, sent);
				if (sent.Cards > 0)
					text += " " + (sent.Cards == 1 ? "BLSanctumBridge.Ideo.Card" : "BLSanctumBridge.Ideo.Cards").Translate(sent.Cards);
				Messages.Message(text, MessageTypeDefOf.TaskCompletion, false);
			}
			catch (SanctumException e)
			{
				Messages.Message("BLSanctumBridge.NotSent".Translate(PawnCard.Label(ideo.name), e.Text(port)),
					MessageTypeDefOf.RejectInput, false);
				if (e.Problem == Problem.NoPlugin)
					SanctumBridgeMod.Instance.OpenSettings();
			}
		}, "BLSanctumBridge.Ideo.Failed");

		private static string Text(Beliefs beliefs, Exported sent)
		{
			IdeoBook.Changes changes = sent.Changes;
			return sent.Created ? "BLSanctumBridge.Ideo.Exported".Translate(beliefs.Name, sent.Entries)
				: changes.Added + changes.Changed + changes.Removed == 0 ? "BLSanctumBridge.Ideo.Same".Translate(beliefs.Name)
				: "BLSanctumBridge.Ideo.Updated".Translate(beliefs.Name, changes.Added, changes.Changed, changes.Removed);
		}
	}

	[HarmonyPatch(typeof(IdeoDevelopmentTracker), nameof(IdeoDevelopmentTracker.Notify_Reformed))]
	internal static class Patch_Reformed
	{
		private static void Postfix() => SendIdeo.Due();
	}

	/// <summary>Adds a button left of Save on the Ideoligion tab, at the size and spacing of the others.</summary>
	[HarmonyPatch(typeof(IdeoUIUtility), nameof(IdeoUIUtility.DoIdeoSaveLoad))]
	internal static class Patch_IdeoSaveLoad
	{
		private const float Gap = 4f;
		/// <summary>The game has this one to itself.</summary>
		private static readonly Vector2 size = new Vector2(70f, 30f);

		private static void Prefix(float curY, out float __state) => __state = curY;

		private static void Postfix(float __state, float width, Ideo ideo, bool allowLoad, bool allowSave)
		{
			// Only on the tab: not while a game is set up, and not for the draft of a reform.
			if (allowLoad || !allowSave || Current.ProgramState != ProgramState.Playing || !PawnIdeo.Active
				|| !Find.IdeoManager.IdeosListForReading.Contains(ideo))
				return;
			float save = Mathf.Max(width - (width - IdeoUIUtility.PreceptBoxSize.x * 3f - 16f) / 2f - size.x, width / 2f + 10f);
			Rect button = new Rect(save - size.x - Gap, __state + Gap, size.x, size.y);
			TooltipHandler.TipRegionByKey(button, "BLSanctumBridge.Ideo.ExportTip");
			if (Widgets.ButtonText(button, "BLSanctumBridge.Ideo.Export".Translate()))
				SendIdeo.Clicked(ideo);
		}
	}
}
