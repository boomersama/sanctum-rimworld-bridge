using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// Makes text safe for a card. Names and descriptions come from the player and from mods, and
	/// {{...}} and {%...%} mean something in a card. Here they are data, so braces go, and nothing
	/// from the game ever runs as a macro or a template in Sanctum.
	/// </summary>
	internal static class boomer_CardText
	{
		/// <summary>
		/// Control characters, the private characters Sanctum's macros use as marks, and one that
		/// is a space to Sanctum and nothing here.
		/// </summary>
		private static readonly Regex Hidden = new Regex(
			"[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f\ue000-\uf8ff\ufeff]", RegexOptions.CultureInvariant);
		private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.CultureInvariant);

		/// <summary>Line breaks as \n, no control characters and no halves of characters.</summary>
		public static string Tidy(string text)
		{
			if (string.IsNullOrEmpty(text))
				return "";
			StringBuilder whole = new StringBuilder(text.Length);
			foreach (Rune rune in text.EnumerateRunes())
				whole.Append(rune.ToString());
			return Hidden.Replace(whole.Replace("\r\n", "\n").Replace('\r', '\n').ToString(), "").Trim();
		}

		/// <summary>For the card's texts and the values of its fields.</summary>
		public static string Plain(string text) => Tidy(text).Replace("{", "").Replace("}", "").Trim();

		/// <summary>For names and titles, which are one line.</summary>
		public static string Label(string text) => Spaces.Replace(Plain(text), " ").Trim();

		/// <summary>
		/// What a tooltip of the game says, in a few lines: its sentences on the first one, and each list
		/// under a title on one of its own ("Effects: Pain x50%, Move speed +0.2").
		/// </summary>
		/// <param name="leaveOut">A title or a line that isn't wanted. A title takes its list along.</param>
		public static List<string> Sections(string text, Func<string, bool> leaveOut = null)
		{
			List<string> prose = new List<string>(), lists = new List<string>(), items = new List<string>();
			string title = null;
			void Close()
			{
				if (title != null && items.Count > 0 && leaveOut?.Invoke(title) != true)
					lists.Add(title + ": " + string.Join(", ", items));
				title = null;
				items.Clear();
			}
			foreach (string line in Plain(text).Split('\n').Select(Label))
			{
				string item = line.TrimStart('-', ' ');
				if (line.Length == 0)
					Close();
				else if (line.EndsWith(':') || line.EndsWith('：'))
				{
					Close();
					title = item.TrimEnd(':', '：', ' ');
				}
				else if (leaveOut?.Invoke(item) == true)
					continue;
				else if (title != null)
					items.Add(Loose.Replace(item, ""));
				else
					prose.Add(Sentence(line));
			}
			Close();
			if (prose.Count > 0)
				lists.Insert(0, string.Join(" ", prose));
			return lists;
		}

		/// <summary>With something at its end.</summary>
		public static string Sentence(string line) => Ends.IsMatch(line) ? line : line + ".";

		/// <summary>The end of a sentence that goes into a list.</summary>
		private static readonly Regex Loose = new Regex(@"(?<![.])[.]$", RegexOptions.CultureInvariant);

		private static readonly Regex Ends = new Regex(@"[.!?…。！？][""'”’)]?$", RegexOptions.CultureInvariant);
	}
}
