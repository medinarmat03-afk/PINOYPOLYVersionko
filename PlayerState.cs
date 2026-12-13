using Godot;
using System.Collections.Generic;

namespace PinoyPoly
{
	public class PlayerState
	{
		// --- Identity ---
		public int Id { get; }
		public string Name { get; }
		public Color Color { get; }
		public bool IsAI { get; set; }

		// --- Game state ---
		public int Money { get; private set; }
		public int Position { get; set; }
		public bool InJail { get; set; }
		public int JailTurns { get; set; }
		public int SkipTurns { get; set; }
		public bool IsBankrupt { get; private set; }

		public List<BoardSpace> Properties { get; } = new();

		/// <summary>Which deck each held Get Out of Jail Free card belongs to.</summary>
		public List<CardKind> JailCards { get; } = new();

		// --- UI references ---
		public Node2D Token { get; set; }
		public Label NameLabel { get; set; }

		public PlayerState(int id, string name, Color color, int money, bool isAi = false)
		{
			Id = id;
			Name = name;
			Color = color;
			Money = money;
			IsAI = isAi;
		}

		public void Receive(int amount) => Money += amount;

		public bool CanAfford(int amount) => Money >= amount;

		public bool TryPay(int amount)
		{
			if (!CanAfford(amount)) return false;
			Money -= amount;
			return true;
		}

		/// <summary>Only flips the flags. PlayerManager.Bankrupt moves the assets first.</summary>
		public void MarkBankrupt()
		{
			IsBankrupt = true;
			Money = 0;
			InJail = false;
			JailTurns = 0;
		}
	}
}
