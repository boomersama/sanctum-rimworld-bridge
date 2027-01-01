using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorld;
using Verse;

namespace boomer_SanctumBridge
{
	/// <summary>The button's click, from the pawn to the message on the screen.</summary>
	internal static class boomer_SendPawn
	{
		/// <summary>One at a time: a second click while one is on its way does nothing.</summary>
		private static bool busy;

		public static void Clicked(Pawn pawn) => _ = Run(async () =>
		{
			// Everything about the pawn is read here, on the game's own thread.
			boomer_PawnCard card = new boomer_PawnCard(pawn);
			boomer_PawnPicture picture = boomer_PawnPicture.Take(pawn);
			card.Parts.Picture = await Task.Run(() => picture?.ToPng());
			card.Parts.SmallPicture = await Task.Run(() => picture?.Small().ToPng());
			await Send(card, boomer_Existing.Ask);
		});

		/// <summary>Whether something is on its way.</summary>
		internal static bool Busy => busy;

		/// <param name="failed">What to tell the player when it breaks, or null to only log it.</param>
		internal static async Task Run(Func<Task> send, string failed = "boomer_SanctumBridge.Failed")
		{
			if (busy)
				return;
			busy = true;
			try
			{
				await send();
			}
			catch (Exception e)
			{
				Log.Error("Sanctum Bridge: could not send it: " + e);
				if (failed != null)
					Messages.Message(failed.Translate(), MessageTypeDefOf.RejectInput, false);
			}
			finally
			{
				busy = false;
			}
		}

		private static async Task Send(boomer_PawnCard card, boomer_Existing existing)
		{
			int port = boomer_SanctumBridgeMod.Settings.port;
			try
			{
				boomer_Sent sent = await Task.Run(() => boomer_Bridge.Send(port, card.Parts, card.Log, card.Source, card.Colony, existing));
				if (sent.Outcome == boomer_Outcome.Exists)
					AskAboutExisting(card, boomer_PawnCard.Label(sent.Name));
				else
					Done(card, sent);
			}
			catch (boomer_SanctumException e)
			{
				Messages.Message("boomer_SanctumBridge.NotSent".Translate(card.ShortName, e.Text(port)),
					MessageTypeDefOf.RejectInput, false);
				// The settings page has the steps to get the plugin.
				if (e.Problem == boomer_Problem.NoPlugin)
					boomer_SanctumBridgeMod.Instance.OpenSettings();
			}
		}

		private static void AskAboutExisting(boomer_PawnCard card, string name)
		{
			string exists = name.Length == 0 || name == card.ShortName
				? "boomer_SanctumBridge.Exists".Translate(card.ShortName)
				: "boomer_SanctumBridge.ExistsNamed".Translate(card.ShortName, name);
			Find.WindowStack.Add(new Dialog_MessageBox(exists + "\n\n" + "boomer_SanctumBridge.ExistsUpdate".Translate(),
				"boomer_SanctumBridge.UpdateCard".Translate(), () => _ = Run(() => Send(card, boomer_Existing.Update)),
				"Cancel".Translate())
			{
				buttonCText = "boomer_SanctumBridge.NewCard".Translate(),
				buttonCAction = () => _ = Run(() => Send(card, boomer_Existing.New)),
				buttonCClose = true,
				absorbInputAroundWindow = true
			});
		}

		private static void Done(boomer_PawnCard card, boomer_Sent sent)
		{
			string text = (sent.Outcome != boomer_Outcome.Updated ? "boomer_SanctumBridge.Sent"
				: sent.Cards > 1 ? "boomer_SanctumBridge.UpdatedAll" : "boomer_SanctumBridge.Updated").Translate(card.ShortName, sent.Cards);
			if (sent.Events > 0)
				text += " " + (sent.Events == 1 ? "boomer_SanctumBridge.LogEntry" : "boomer_SanctumBridge.LogEntries").Translate(sent.Events);
			if (sent.Macro != null)
				text += " " + "boomer_SanctumBridge.Macro".Translate("{{" + sent.Macro + "}}");
			if (sent.Beside)
				text += " " + "boomer_SanctumBridge.Beside".Translate();
			List<string> kept = sent.Kept.Select(card.PartLabel).Distinct().ToList();
			if (kept.Count > 0)
				text += " " + "boomer_SanctumBridge.Kept".Translate(kept.ToCommaList());
			if (card.Parts.Incomplete)
				text += " " + "boomer_SanctumBridge.Incomplete".Translate();
			Messages.Message(text, MessageTypeDefOf.TaskCompletion, false);
		}

		/// <summary>What went wrong, in words for the player.</summary>
		public static string Text(this boomer_SanctumException e, int port) => e.Problem == boomer_Problem.Refused
			? "boomer_SanctumBridge.Problem.Refused".Translate(boomer_PawnCard.Label(e.Message))
			: ("boomer_SanctumBridge.Problem." + e.Problem).Translate(port);
	}
}
