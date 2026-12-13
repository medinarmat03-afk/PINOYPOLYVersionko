using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PinoyPoly
{
	public class PlayerManager
	{
		public const int StartingMoney = 1500;
		public const int MinPlayers = 2;
		public const int MaxPlayers = 4;

		/// <summary>Token colors in player order. Shared with the player-selection screen.</summary>
		public static readonly Color[] DefaultColors =
		{
			new("C0392B"), new("1B3A6B"), new("2E8B57"), new("F5B000")
		};

		private readonly Node2D _parent;
		private readonly Sprite2D _template;
		private readonly BoardLayout _layout;
		private readonly int _nameFontSize;

		public List<PlayerState> Players { get; } = new();
		public int CurrentTurnIndex { get; private set; }
		public PlayerState CurrentPlayer => Players.Count > 0 ? Players[CurrentTurnIndex] : null;

		public event Action OnHudUpdate;
		public event Action<string> OnLog;

		public PlayerManager(Node2D parent, Sprite2D playerTemplate, BoardLayout layout, int nameFontSize)
		{
			_parent = parent;
			_template = playerTemplate;
			_layout = layout;
			_nameFontSize = nameFontSize;
		}

		// ------------------------------------------------------------------
		// Setup
		// ------------------------------------------------------------------

		public void SpawnPlayers()
		{
			ClearTokens();
			Players.Clear();
			CurrentTurnIndex = 0;

			int count = Mathf.Clamp(GameSettings.PlayerNames.Count, MinPlayers, MaxPlayers);

			for (int i = 0; i < count; i++)
			{
				string name = i < GameSettings.PlayerNames.Count ? GameSettings.PlayerNames[i] : $"Player {i + 1}";
				Color color = i < GameSettings.PlayerColors.Count ? GameSettings.PlayerColors[i] : DefaultColors[i];
				bool isAi = i < GameSettings.PlayerIsAI.Count && GameSettings.PlayerIsAI[i];

				var player = new PlayerState(i, name, color, StartingMoney, isAi);
				CreateToken(player);
				Players.Add(player);
			}

			if (_template != null && GodotObject.IsInstanceValid(_template))
				_template.Visible = false;

			RefreshTokenPositions();
			OnHudUpdate?.Invoke();
		}

		public void Reset()
		{
			ClearTokens();
			Players.Clear();
			CurrentTurnIndex = 0;
		}

		private void ClearTokens()
		{
			foreach (var p in Players)
			{
				if (p.Token != null && GodotObject.IsInstanceValid(p.Token))
					p.Token.QueueFree();
				p.Token = null;
				p.NameLabel = null;
			}
		}

		private void CreateToken(PlayerState player)
		{
			Sprite2D token = _template != null
				? (Sprite2D)_template.Duplicate()
				: new Sprite2D();

			token.Visible = true;
			token.SelfModulate = player.Color;
			token.ZIndex = 10;
			_parent.AddChild(token);

			Vector2 s = token.Scale;
			if (s.X == 0) s.X = 1;
			if (s.Y == 0) s.Y = 1;

			float h = token.Texture != null ? token.Texture.GetHeight() : 32f;

			var label = new Label
			{
				Text = player.Name,
				HorizontalAlignment = HorizontalAlignment.Center,
				Size = new Vector2(240, 40),
				Scale = new Vector2(1f / s.X, 1f / s.Y),
				Position = new Vector2(-120f / s.X, -h / 2f - 44f / s.Y)
			};
			label.AddThemeFontSizeOverride("font_size", _nameFontSize);
			label.AddThemeColorOverride("font_color", Colors.White);
			label.AddThemeColorOverride("font_outline_color", Colors.Black);
			label.AddThemeConstantOverride("outline_size", 6);
			token.AddChild(label);

			player.Token = token;
			player.NameLabel = label;
		}

		// ------------------------------------------------------------------
		// Turns + victory
		// ------------------------------------------------------------------

		public PlayerState NextTurn()
		{
			if (Players.Count == 0) return null;

			for (int i = 0; i < Players.Count; i++)
			{
				CurrentTurnIndex = (CurrentTurnIndex + 1) % Players.Count;
				if (!Players[CurrentTurnIndex].IsBankrupt) break;
			}

			UpdateNameLabels();
			OnHudUpdate?.Invoke();
			return CurrentPlayer;
		}

		public int ActivePlayerCount
		{
			get
			{
				int n = 0;
				foreach (var p in Players)
					if (!p.IsBankrupt) n++;
				return n;
			}
		}

		public bool CheckVictory() => Players.Count > 0 && ActivePlayerCount <= 1;

		public bool TryGetWinner(out PlayerState winner)
		{
			winner = null;
			if (!CheckVictory()) return false;

			foreach (var p in Players)
				if (!p.IsBankrupt) { winner = p; return true; }
			return false;
		}

		// ------------------------------------------------------------------
		// Money
		// ------------------------------------------------------------------

		public void Receive(PlayerState player, int amount, string reason = null)
		{
			player.Receive(amount);
			if (!string.IsNullOrEmpty(reason))
				Log($"{player.Name} receives ₱{amount:N0} ({reason}).");
			OnHudUpdate?.Invoke();
		}

		public bool Pay(PlayerState player, int amount, string reason = null)
		{
			if (!player.TryPay(amount)) return false;
			if (!string.IsNullOrEmpty(reason))
				Log($"{player.Name} pays ₱{amount:N0} ({reason}).");
			OnHudUpdate?.Invoke();
			return true;
		}

		public bool Transfer(PlayerState from, PlayerState to, int amount, string reason = null)
		{
			if (!from.TryPay(amount)) return false;
			to.Receive(amount);
			if (!string.IsNullOrEmpty(reason))
				Log($"{from.Name} pays ₱{amount:N0} to {to.Name} ({reason}).");
			OnHudUpdate?.Invoke();
			return true;
		}

		public void AwardPassGo(PlayerState player)
		{
			Receive(player, BoardData.PassGoReward, "passed GO");
		}

		/// <summary>
		/// Removes a player from the game. Cash and properties (with their buildings) go to the
		/// creditor, or back to the bank when there is none. Caller refreshes the house sprites.
		/// </summary>
		public void Bankrupt(PlayerState player, PlayerState creditor = null)
		{
			if (player.IsBankrupt) return;

			if (creditor != null && player.Money > 0)
				creditor.Receive(player.Money);

			foreach (var tile in player.Properties)
			{
				if (creditor != null)
				{
					tile.Owner = creditor;
					creditor.Properties.Add(tile);
				}
				else
				{
					tile.ResetState();
				}
			}
			player.Properties.Clear();

			foreach (var kind in player.JailCards)
				CardDeck.ReturnJailCard(kind);
			player.JailCards.Clear();

			player.MarkBankrupt();

			if (player.Token != null && GodotObject.IsInstanceValid(player.Token))
				player.Token.Visible = false;

			Log(creditor != null
				? $"{player.Name} is bankrupt! Assets go to {creditor.Name}."
				: $"{player.Name} is bankrupt!");
			OnHudUpdate?.Invoke();
		}

		// ------------------------------------------------------------------
		// Movement
		// ------------------------------------------------------------------

		public void TeleportTo(PlayerState player, int tile)
		{
			player.Position = BoardData.Wrap(tile);
			RefreshTokenPositions();
		}

		/// <summary>Walks the token tile by tile. Returns true if it passed (or landed on) GO going forward.</summary>
		public async Task<bool> MoveStepsAsync(PlayerState player, int steps, float stepTime = 0.12f)
		{
			bool passedGo = false;
			int dir = steps >= 0 ? 1 : -1;

			if (steps != 0) AudioManager.Play(Sfx.TokenMove);

			for (int i = 0; i < Math.Abs(steps); i++)
			{
				if (!IsAlive(player))
				{
					AudioManager.Stop(Sfx.TokenMove);
					return passedGo;
				}

				int next = BoardData.Wrap(player.Position + dir);
				if (dir > 0 && next == BoardData.GoIndex) passedGo = true;
				player.Position = next;

				var tween = _parent.CreateTween();
				tween.TweenProperty(player.Token, "global_position", _layout.GetTokenPosition(next, 0, 1), stepTime);
				await _parent.ToSignal(tween, Tween.SignalName.Finished);
			}

			AudioManager.Stop(Sfx.TokenMove);
			if (IsAlive(player)) RefreshTokenPositions();
			return passedGo;
		}

		public Task<bool> MoveForwardToAsync(PlayerState player, int targetTile)
		{
			int steps = BoardData.Wrap(targetTile - player.Position);
			return MoveStepsAsync(player, steps);
		}

		public void RefreshTokenPositions()
		{
			UpdateNameLabels();

			var byTile = new Dictionary<int, List<PlayerState>>();
			foreach (var p in Players)
			{
				if (p.IsBankrupt) continue;
				if (!byTile.TryGetValue(p.Position, out var list))
					byTile[p.Position] = list = new List<PlayerState>();
				list.Add(p);
			}

			foreach (var kv in byTile)
			{
				for (int slot = 0; slot < kv.Value.Count; slot++)
				{
					var p = kv.Value[slot];
					if (!IsAlive(p)) continue;
					p.Token.GlobalPosition = _layout.GetTokenPosition(kv.Key, slot, kv.Value.Count);
				}
			}
		}

		private void UpdateNameLabels()
		{
			foreach (var p in Players)
			{
				if (p.NameLabel == null || !GodotObject.IsInstanceValid(p.NameLabel)) continue;
				p.NameLabel.Visible = p == CurrentPlayer && !p.IsBankrupt;
			}
		}

		private bool IsAlive(PlayerState p) =>
			p.Token != null && GodotObject.IsInstanceValid(p.Token) && GodotObject.IsInstanceValid(_parent);

		private void Log(string msg) => OnLog?.Invoke(msg);
	}
}