using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PinoyPoly
{
	/// <summary>
	/// Runs the turn loop: roll -> (jail) -> move -> landing -> build.
	/// Plain class, typed dependencies. Timers come from the scene tree so pause freezes the game.
	/// </summary>
	public class TurnController
	{
		public const int MaxJailTurns = 3;
		public const int JailFine = 500;
		private const int UtilityCardMultiplier = 10;

		public event Action<string> OnLog;
		public event Action OnHudUpdate;
		public event Action<PlayerState> OnVictory;

		private readonly Node _host;
		private readonly PlayerManager _players;
		private readonly PropertyManager _props;
		private readonly DiceController _dice;
		private readonly CardPopup _cardPopup;
		private readonly PropertyPopup _propertyPopup;
		private readonly IPlayerAgent _human;
		private readonly IPlayerAgent _ai;

		private TaskCompletionSource<bool> _rollTcs;
		private bool _waitingForRoll;
		private bool _running;
		private int _lastDiceTotal;
		private int _freeParkingPool;

		public TurnController(Node host, PlayerManager players, PropertyManager props,
			DiceController dice, CardPopup cardPopup, PropertyPopup propertyPopup)
		{
			_host = host;
			_players = players;
			_props = props;
			_dice = dice;
			_cardPopup = cardPopup;
			_propertyPopup = propertyPopup;

			_human = new HumanAgent(propertyPopup);
			_ai = new AiAgent(Wait);
		}

		// ------------------------------------------------------------------
		// Public API
		// ------------------------------------------------------------------

		public void Start()
		{
			if (_running) return;
			_running = true;
			_ = RunAsync();
		}

		public void Stop()
		{
			_running = false;
			_waitingForRoll = false;
			_rollTcs?.TrySetResult(false);
		}

		/// <summary>Called by the dice click / Space key. Ignored unless a human is expected to roll.</summary>
		public void RequestRoll()
		{
			if (!_waitingForRoll) return;
			_waitingForRoll = false;
			_rollTcs?.TrySetResult(true);
		}

		// ------------------------------------------------------------------
		// Loop
		// ------------------------------------------------------------------

		private async Task RunAsync()
		{
			try
			{
				await Wait(0.6);

				while (_running)
				{
					var player = _players.CurrentPlayer;
					if (player != null && !player.IsBankrupt)
					{
						try
						{
							await PlayTurnAsync(player);
						}
						catch (Exception e)
						{
							GD.PushError($"[TurnController] Turn error: {e}");
							Log("Something went wrong. Moving to the next turn.");
						}
					}

					if (!_running) break;

					_players.NextTurn();
					await Wait(0.6);
				}
			}
			catch (Exception e)
			{
				GD.PushError($"[TurnController] {e}");
			}
		}

		private async Task PlayTurnAsync(PlayerState player)
		{
			Log($"--- {player.Name}'s turn (₱{player.Money:N0}) ---");
			Hud();

			if (player.SkipTurns > 0)
			{
				player.SkipTurns--;
				Log($"{player.Name} skips this turn! ({player.SkipTurns} left)");
				return;
			}

			int roll = 0;

			if (player.InJail)
			{
				var (freed, jailRoll) = await TryLeaveJailAsync(player);
				if (!freed || !_running) return;
				roll = jailRoll;   // 0 = still needs a normal roll
			}

			if (roll == 0)
			{
				await WaitForRollInputAsync(player);
				if (!_running) return;
				var (d1, d2) = await RollAndLogAsync(player);
				roll = d1 + d2;
			}

			bool passedGo = await _players.MoveStepsAsync(player, roll);
			if (passedGo) _players.AwardPassGo(player);
			if (!_running) return;

			await ResolveLandingAsync(player);
			if (!_running || player.IsBankrupt || player.InJail) { Hud(); return; }

			await BuildPhaseAsync(player);
			Hud();
		}

		// ------------------------------------------------------------------
		// Dice
		// ------------------------------------------------------------------

		private async Task WaitForRollInputAsync(PlayerState player)
		{
			if (player.IsAI)
			{
				await Wait(0.6);
				return;
			}

			Log("👉 Click the dice or press Space to roll!");
			_rollTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			_waitingForRoll = true;
			await _rollTcs.Task;
		}

		private async Task<(int d1, int d2)> RollAndLogAsync(PlayerState player)
		{
			int d1, d2;
			if (_dice != null)
			{
				(d1, d2) = await _dice.RollPair();
			}
			else
			{
				d1 = GD.RandRange(1, 6);
				d2 = GD.RandRange(1, 6);
			}

			_lastDiceTotal = d1 + d2;
			Log($"{player.Name} rolled {d1} + {d2} = {_lastDiceTotal}");
			return (d1, d2);
		}

		// ------------------------------------------------------------------
		// Jail
		// ------------------------------------------------------------------

		/// <summary>Returns (freed, rollToMoveWith). rollToMoveWith is 0 when the player should roll normally.</summary>
		private async Task<(bool freed, int roll)> TryLeaveJailAsync(PlayerState player)
		{
			if (player.JailCards.Count > 0)
			{
				CardDeck.ReturnJailCard(player.JailCards[0]);
				player.JailCards.RemoveAt(0);
				Release(player, "used a Get Out of Jail Free card");
				return (true, 0);
			}

			player.JailTurns++;
			Log($"{player.Name} is in Jail (turn {player.JailTurns}/{MaxJailTurns})");

			if (player.CanAfford(JailFine) && await AgentFor(player).AskToPayJailFine(player, JailFine))
			{
				Charge(player, JailFine, null, "jail fine");
				Release(player, "paid the fine");
				return (true, 0);
			}

			await WaitForRollInputAsync(player);
			if (!_running) return (false, 0);

			var (d1, d2) = await RollAndLogAsync(player);

			if (d1 == d2)
			{
				Release(player, "rolled doubles");
				return (true, d1 + d2);
			}

			if (player.JailTurns >= MaxJailTurns)
			{
				if (!Charge(player, JailFine, null, "jail fine (max turns)"))
					return (false, 0);
				Release(player, "served the full sentence");
				return (true, d1 + d2);
			}

			return (false, 0);
		}

		private void Release(PlayerState player, string how)
		{
			player.InJail = false;
			player.JailTurns = 0;
			Log($"{player.Name} {how} and is free!");
		}

		private void SendToJail(PlayerState player)
		{
			Log($"{player.Name} was sent directly to JAIL!");
			_players.TeleportTo(player, BoardData.JailIndex);
			player.InJail = true;
			player.JailTurns = 0;
		}

		// ------------------------------------------------------------------
		// Landing
		// ------------------------------------------------------------------

		private async Task ResolveLandingAsync(PlayerState player, bool nearestUtilityCard = false)
		{
			var tile = BoardData.Spaces[player.Position];
			Log($"{player.Name} landed on {BoardData.Describe(player.Position)}");

			switch (tile.Type)
			{
				case SpaceType.Street:
				case SpaceType.Railroad:
				case SpaceType.Utility:
					await HandleOwnableAsync(player, tile, nearestUtilityCard);
					break;

				case SpaceType.Chance:
					await DrawCardAsync(player, CardKind.Chance);
					break;

				case SpaceType.Chest:
					await DrawCardAsync(player, CardKind.Chest);
					break;

				case SpaceType.Tax:
					Charge(player, tile.TaxAmount, null, tile.Name);
					break;

				case SpaceType.FreeParking:
					if (_freeParkingPool > 0)
					{
						_players.Receive(player, _freeParkingPool, "Free Parking pool");
						_freeParkingPool = 0;
					}
					break;

				case SpaceType.GoToJail:
					SendToJail(player);
					break;
			}
		}

		private async Task HandleOwnableAsync(PlayerState player, BoardSpace tile, bool nearestUtilityCard)
		{
			if (!tile.IsOwned)
			{
				if (!_props.CanBuy(player, tile))
				{
					Log($"{player.Name} can't afford {tile.Name} (₱{tile.Price:N0}).");
					await AnnounceAsync(player, tile, "CAN'T AFFORD", $"Price ₱{tile.Price:N0}  |  Cash ₱{player.Money:N0}");
					return;
				}

				bool wantsToBuy = await AgentFor(player).AskToBuy(player, player.Position, tile);
				if (wantsToBuy && _props.BuyProperty(player, tile) && player.IsAI)
					await AnnounceAsync(player, tile, "BOUGHT THIS!", $"Paid ₱{tile.Price:N0}  |  Cash ₱{player.Money:N0}");
				return;
			}

			if (tile.Owner == player || tile.Owner.IsBankrupt) return;

			var owner = tile.Owner;
			int rent = nearestUtilityCard && tile.Type == SpaceType.Utility
				? _lastDiceTotal * UtilityCardMultiplier
				: tile.CalculateRent(BoardData.Lookup, _lastDiceTotal);

			bool paid = Charge(player, rent, owner, $"rent at {tile.Name}");
			bool humanInvolved = !player.IsAI || !owner.IsAI;
			if (paid && rent > 0 && humanInvolved)
				await AnnounceAsync(player, tile, "PAID RENT", $"₱{rent:N0} to {owner.Name}  |  Cash ₱{player.Money:N0}");
		}

		// ------------------------------------------------------------------
		// Building
		// ------------------------------------------------------------------

		private async Task BuildPhaseAsync(PlayerState player)
		{
			var agent = AgentFor(player);

			foreach (var tile in player.Properties.ToList())
			{
				if (!_running || player.IsBankrupt) return;
				if (!_props.CanBuild(player, tile)) continue;

				bool wantsToBuild = await agent.AskToBuild(player, BoardData.IndexOf(tile), tile);
				if (wantsToBuild && _props.BuildKubo(player, tile) && player.IsAI)
					await AnnounceAsync(player, tile, tile.IsHotel ? "BUILT A HOTEL!" : "BUILT A KUBO!",
						$"Level {tile.HouseCount} of {BoardSpace.HotelLevel}  |  Cash ₱{player.Money:N0}");
			}
		}

		// ------------------------------------------------------------------
		// Cards
		// ------------------------------------------------------------------

		private async Task DrawCardAsync(PlayerState player, CardKind kind)
		{
			var card = CardDeck.Draw(kind);
			Log($"[{card.Title}] {player.Name}: {card.Description}");

			await ShowCardAsync(card, player);

			if (card.JailCard) { player.JailCards.Add(kind); return; }
			if (card.GoToJail) { SendToJail(player); return; }

			if (card.Money > 0) _players.Receive(player, card.Money, "card");
			else if (card.Money < 0 && !Charge(player, -card.Money, null, "card")) return;

			if (card.EachPlayer != 0) ApplyEachPlayer(player, card.EachPlayer);

			if (card.ToPool > 0 && Charge(player, card.ToPool, null, "Free Parking pool"))
				_freeParkingPool += card.ToPool;

			player.SkipTurns += card.SkipTurns;

			if (!_running || player.IsBankrupt) return;
			await ApplyCardMovementAsync(player, card);
		}

		private async Task ShowCardAsync(CardInfo card, PlayerState player)
		{
			if (_cardPopup == null)
			{
				await Wait(2);
				return;
			}

			Task shown = _cardPopup.ShowCard(card, player.Name);
			if (player.IsAI)
			{
				await Task.WhenAny(shown, Wait(2.6));
				_cardPopup.Close();
			}
			await shown;
		}

		private async Task AnnounceAsync(PlayerState player, BoardSpace tile, string headline, string detail)
		{
			if (_propertyPopup == null || !_running) return;

			try
			{
				await _propertyPopup.ShowNotice(player, tile, headline, detail);
			}
			catch (Exception e)
			{
				GD.PushError($"[TurnController] Notice error: {e}");
			}
		}

		/// <summary>amount > 0: collect from everyone. amount &lt; 0: pay everyone.</summary>
		private void ApplyEachPlayer(PlayerState player, int amount)
		{
			foreach (var other in _players.Players)
			{
				if (!_running || player.IsBankrupt) return;
				if (other == player || other.IsBankrupt) continue;

				if (amount > 0) Charge(other, amount, player, "card");
				else Charge(player, -amount, other, "card");
			}
		}

		private async Task ApplyCardMovementAsync(PlayerState player, CardInfo card)
		{
			bool passedGo;

			if (card.MoveBy != 0)
			{
				passedGo = await _players.MoveStepsAsync(player, card.MoveBy);
			}
			else
			{
				int target = GetCardTarget(player, card);
				if (target < 0) return;
				passedGo = await _players.MoveForwardToAsync(player, target);
			}

			if (passedGo && card.PassGoOnMove) _players.AwardPassGo(player);
			if (!_running) return;

			await ResolveLandingAsync(player, card.MoveToNearestUtility);
		}

		private static int GetCardTarget(PlayerState player, CardInfo card)
		{
			if (card.MoveToNearestRailroad)
				return BoardData.Lookup.NextIndexOfType(player.Position, SpaceType.Railroad);
			if (card.MoveToNearestUtility)
				return BoardData.Lookup.NextIndexOfType(player.Position, SpaceType.Utility);
			if (!string.IsNullOrEmpty(card.MoveTo))
				return card.MoveTo == "GO" ? BoardData.GoIndex : BoardData.Lookup.IndexOfName(card.MoveTo);
			return -1;
		}

		// ------------------------------------------------------------------
		// Money + victory
		// ------------------------------------------------------------------

		/// <summary>Pays the bank (creditor null) or a player. Bankrupts the payer if they can't cover it.</summary>
		private bool Charge(PlayerState payer, int amount, PlayerState creditor, string reason)
		{
			if (amount <= 0) return true;

			bool paid = creditor != null
				? _players.Transfer(payer, creditor, amount, reason)
				: _players.Pay(payer, amount, reason);
			if (paid) return true;

			_players.Bankrupt(payer, creditor);
			_props.RefreshAllHouseVisuals();
			CheckVictory();
			return false;
		}

		private void CheckVictory()
		{
			if (!_running || !_players.TryGetWinner(out var winner)) return;

			_running = false;
			Log($"🏆 {winner.Name} HAS WON THE GAME!");
			OnVictory?.Invoke(winner);
		}

		// ------------------------------------------------------------------
		// Helpers
		// ------------------------------------------------------------------

		private IPlayerAgent AgentFor(PlayerState player) => player.IsAI ? _ai : _human;

		/// <summary>Scene-tree timer: stops while paused and never touches another thread.</summary>
		private async Task Wait(double seconds)
		{
			if (!_running || !GodotObject.IsInstanceValid(_host) || !_host.IsInsideTree()) return;
			await _host.ToSignal(_host.GetTree().CreateTimer(seconds, false), SceneTreeTimer.SignalName.Timeout);
		}

		private void Log(string text) => OnLog?.Invoke(text);
		private void Hud() => OnHudUpdate?.Invoke();
	}
}
