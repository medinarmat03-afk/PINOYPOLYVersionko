using Godot;
using System;
using System.Collections.Generic;

namespace PinoyPoly
{
	public enum SpaceType { Go, Street, Railroad, Utility, Chance, Chest, Tax, Jail, FreeParking, GoToJail }
	public enum StreetGroup { None, Brown, LightBlue, Pink, Orange, Red, Yellow, Green, DarkBlue }

	/// <summary>Rent for a street at 0..4 houses and a hotel (copied from the Title Deed card).</summary>
	public readonly record struct RentTable(int Base, int H1, int H2, int H3, int H4, int Hotel);

	public class BoardSpace
	{
		public const int MaxHouses = 4;
		public const int HotelLevel = 5;
		public const string DeedImageFolder = "res://assets/cards/deeds/";

		// --- Identity ---
		public SpaceType Type { get; set; }
		public string Name { get; set; }
		public StreetGroup Group { get; set; }
		public int Price { get; set; }
		public int BaseRent { get; set; }
		public int TaxAmount { get; set; }

		/// <summary>
		/// Unique id of an ownable space. It is ALSO the number of its deed image
		/// (deed_XX.png), so the space itself knows which card to show.
		/// </summary>
		public int DeedId { get; set; }

		// --- Building / House System ---
		public int HouseCost { get; set; }
		public int HotelCost { get; set; }
		public int HouseCount { get; set; }      // 0..5 (5 = Hotel)
		public PlayerState Owner { get; set; }

		// --- Exact Rent Table (from Title Deed card) ---
		public int Rent0 { get; set; }
		public int Rent1 { get; set; }
		public int Rent2 { get; set; }
		public int Rent3 { get; set; }
		public int Rent4 { get; set; }
		public int RentHotel { get; set; }

		// --- State helpers ---
		public bool IsHotel => HouseCount == HotelLevel;
		public bool IsOwned => Owner != null;
		public bool IsOwnable => Type == SpaceType.Street || Type == SpaceType.Railroad || Type == SpaceType.Utility;
		public bool IsStreet => Type == SpaceType.Street;
		public bool CanHaveBuildings => Type == SpaceType.Street;

		/// <summary>Path of this space's Title Deed image, or "" if it has none.</summary>
		public string DeedImagePath => IsOwnable && DeedId > 0 ? $"{DeedImageFolder}deed_{DeedId:D2}.png" : "";

		/// <summary>Cost of the next upgrade (house, or hotel when at 4 houses). 0 if already a hotel.</summary>
		public int NextBuildCost => IsHotel ? 0 : (HouseCount == MaxHouses ? HotelCost : HouseCost);

		public BoardSpace(
			SpaceType type,
			string name,
			StreetGroup group = StreetGroup.None,
			int price = 0,
			int baseRent = 0,
			int taxAmount = 0,
			int deedId = 0,
			int houseCost = 0,
			int hotelCost = 0,
			int rent1 = 0, int rent2 = 0, int rent3 = 0, int rent4 = 0, int rentHotel = 0)
		{
			Type = type;
			Name = name;
			Group = group;
			Price = price;
			BaseRent = baseRent;
			TaxAmount = taxAmount;
			DeedId = deedId;
			HouseCount = 0;
			Owner = null;

			HouseCost = houseCost > 0 ? houseCost : GetDefaultHouseCost(group);
			HotelCost = hotelCost > 0 ? hotelCost : HouseCost;

			Rent0 = baseRent;
			Rent1 = rent1;
			Rent2 = rent2;
			Rent3 = rent3;
			Rent4 = rent4;
			RentHotel = rentHotel;
		}

		/// <summary>Clears runtime state so a new game never inherits the previous one.</summary>
		public void ResetState()
		{
			Owner = null;
			HouseCount = 0;
		}

		/// <summary>Street rent based on buildings. Railroads/utilities use the methods below.</summary>
		public int GetRent() => HouseCount switch
		{
			0 => Rent0,
			1 => Rent1 > 0 ? Rent1 : Rent0 * 5,
			2 => Rent2 > 0 ? Rent2 : Rent0 * 15,
			3 => Rent3 > 0 ? Rent3 : Rent0 * 45,
			4 => Rent4 > 0 ? Rent4 : Rent0 * 80,
			5 => RentHotel > 0 ? RentHotel : Rent0 * 125,
			_ => Rent0
		};

		/// <summary>Railroad rent: 25 / 50 / 100 / 200 depending on how many the owner has.</summary>
		public int GetRailroadRent(int ownedRailroads)
		{
			if (ownedRailroads <= 0) return 0;
			return BaseRent * (1 << (Math.Min(ownedRailroads, 4) - 1));
		}

		/// <summary>Utility rent: dice x4 with one utility, dice x10 with both.</summary>
		public static int GetUtilityRent(int diceTotal, int ownedUtilities)
		{
			if (ownedUtilities <= 0) return 0;
			return diceTotal * (ownedUtilities >= 2 ? 10 : 4);
		}

		/// <summary>Single entry point for any rent. Pass the dice total for utilities.</summary>
		public int CalculateRent(BoardManagerLookup lookup, int diceTotal = 0)
		{
			if (Owner == null) return 0;
			return Type switch
			{
				SpaceType.Street => GetRent(),
				SpaceType.Railroad => GetRailroadRent(lookup.CountOwned(Owner, SpaceType.Railroad)),
				SpaceType.Utility => GetUtilityRent(diceTotal, lookup.CountOwned(Owner, SpaceType.Utility)),
				_ => 0
			};
		}

		private static int GetDefaultHouseCost(StreetGroup group) => group switch
		{
			StreetGroup.Brown => 50,
			StreetGroup.LightBlue => 50,
			StreetGroup.Pink => 100,
			StreetGroup.Orange => 100,
			StreetGroup.Red => 150,
			StreetGroup.Yellow => 150,
			StreetGroup.Green => 200,
			StreetGroup.DarkBlue => 200,
			_ => 0
		};
	}

	/// <summary>Read-only queries over the board. Keeps lookup logic out of BoardSpace and BoardData.</summary>
	public class BoardManagerLookup
	{
		private readonly BoardSpace[] _spaces;

		public BoardManagerLookup(BoardSpace[] spaces) => _spaces = spaces;

		public int CountOwned(PlayerState player, SpaceType type)
		{
			int n = 0;
			foreach (var s in _spaces)
				if (s.Type == type && s.Owner == player) n++;
			return n;
		}

		public List<BoardSpace> GetGroup(StreetGroup group)
		{
			var list = new List<BoardSpace>();
			if (group == StreetGroup.None) return list;
			foreach (var s in _spaces)
				if (s.Group == group) list.Add(s);
			return list;
		}

		public bool OwnsFullGroup(PlayerState player, StreetGroup group)
		{
			var members = GetGroup(group);
			if (members.Count == 0) return false;
			foreach (var s in members)
				if (s.Owner != player) return false;
			return true;
		}

		public int IndexOfName(string name)
		{
			for (int i = 0; i < _spaces.Length; i++)
				if (string.Equals(_spaces[i].Name, name, StringComparison.OrdinalIgnoreCase))
					return i;
			return -1;
		}

		public int IndexOfType(SpaceType type)
		{
			for (int i = 0; i < _spaces.Length; i++)
				if (_spaces[i].Type == type) return i;
			return -1;
		}

		/// <summary>Next tile of the given type, moving forward and wrapping around the board.</summary>
		public int NextIndexOfType(int fromIndex, SpaceType type)
		{
			for (int step = 1; step <= _spaces.Length; step++)
			{
				int i = (fromIndex + step) % _spaces.Length;
				if (_spaces[i].Type == type) return i;
			}
			return -1;
		}

		public BoardSpace GetByDeedId(int deedId)
		{
			foreach (var s in _spaces)
				if (s.IsOwnable && s.DeedId == deedId) return s;
			return null;
		}
	}

	public static class BoardData
	{
		// Fixed board positions (standard 40-space layout, GO at bottom-right, clockwise)
		public const int GoIndex = 0;
		public const int JailIndex = 10;
		public const int FreeParkingIndex = 20;
		public const int GoToJailIndex = 30;
		public const int BoardSize = 40;
		public const int PassGoReward = 200;

		// ------------------------------------------------------------------
		// Factory helpers: one per kind of tile, so the table below stays readable.
		// ------------------------------------------------------------------

		/// <param name="deed">Deed id = number of the deed_XX.png image for this street.</param>
		private static BoardSpace Street(string name, StreetGroup group, int price, int deed, int houseCost, RentTable r) =>
			new(SpaceType.Street, name, group, price: price, baseRent: r.Base, deedId: deed,
				houseCost: houseCost, hotelCost: houseCost,
				rent1: r.H1, rent2: r.H2, rent3: r.H3, rent4: r.H4, rentHotel: r.Hotel);

		private static BoardSpace Railroad(string name, int deed) =>
			new(SpaceType.Railroad, name, price: 200, baseRent: 25, deedId: deed);

		private static BoardSpace Utility(string name, int deed) =>
			new(SpaceType.Utility, name, price: 150, baseRent: 10, deedId: deed);

		private static BoardSpace Tax(string name, int amount) =>
			new(SpaceType.Tax, name, taxAmount: amount);

		private static BoardSpace Corner(SpaceType type, string name) => new(type, name);

		public static readonly BoardSpace[] Spaces =
		{
			// ===== BOTTOM ROW (GO -> Jail), right to left on the board image =====
			/* 0  */ Corner(SpaceType.Go, "GO"),
			/* 1  */ Street("Dapitan St", StreetGroup.Brown, 60, deed: 1, houseCost: 50, new RentTable(4, 20, 60, 180, 320, 450)),
			/* 2  */ Corner(SpaceType.Chest, "Community Chest"),
			/* 3  */ Street("M. Dela Fuente", StreetGroup.Brown, 60, deed: 2, houseCost: 50, new RentTable(6, 30, 90, 270, 400, 550)),
			/* 4  */ Tax("Ghost Project", 200),
			/* 5  */ Railroad("MRT 3", deed: 23),
			/* 6  */ Street("Maginhawa St", StreetGroup.LightBlue, 100, deed: 3, houseCost: 50, new RentTable(8, 40, 100, 300, 450, 600)),
			/* 7  */ Corner(SpaceType.Chance, "Chance"),
			/* 8  */ Street("Kapitolyo", StreetGroup.LightBlue, 100, deed: 4, houseCost: 50, new RentTable(8, 40, 100, 300, 450, 600)),
			/* 9  */ Street("Session Road", StreetGroup.LightBlue, 120, deed: 5, houseCost: 50, new RentTable(10, 50, 150, 450, 625, 750)),
			/* 10 */ Corner(SpaceType.Jail, "Jail / Just Visiting"),

			// ===== LEFT COLUMN (bottom -> top) =====
			/* 11 */ Street("Wagas", StreetGroup.Pink, 140, deed: 6, houseCost: 100, new RentTable(14, 70, 200, 550, 750, 950)),
			/* 12 */ Utility("Meralco", deed: 27),
			/* 13 */ Street("Colon St", StreetGroup.Pink, 140, deed: 7, houseCost: 100, new RentTable(14, 70, 200, 550, 750, 950)),
			/* 14 */ Street("Calle Crisologo", StreetGroup.Pink, 160, deed: 8, houseCost: 100, new RentTable(16, 80, 220, 600, 800, 1000)),
			/* 15 */ Railroad("LRT 1", deed: 24),
			/* 16 */ Street("Recto Avenue", StreetGroup.Orange, 160, deed: 9, houseCost: 100, new RentTable(16, 80, 220, 600, 800, 1000)),
			/* 17 */ Corner(SpaceType.Chest, "Community Chest"),
			/* 18 */ Street("Aurora Blvd", StreetGroup.Orange, 180, deed: 10, houseCost: 100, new RentTable(18, 90, 250, 700, 875, 1050)),
			/* 19 */ Street("España Blvd", StreetGroup.Orange, 200, deed: 11, houseCost: 100, new RentTable(20, 100, 300, 750, 925, 1100)),
			/* 20 */ Corner(SpaceType.FreeParking, "Free Parking"),

			// ===== TOP ROW (left -> right) =====
			/* 21 */ Street("Tomas Morato", StreetGroup.Red, 220, deed: 12, houseCost: 150, new RentTable(22, 110, 330, 800, 975, 1150)),
			/* 22 */ Corner(SpaceType.Chance, "Chance"),
			/* 23 */ Street("Burgos Circle", StreetGroup.Red, 220, deed: 13, houseCost: 150, new RentTable(22, 110, 330, 800, 975, 1150)),
			/* 24 */ Street("Katipunan Ave", StreetGroup.Red, 240, deed: 14, houseCost: 150, new RentTable(24, 120, 360, 850, 1025, 1200)),
			/* 25 */ Railroad("PNR", deed: 25),
			/* 26 */ Street("Greenbelt", StreetGroup.Yellow, 260, deed: 15, houseCost: 150, new RentTable(26, 130, 390, 900, 1100, 1275)),
			/* 27 */ Street("Bonifacio High St", StreetGroup.Yellow, 260, deed: 16, houseCost: 150, new RentTable(26, 130, 390, 900, 1100, 1275)),
			/* 28 */ Utility("Maynilad", deed: 28),
			/* 29 */ Street("Alabang Town", StreetGroup.Yellow, 280, deed: 17, houseCost: 150, new RentTable(28, 150, 450, 1000, 1200, 1400)),
			/* 30 */ Corner(SpaceType.GoToJail, "Go To Jail"),

			// ===== RIGHT COLUMN (top -> bottom) =====
			/* 31 */ Street("Ortigas City", StreetGroup.Green, 280, deed: 19, houseCost: 200, new RentTable(32, 175, 500, 1100, 1300, 1500)),
			/* 32 */ Street("Rockwell City", StreetGroup.Green, 280, deed: 20, houseCost: 200, new RentTable(32, 175, 500, 1100, 1300, 1500)),
			/* 33 */ Corner(SpaceType.Chest, "Community Chest"),
			/* 34 */ Street("Ayala Avenue", StreetGroup.Green, 300, deed: 18, houseCost: 200, new RentTable(30, 150, 450, 1000, 1200, 1400)),
			/* 35 */ Railroad("EDSA Bus", deed: 26),
			/* 36 */ Corner(SpaceType.Chance, "Chance"),
			/* 37 */ Street("Forbes Park", StreetGroup.DarkBlue, 350, deed: 21, houseCost: 200, new RentTable(35, 175, 500, 1100, 1300, 1500)),
			/* 38 */ Tax("Kickback", 100),
			/* 39 */ Street("Dasmariñas Village", StreetGroup.DarkBlue, 400, deed: 22, houseCost: 200, new RentTable(50, 200, 600, 1400, 1700, 2000)),
		};

		/// <summary>Queries (owned counts, full group checks, name lookups).</summary>
		public static readonly BoardManagerLookup Lookup = new BoardManagerLookup(Spaces);

		/// <summary>Index of a space on the board, or -1 if it isn't one of them.</summary>
		public static int IndexOf(BoardSpace space) => Array.IndexOf(Spaces, space);

		/// <summary>Call at the start of every game so Owner and HouseCount never leak between games.</summary>
		public static void ResetAll()
		{
			foreach (var s in Spaces)
				s.ResetState();
		}

		/// <summary>Safe positive modulo for movement (handles negative moves like -2).</summary>
		public static int Wrap(int index) => ((index % Spaces.Length) + Spaces.Length) % Spaces.Length;

		public static string Describe(int tile)
		{
			if (tile < 0 || tile >= Spaces.Length) return "Unknown";
			var s = Spaces[tile];
			return string.Equals(s.Name, s.Type.ToString(), StringComparison.OrdinalIgnoreCase)
				? s.Name
				: $"{s.Name} ({s.Type})";
		}

		/// <summary>Sanity check for board layout. Prints warnings instead of crashing.</summary>
		public static void Validate()
		{
			if (Spaces.Length != BoardSize)
				GD.PushWarning($"[BoardData] Expected {BoardSize} spaces, found {Spaces.Length}.");

			if (Spaces[JailIndex].Type != SpaceType.Jail)
				GD.PushWarning("[BoardData] Jail is not at index 10.");
			if (Spaces[FreeParkingIndex].Type != SpaceType.FreeParking)
				GD.PushWarning("[BoardData] Free Parking is not at index 20.");
			if (Spaces[GoToJailIndex].Type != SpaceType.GoToJail)
				GD.PushWarning("[BoardData] Go To Jail is not at index 30.");

			var seen = new HashSet<int>();
			foreach (var s in Spaces)
			{
				if (!s.IsOwnable) continue;
				if (!seen.Add(s.DeedId))
					GD.PushWarning($"[BoardData] Duplicate DeedId {s.DeedId} on {s.Name}.");
				if (!ResourceLoader.Exists(s.DeedImagePath))
					GD.PushWarning($"[BoardData] Missing deed image for {s.Name}: {s.DeedImagePath}");
			}

			// Tile names that must match the board image (index -> expected name)
			var expected = new Dictionary<int, string>
			{
				{ 1, "Dapitan St" }, { 3, "M. Dela Fuente" }, { 4, "Ghost Project" }, { 5, "MRT 3" },
				{ 6, "Maginhawa St" }, { 8, "Kapitolyo" }, { 9, "Session Road" },
				{ 11, "Wagas" }, { 12, "Meralco" }, { 13, "Colon St" }, { 14, "Calle Crisologo" }, { 15, "LRT 1" },
				{ 16, "Recto Avenue" }, { 18, "Aurora Blvd" }, { 19, "España Blvd" },
				{ 21, "Tomas Morato" }, { 23, "Burgos Circle" }, { 24, "Katipunan Ave" }, { 25, "PNR" },
				{ 26, "Greenbelt" }, { 27, "Bonifacio High St" }, { 28, "Maynilad" }, { 29, "Alabang Town" },
				{ 31, "Ortigas City" }, { 32, "Rockwell City" }, { 34, "Ayala Avenue" }, { 35, "EDSA Bus" },
				{ 37, "Forbes Park" }, { 38, "Kickback" }, { 39, "Dasmariñas Village" },
			};
			foreach (var kv in expected)
				if (kv.Key < Spaces.Length && Spaces[kv.Key].Name != kv.Value)
					GD.PushWarning($"[BoardData] Tile {kv.Key} is '{Spaces[kv.Key].Name}', board image says '{kv.Value}'.");
		}

		public static void PrintSummary()
		{
			int streets = 0, rails = 0, utils = 0, chance = 0, chest = 0, tax = 0, corners = 0;
			foreach (var s in Spaces)
			{
				switch (s.Type)
				{
					case SpaceType.Street: streets++; break;
					case SpaceType.Railroad: rails++; break;
					case SpaceType.Utility: utils++; break;
					case SpaceType.Chance: chance++; break;
					case SpaceType.Chest: chest++; break;
					case SpaceType.Tax: tax++; break;
					default: corners++; break;
				}
			}
			GD.Print($"Board: {Spaces.Length} spaces | streets {streets}, railroads {rails}, utilities {utils}, " +
					 $"chance {chance}, chest {chest}, tax {tax}, corners {corners}");
			Validate();
		}
	}
}
