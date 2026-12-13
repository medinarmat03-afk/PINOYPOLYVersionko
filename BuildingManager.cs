using System.Collections.Generic;
using System.Linq;

namespace PinoyPoly
{
	public static class BuildingManager
	{
		/// <summary>
		/// Checks if a player can build the next house (or hotel) on this space.
		/// </summary>
		public static bool CanBuildHouse(List<BoardSpace> allSpaces, BoardSpace targetSpace, PlayerState player)
		{
			if (targetSpace == null || player == null)
				return false;

			// Only streets can be built on, and only by their owner
			if (!targetSpace.CanHaveBuildings || targetSpace.Owner != player)
				return false;

			// Already a hotel (5 = Red Hotel)
			if (targetSpace.IsHotel)
				return false;

			// Player must afford the next upgrade (house cost, or hotel cost at 4 houses)
			if (!player.CanAfford(targetSpace.NextBuildCost))
				return false;

			// Player must own ALL streets in this color group
			var groupProperties = allSpaces
				.Where(s => s.CanHaveBuildings && s.Group == targetSpace.Group)
				.ToList();

			if (groupProperties.Count == 0 || !groupProperties.All(s => s.Owner == player))
				return false;

			// Even-building rule: can't build if another street in the set has fewer houses
			int minHouses = groupProperties.Min(s => s.HouseCount);
			return targetSpace.HouseCount <= minHouses;
		}

		/// <summary>
		/// Buys the next Bahay Kubo (or the hotel) for the space.
		/// Returns true if the purchase went through.
		/// </summary>
		public static bool TryBuyHouse(List<BoardSpace> allSpaces, BoardSpace space, PlayerState player)
		{
			if (!CanBuildHouse(allSpaces, space, player))
				return false;

			// Pay first; Money can only change through TryPay/Receive
			if (!player.TryPay(space.NextBuildCost))
				return false;

			space.HouseCount++;
			return true;
		}
	}
}
