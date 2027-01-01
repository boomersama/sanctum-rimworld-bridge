using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// The button on the Ideoligion tab, and what keeps an exported ideoligion up to date after that:
	/// at once when one is reformed, and otherwise when a game is loaded and once a day. That second part
	/// is quiet when Sanctum isn't there, and asks Sanctum which ones to send, so nothing is in the save.
	/// <see cref="boomer_PawnLogs"/> calls it, as the save has that one already.
	/// </summary>
	internal static class boomer_SendIdeo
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
			if (!due || boomer_SendPawn.Busy)
				return;
			due = false;
			if (boomer_PawnIdeo.Active)
				_ = boomer_SendPawn.Run(Sync, null);
		}

		private static async Task Sync()
		{
			int port = boomer_SanctumBridgeMod.Settings.port;
			Game game = Current.Game;
			try
			{
				HashSet<string> known = await Task.Run(() => boomer_IdeoBridge.Known(port));
				// The player can have left for the menu meanwhile.
				if (known.Count == 0 || Current.Game != game || !boomer_PawnIdeo.Active)
					return;
				List<boomer_Beliefs> all = Find.IdeoManager.IdeosListForReading.Where(i => known.Contains(boomer_PawnIdeo.SourceOf(i)))
					.Select(boomer_PawnIdeo.Read).ToList();
				foreach (boomer_Beliefs beliefs in all)
					if (await Task.Run(() => boomer_IdeoBridge.Send(port, beliefs, false)) is { Changes: { Any: true } } sent
						&& Current.Game == game)
						Messages.Message(Text(beliefs, sent), MessageTypeDefOf.SilentInput, false);
			}
			catch (boomer_SanctumException e)
			{
				// Sanctum or the plugin is mostly just off. The next time, everything there is by then goes out.
				if (e.Problem == boomer_Problem.Refused)
					Log.Warning("Sanctum Bridge: could not update an ideoligion: " + e.Message);
			}
		}

		public static void Clicked(Ideo ideo) => _ = boomer_SendPawn.Run(async () =>
		{
			int port = boomer_SanctumBridgeMod.Settings.port;
			boomer_Beliefs beliefs = boomer_PawnIdeo.Read(ideo);
			try
			{
				boomer_Exported sent = await Task.Run(() => boomer_IdeoBridge.Send(port, beliefs, true));
				string text = Text(beliefs, sent);
				if (sent.Cards > 0)
					text += " " + (sent.Cards == 1 ? "boomer_SanctumBridge.Ideo.Card" : "boomer_SanctumBridge.Ideo.Cards").Translate(sent.Cards);
				Messages.Message(text, MessageTypeDefOf.TaskCompletion, false);
			}
			catch (boomer_SanctumException e)
			{
				Messages.Message("boomer_SanctumBridge.NotSent".Translate(boomer_PawnCard.Label(ideo.name), e.Text(port)),
					MessageTypeDefOf.RejectInput, false);
				if (e.Problem == boomer_Problem.NoPlugin)
					boomer_SanctumBridgeMod.Instance.OpenSettings();
			}
		}, "boomer_SanctumBridge.Ideo.Failed");

		private static string Text(boomer_Beliefs beliefs, boomer_Exported sent)
		{
			boomer_IdeoBook.boomer_Changes changes = sent.Changes;
			return sent.Created ? "boomer_SanctumBridge.Ideo.Exported".Translate(beliefs.Name, sent.Entries)
				: changes.Added + changes.Changed + changes.Removed == 0 ? "boomer_SanctumBridge.Ideo.Same".Translate(beliefs.Name)
				: "boomer_SanctumBridge.Ideo.Updated".Translate(beliefs.Name, changes.Added, changes.Changed, changes.Removed);
		}
	}

	[HarmonyPatch(typeof(IdeoDevelopmentTracker), nameof(IdeoDevelopmentTracker.Notify_Reformed))]
	internal static class boomer_Patch_Reformed
	{
		private static void Postfix() => boomer_SendIdeo.Due();
	}

	/// <summary>Adds a button left of Save on the Ideoligion tab, at the size and spacing of the others.</summary>
	[HarmonyPatch(typeof(IdeoUIUtility), nameof(IdeoUIUtility.DoIdeoSaveLoad))]
	internal static class boomer_Patch_IdeoSaveLoad
	{
		private const float Gap = 4f;
		/// <summary>The game has this one to itself.</summary>
		private static readonly Vector2 size = new Vector2(70f, 30f);

		private static void Prefix(float curY, out float __state) => __state = curY;

		private static void Postfix(float __state, float width, Ideo ideo, bool allowLoad, bool allowSave)
		{
			// Only on the tab: not while a game is set up, and not for the draft of a reform.
			if (allowLoad || !allowSave || Current.ProgramState != ProgramState.Playing || !boomer_PawnIdeo.Active
				|| !Find.IdeoManager.IdeosListForReading.Contains(ideo))
				return;
			float save = Mathf.Max(width - (width - IdeoUIUtility.PreceptBoxSize.x * 3f - 16f) / 2f - size.x, width / 2f + 10f);
			Rect button = new Rect(save - size.x - Gap, __state + Gap, size.x, size.y);
			TooltipHandler.TipRegionByKey(button, "boomer_SanctumBridge.Ideo.ExportTip");
			if (Widgets.ButtonText(button, "boomer_SanctumBridge.Ideo.Export".Translate()))
				boomer_SendIdeo.Clicked(ideo);
		}
	}
}
