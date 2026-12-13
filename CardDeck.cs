using Godot;
using System;
using System.Collections.Generic;

namespace PinoyPoly
{
	public enum CardKind
	{
		Chance,
		Chest
	}

	public class CardInfo
	{
		public CardKind Kind { get; set; }
		public int Number { get; set; }
		public string Title { get; set; } = "CARD";
		public string Description { get; set; } = "";

		public int Money { get; set; }
		public int EachPlayer { get; set; }
		public int ToPool { get; set; }
		public int SkipTurns { get; set; }
		public bool GoToJail { get; set; }
		public bool JailCard { get; set; }

		public string MoveTo { get; set; }
		public int MoveBy { get; set; }
		public bool MoveToNearestRailroad { get; set; }
		public bool MoveToNearestUtility { get; set; }
		public bool PassGoOnMove { get; set; } = true;

		public string ImagePath =>
			Kind == CardKind.Chance
				? $"res://assets/cards/chance/chance_{Number:00}.png"
				: $"res://assets/cards/chest/chest_{Number:00}.png";
	}

	public static class CardDeck
	{
		private static readonly Random Rng = new();

		private static readonly Dictionary<CardKind, List<CardInfo>> Piles = new()
		{
			{ CardKind.Chance, new List<CardInfo>() },
			{ CardKind.Chest, new List<CardInfo>() }
		};

		private static readonly List<CardInfo> HeldJailCards = new();
		private static bool _initialized;

		public static void Reset()
		{
			HeldJailCards.Clear();

			Piles[CardKind.Chance] = BuildChanceCards();
			Piles[CardKind.Chest] = BuildChestCards();

			Shuffle(Piles[CardKind.Chance]);
			Shuffle(Piles[CardKind.Chest]);

			_initialized = true;
		}

		public static CardInfo Draw(CardKind kind)
		{
			if (!_initialized) Reset();

			var pile = Piles[kind];

			if (pile.Count == 0)
			{
				pile.AddRange(kind == CardKind.Chance ? BuildChanceCards() : BuildChestCards());
				pile.RemoveAll(c => c.JailCard && HeldJailCards.Exists(h => h.Kind == c.Kind));
				Shuffle(pile);
			}

			var card = pile[0];
			pile.RemoveAt(0);

			if (card.JailCard)
				HeldJailCards.Add(card);
			else
				pile.Add(card);

			return card;
		}

		public static void ReturnJailCard(CardKind kind)
		{
			int index = HeldJailCards.FindIndex(c => c.Kind == kind);
			if (index < 0) return;

			var card = HeldJailCards[index];
			HeldJailCards.RemoveAt(index);
			Piles[card.Kind].Add(card);
		}

		private static List<CardInfo> Numbered(CardKind kind, string title, params CardInfo[] cards)
		{
			for (int i = 0; i < cards.Length; i++)
			{
				cards[i].Kind = kind;
				cards[i].Title = title;
				cards[i].Number = i + 1;
			}
			return new List<CardInfo>(cards);
		}

		private static List<CardInfo> BuildChanceCards() => Numbered(CardKind.Chance, "CHANCE",
			new() { Description = "Traffic sa EDSA! Advance to GO (Collect ₱200).", MoveTo = "GO" },
			new() { Description = "Na-hulidap ka ng enforcer. Pay a fine of ₱150.", Money = -150 },
			new() { Description = "Nakapulot ka ng ₱500 sa bulsa ng lumang pantalon. Collect ₱500.", Money = 500 },
			new() { Description = "Biglang tumaas ang presyo ng sibuyas at bigas. Pay ₱50.", Money = -50 },
			new() { Description = "Advance to Ayala Avenue. If you pass GO, collect ₱200.", MoveTo = "Ayala Avenue" },
			new() { Description = "Napagastos sa unexpected Pa-Merienda ng tropa. Pay ₱100 to the Bank.", Money = -100 },
			new() { Description = "Nanalo ka sa barangay raffle. Collect ₱300.", Money = 300 },
			new() { Description = "Na-flat-an ng gulong ang dyip mo sa gitna ng baha. Pay ₱175 repair fee.", Money = -175 },
			new() { Description = "Bank error in your favor! Collect ₱150.", Money = 150 },
			new() { Description = "Bank error in your favor! Collect ₱150.", Money = 150 },
			new() { Description = "Go directly to Jail. Do not pass GO.", GoToJail = true },
			new() { Description = "Napili kang tumayong Ninong/Ninang sa binyag. Pay ₱150.", Money = -150 },
			new() { Description = "Bumili ka ng Budol items online. Pay ₱100.", Money = -100 },
			new() { Description = "Your Christmas Bonus (13th Month Pay) has arrived! Collect ₱300.", Money = 300 },
			new() { Description = "Nagkamali ang sukli sa sari-sari store. Collect ₱20.", Money = 20 },
			new() { Description = "Speeding ticket along C5. Pay ₱50.", Money = -50 },
			new() { Description = "Get Out of Jail Free card. Keep this card until needed.", JailCard = true });

		private static List<CardInfo> BuildChestCards() => Numbered(CardKind.Chest, "COMMUNITY CHEST",
			new() { Description = "Bayanihan Spirit: Every player must give you ₱10.", EachPlayer = 10 },
			new() { Description = "Tuwing Araw ng Sahod. Collect ₱200 from the Bank.", Money = 200 },
			new() { Description = "Nagkasakit dahil sa init ng panahon: Pay ₱100 for hospital/meds.", Money = -100 },
			new() { Description = "Graduation ng Anak: Collect ₱150 from the Bank.", Money = 150 },
			new() { Description = "Fiesta sa Nayon! Pay ₱50 to every player.", EachPlayer = -50 },
			new() { Description = "School Funds, ambagan: Pay ₱50.", Money = -50 },
			new() { Description = "Nagpautang ka sa kaibigan na Makakalimutin: Pay ₱50 bank processing fee.", Money = -50 },
			new() { Description = "May nag-padala ng Balikbayan Box mula sa Abroad! Collect 4 dollars.", Money = 4 },
			new() { Description = "Nanalo sa TV Game Show. Collect ₱100.", Money = 100 },
			new() { Description = "Nagparehistro ng sasakyan sa LTO. Pay ₱100.", Money = -100 },
			new() { Description = "Hiningan ka ng 2 valid ID: Pay ₱150, move backwards 2 blocks.", Money = -150, MoveBy = -2, PassGoOnMove = false },
			new() { Description = "Pumasa sa Board Exam / Civil Service Exam. Collect ₱100 reward.", Money = 100 },
			new() { Description = "Nagpalinis ng aircon (Summer prep). Pay ₱1,000.", Money = -1000 },
			new() { Description = "May dumating na bisita galing probinsya na may dalang pasalubong. Collect ₱50.", Money = 50 },
			new() { Description = "Income tax refund. Collect ₱500.", Money = 500 },
			new() { Description = "Nag-donate para sa biktima ng Bagyo. Pay ₱50 to the Free Parking pool.", ToPool = 50 },
			new() { Description = "Nag-donate para sa biktima ng Bagyo. Pay ₱50 to the Free Parking pool.", ToPool = 50 },
			new() { Description = "Nag-donate para sa biktima ng Bagyo. Move 2 blocks.", MoveBy = 2 },
			new() { Description = "Credit Card: Pay ₱200 in bills. Don't move for 2 rounds.", Money = -200, SkipTurns = 2 });

		private static void Shuffle(List<CardInfo> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = Rng.Next(i + 1);
				(list[i], list[j]) = (list[j], list[i]);
			}
		}
	}
}