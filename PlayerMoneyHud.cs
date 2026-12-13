using Godot;
using System.Collections.Generic;
using System.Linq;

namespace PinoyPoly
{
	public partial class PlayerMoneyHud : CanvasLayer
	{
		private static readonly int[] Denominations = { 1000, 500, 200, 100, 50, 20 };
		private static readonly Dictionary<int, Texture2D> BillCache = new();

		private readonly List<PlayerCashRow> _rows = new();

		private PanelContainer _panel;
		private VBoxContainer _rowsBox;
		private Label _miniLabel;
		private Button _toggleBtn;
		private bool _minimized;

		public override void _Ready()
		{
			Layer = 20;
			Build();
		}

		private void Build()
		{
			_panel = UiTheme.CreatePanel(12);
			_panel.AnchorLeft = 0;
			_panel.AnchorTop = 0;
			_panel.OffsetLeft = 12;
			_panel.OffsetTop = 12;
			_panel.CustomMinimumSize = new Vector2(280, 0);
			_panel.MouseFilter = Control.MouseFilterEnum.Ignore;
			AddChild(_panel);

			var outer = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			outer.AddThemeConstantOverride("separation", 6);
			_panel.AddChild(outer);

			var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			outer.AddChild(header);

			var title = UiTheme.CreateHeading("CASH", 12, UiTheme.Yellow, HorizontalAlignment.Left);
			title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			title.MouseFilter = Control.MouseFilterEnum.Ignore;
			header.AddChild(title);

			_toggleBtn = UiTheme.CreateIconButton("-", ToggleMinimize, 12);
			header.AddChild(_toggleBtn);

			_rowsBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			_rowsBox.AddThemeConstantOverride("separation", 6);
			outer.AddChild(_rowsBox);

			_miniLabel = UiTheme.CreateBody("", 20, UiTheme.Cream);
			_miniLabel.AutowrapMode = TextServer.AutowrapMode.Off;
			_miniLabel.Visible = false;
			outer.AddChild(_miniLabel);
		}

		/// <summary>Hides or shows the whole cash panel. BoardManager calls this (H key / HIDE HUD button).</summary>
		public void SetHudVisible(bool visible)
		{
			if (_panel != null) _panel.Visible = visible;
		}

		public void ToggleMinimize()
		{
			_minimized = !_minimized;
			_rowsBox.Visible = !_minimized;
			_miniLabel.Visible = _minimized;
			_toggleBtn.Text = _minimized ? "+" : "-";
		}

		public void UpdateHud(IReadOnlyList<PlayerState> players, int turn)
		{
			if (players == null || players.Count == 0 || _rowsBox == null) return;
			turn = Mathf.Clamp(turn, 0, players.Count - 1);

			while (_rows.Count < players.Count)
			{
				var row = new PlayerCashRow();
				_rowsBox.AddChild(row.Root);
				_rows.Add(row);
			}

			while (_rows.Count > players.Count)
			{
				var last = _rows[^1];
				_rowsBox.RemoveChild(last.Root);
				last.Root.QueueFree();
				_rows.RemoveAt(_rows.Count - 1);
			}

			for (int i = 0; i < players.Count; i++)
				_rows[i].Update(players[i], i == turn);

			var current = players[turn];
			_miniLabel.Text = $"> {current.Name}: ₱{current.Money:N0}";
		}

		private static Texture2D LoadBill(int denom)
		{
			if (BillCache.TryGetValue(denom, out var cached))
				return cached;

			string[] paths =
			{
				$"res://assets/money/{denom}_peso_bill.jpeg",
				$"res://assets/money/{denom}_peso_bill.png",
				$"res://assets/money/{denom}_peso_bill.jpg",
				$"res://money/{denom}_peso_bill.jpeg",
				$"res://assets/{denom}_peso_bill.jpeg"
			};

			Texture2D texture = null;
			foreach (string path in paths)
			{
				if (!ResourceLoader.Exists(path)) continue;
				texture = GD.Load<Texture2D>(path);
				break;
			}

			BillCache[denom] = texture;
			return texture;
		}

		private class PlayerCashRow
		{
			private static readonly StyleBox TurnStyle = UiTheme.MakeBox(UiTheme.Yellow, UiTheme.Yellow, 0, 0, 8, 4);
			private static readonly StyleBox IdleStyle = UiTheme.MakeBox(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 0, 8, 4);

			public PanelContainer Root { get; }

			private readonly Panel _swatch;
			private readonly Label _name;
			private readonly Label _money;
			private readonly HBoxContainer _bills;
			private readonly HBoxContainer _owned;
			private string _lastOwned = string.Empty;

			private int _lastMoney = int.MinValue;
			private bool _lastBankrupt;
			private bool _lastTurn;
			private Color _lastColor;

			public PlayerCashRow()
			{
				Root = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				Root.AddThemeStyleboxOverride("panel", IdleStyle);

				var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				column.AddThemeConstantOverride("separation", 2);
				Root.AddChild(column);

				var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				top.AddThemeConstantOverride("separation", 8);
				column.AddChild(top);

				_swatch = new Panel
				{
					CustomMinimumSize = new Vector2(16, 16),
					SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				top.AddChild(_swatch);

				_name = UiTheme.CreateBody("", 22);
				_name.AutowrapMode = TextServer.AutowrapMode.Off;
				_name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
				_name.MouseFilter = Control.MouseFilterEnum.Ignore;
				top.AddChild(_name);

				_money = UiTheme.CreateBody("", 22, null, HorizontalAlignment.Right);
				_money.AutowrapMode = TextServer.AutowrapMode.Off;
				_money.MouseFilter = Control.MouseFilterEnum.Ignore;
				top.AddChild(_money);

				_bills = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				_bills.AddThemeConstantOverride("separation", 6);
				column.AddChild(_bills);

				_owned = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				_owned.AddThemeConstantOverride("separation", 3);
				column.AddChild(_owned);
			}

			public void Update(PlayerState player, bool isTurn)
			{
				if (player.Color != _lastColor)
				{
					_swatch.AddThemeStyleboxOverride("panel", UiTheme.MakeBox(player.Color, Colors.Black, 0, 2, 0, 0));
					_lastColor = player.Color;
				}

				if (isTurn != _lastTurn)
				{
					Root.AddThemeStyleboxOverride("panel", isTurn ? TurnStyle : IdleStyle);
					_lastTurn = isTurn;
				}

				string status = player.IsBankrupt ? " (BANKRUPT)" : player.InJail ? " [JAIL]" : "";
				_name.Text = player.Name + status;
				_money.Text = player.IsBankrupt ? "" : $"₱{player.Money:N0}";

				Color color = player.IsBankrupt ? new Color(UiTheme.Cream, 0.4f)
					: isTurn ? UiTheme.Navy
					: UiTheme.Cream;
				_name.AddThemeColorOverride("font_color", color);
				_money.AddThemeColorOverride("font_color", color);

				RefreshOwned(player);

				if (player.Money != _lastMoney || player.IsBankrupt != _lastBankrupt)
				{
					RebuildBills(player);
					_lastMoney = player.Money;
					_lastBankrupt = player.IsBankrupt;
				}
			}

			private void RefreshOwned(PlayerState player)
			{
				var tiles = player.Properties.OrderBy(t => t.DeedId).ToList();
				string key = string.Join(",", tiles.Select(t => $"{t.DeedId}:{t.HouseCount}")) + (player.JailCards.Count > 0 ? "J" : "");
				if (key == _lastOwned) return;
				_lastOwned = key;

				foreach (Node child in _owned.GetChildren())
				{
					_owned.RemoveChild(child);
					child.QueueFree();
				}

				foreach (var tile in tiles)
				{
					var chip = new Panel
					{
						CustomMinimumSize = new Vector2(14, 14),
						TooltipText = tile.CanHaveBuildings ? $"{tile.Name} ({tile.HouseCount} of {BoardSpace.HotelLevel})" : tile.Name,
						MouseFilter = Control.MouseFilterEnum.Pass
					};
					chip.AddThemeStyleboxOverride("panel", UiTheme.MakeBox(UiTheme.TileColor(tile), Colors.Black, 0, 2, 0, 0));
					_owned.AddChild(chip);
				}

				if (player.JailCards.Count > 0)
				{
					var card = UiTheme.CreateBody($"FREE CARD x{player.JailCards.Count}", 16, UiTheme.Yellow);
					card.AutowrapMode = TextServer.AutowrapMode.Off;
					card.MouseFilter = Control.MouseFilterEnum.Ignore;
					_owned.AddChild(card);
				}
			}

			private void RebuildBills(PlayerState player)
			{
				foreach (Node child in _bills.GetChildren())
				{
					_bills.RemoveChild(child);
					child.QueueFree();
				}

				if (player.IsBankrupt) return;

				int remaining = player.Money;
				foreach (int denom in Denominations)
				{
					int count = remaining / denom;
					remaining %= denom;
					if (count > 0) AddBillStack(denom, count);
				}

				if (remaining > 0)
				{
					var coins = UiTheme.CreateBody($"+₱{remaining}", 18);
					coins.AutowrapMode = TextServer.AutowrapMode.Off;
					coins.MouseFilter = Control.MouseFilterEnum.Ignore;
					_bills.AddChild(coins);
				}
			}

			private void AddBillStack(int denom, int count)
			{
				var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				box.AddThemeConstantOverride("separation", 2);
				_bills.AddChild(box);

				var texture = LoadBill(denom);
				if (texture != null)
				{
					box.AddChild(new TextureRect
					{
						Texture = texture,
						CustomMinimumSize = new Vector2(36, 20),
						ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
						StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
						MouseFilter = Control.MouseFilterEnum.Ignore
					});
				}
				else
				{
					var label = UiTheme.CreateBody($"₱{denom}", 18);
					label.AutowrapMode = TextServer.AutowrapMode.Off;
					label.MouseFilter = Control.MouseFilterEnum.Ignore;
					box.AddChild(label);
				}

				var countLabel = UiTheme.CreateBody($"x{count}", 18);
				countLabel.AutowrapMode = TextServer.AutowrapMode.Off;
				countLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
				box.AddChild(countLabel);
			}
		}
	}
}