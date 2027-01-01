using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace boomer_SanctumBridge
{
	/// <summary>
	/// The people of the Social tab, as a table for one field of the card. Whose card it is, is a
	/// macro. Everything else is text from the game, and made safe here. Knows nothing of the game.
	/// </summary>
	internal class boomer_Relationships
	{
		/// <summary>Where the macro goes in the titles of the columns.</summary>
		public const string Someone = "\ufffc";

		private const int MaxText = 20000;

		public class boomer_Person
		{
			/// <summary>See <see cref="boomer_PawnCard.Source"/>.</summary>
			public string Source;
			/// <summary>In the order of the columns.</summary>
			public string Name, Relation, Opinion, Theirs, Status;
			/// <summary>
			/// The relation without lovers, spouses and exes, for when either of the two is under 18.
			/// The same as the relation when it has none.
			/// </summary>
			public string Family;

			/// <summary>Under 18 in the game.</summary>
			public bool IsMinor;

			public bool IsLove => Family != Relation;
		}

		/// <summary>The title of each column. The last one is only there when it says something about anyone.</summary>
		private readonly string[] columns;
		private readonly List<boomer_Person> people;

		/// <summary>Who is under 18 in the game or on a card, and whether the pawn is.</summary>
		public ISet<string> Minors = new HashSet<string>();
		public bool Minor;
		/// <summary>On a persona, {{char}} is someone else.</summary>
		public bool Persona;

		public boomer_Relationships(string[] columns, IEnumerable<boomer_Person> people)
		{
			this.columns = columns;
			this.people = people.ToList();
		}

		public IEnumerable<string> Lovers => people.Where(p => p.IsLove).Select(p => p.Source);

		private bool IsKept(boomer_Person person) => person.IsLove && (Minor || Minors.Contains(person.Source));

		/// <summary>Whether the table leaves out that someone is a lover.</summary>
		public bool LeavesOut => people.Any(IsKept);

		/// <summary>Nothing when there is no one.</summary>
		public string Table()
		{
			if (people.Count == 0)
				return "";
			int count = people.Any(p => Cell(p.Status).Length > 0) ? columns.Length : columns.Length - 1;
			string macro = Persona ? "{{user}}" : "{{char}}";
			StringBuilder table = new StringBuilder();
			table.Append(Row(columns.Take(count).Select(c => Cell(c).Replace(Someone, macro))));
			table.Append('\n').Append(Row(Enumerable.Repeat("-", count)));
			foreach (boomer_Person person in people)
			{
				string row = Row(new[] { person.Name, IsKept(person) ? person.Family : person.Relation, person.Opinion,
					person.Theirs, person.Status }.Take(count).Select(Cell));
				if (table.Length + row.Length >= MaxText)
					break;
				table.Append('\n').Append(row);
			}
			return table.ToString();
		}

		private static string Row(IEnumerable<string> cells) => "| " + string.Join(" | ", cells) + " |";

		private static string Cell(string text) => boomer_CardText.Label(text).Replace("|", "\\|");
	}
}
