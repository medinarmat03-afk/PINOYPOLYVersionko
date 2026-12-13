using Godot;
using System;
using System.Threading.Tasks;

namespace PinoyPoly
{
	/// <summary>Decision-making for a player. TurnController never cares who is deciding.</summary>
	public interface IPlayerAgent
	{
		Task<bool> AskToBuy(PlayerState player, int tileIndex, BoardSpace tile);
		Task<bool> AskToBuild(PlayerState player, int tileIndex, BoardSpace tile);
		Task<bool> AskToPayJailFine(PlayerState player, int fine);
	}

	/// <summary>Human decisions go through the popups.</summary>
	public class HumanAgent : IPlayerAgent
	{
		private readonly PropertyPopup _popup;

		public HumanAgent(PropertyPopup popup) => _popup = popup;

		public Task<bool> AskToBuy(PlayerState player, int tileIndex, BoardSpace tile) =>
			_popup.ShowProperty(tileIndex, player, tile);

		public async Task<bool> AskToBuild(PlayerState player, int tileIndex, BoardSpace tile) =>
			await _popup.ShowBuildOptions(tileIndex, player, tile) > 0;

		// No jail UI yet: humans try for doubles first. TurnController forces the fine on the last turn.
		public Task<bool> AskToPayJailFine(PlayerState player, int fine) => Task.FromResult(false);
	}

	/// <summary>Simple money-threshold AI. "wait" is injected so delays respect pause.</summary>
	public class AiAgent : IPlayerAgent
	{
		private const int BuyReserve = 200;
		private const int BuildReserve = 300;
		private const int JailFineReserve = 800;

		private readonly Func<double, Task> _wait;

		public AiAgent(Func<double, Task> wait) => _wait = wait;

		public async Task<bool> AskToBuy(PlayerState player, int tileIndex, BoardSpace tile)
		{
			await _wait(GD.RandRange(4, 7) / 10.0);
			return player.Money - tile.Price >= BuyReserve;
		}

		public async Task<bool> AskToBuild(PlayerState player, int tileIndex, BoardSpace tile)
		{
			await _wait(GD.RandRange(3, 5) / 10.0);
			return player.Money - tile.NextBuildCost >= BuildReserve;
		}

		public async Task<bool> AskToPayJailFine(PlayerState player, int fine)
		{
			await _wait(0.3);
			return player.Money >= JailFineReserve;
		}
	}
}