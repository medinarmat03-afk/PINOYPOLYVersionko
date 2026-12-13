using Godot;
using System.Collections.Generic;

namespace PinoyPoly
{
	public partial class PlayerSelection : Control
	{
		private const int MinPlayers = PlayerManager.MinPlayers;
		private const int MaxPlayers = PlayerManager.MaxPlayers;

		private readonly string[] _names = { "Player 1", "Player 2", "Player 3", "Player 4" };
		private readonly bool[] _isAi = { false, true, true, true };

		private readonly List<Control> _rows = new();
		private readonly List<LineEdit> _inputs = new();
		private readonly List<Button> _typeButtons = new();

		private int _playerCount = 3;
		private Label _countLabel;
		private Button _minusButton;
		private Button _plusButton;

		public override void _Ready()
		{
			foreach (Node child in GetChildren())
			{
				RemoveChild(child);
				child.QueueFree();
			}

			SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			Build();
			ApplyCount();
		}

		private void Build()
		{
			AddChild(UiTheme.CreateDitherBackdrop());

			var center = new CenterContainer();
			center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			AddChild(center);

			var panel = UiTheme.CreatePanel(32);
			panel.CustomMinimumSize = new Vector2(640, 0);
			center.AddChild(panel);

			var column = new VBoxContainer();
			column.AddThemeConstantOverride("separation", 20);
			panel.AddChild(column);

			column.AddChild(UiTheme.CreateHeading("WHO'S PLAYING?", 22, UiTheme.Yellow, HorizontalAlignment.Left));
			column.AddChild(UiTheme.CreateBody("PinoyPoly takes up to 4 players", 22));
			column.AddChild(BuildCounter());

			var rows = new VBoxContainer();
			rows.AddThemeConstantOverride("separation", 14);
			column.AddChild(rows);

			for (int i = 0; i < MaxPlayers; i++)
				rows.AddChild(BuildRow(i));

			column.AddChild(BuildFooter());
		}

		private Control BuildCounter()
		{
			var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			row.AddThemeConstantOverride("separation", 24);

			_minusButton = UiTheme.CreateButton("-", UiTheme.Cream, OnMinus, 16, 56);
			row.AddChild(_minusButton);

			_countLabel = UiTheme.CreateHeading("3", 28, Colors.White);
			_countLabel.CustomMinimumSize = new Vector2(48, 0);
			row.AddChild(_countLabel);

			_plusButton = UiTheme.CreateButton("+", UiTheme.Cream, OnPlus, 16, 56);
			row.AddChild(_plusButton);

			return row;
		}

		private Control BuildRow(int index)
		{
			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 14);

			var swatch = new Panel
			{
				CustomMinimumSize = new Vector2(24, 24),
				SizeFlagsVertical = SizeFlags.ShrinkCenter
			};
			swatch.AddThemeStyleboxOverride("panel", UiTheme.MakeBox(PlayerManager.DefaultColors[index], Colors.Black, 0, 3, 0, 0));
			row.AddChild(swatch);

			var input = UiTheme.CreateInput(_names[index]);
			input.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			input.TextChanged += text => _names[index] = text;
			row.AddChild(input);
			_inputs.Add(input);

			Button typeButton;
			if (index == 0)
			{
				typeButton = UiTheme.CreateButton("YOU", UiTheme.White, null, 11, 104);
				typeButton.Disabled = true;
			}
			else
			{
				typeButton = UiTheme.CreateButton("", UiTheme.Red, () => ToggleType(index), 11, 104);
			}
			row.AddChild(typeButton);
			_typeButtons.Add(typeButton);

			_rows.Add(row);
			RefreshType(index);
			return row;
		}

		private Control BuildFooter()
		{
			var footer = new HBoxContainer();

			footer.AddChild(UiTheme.CreateButton("< BACK", UiTheme.Cream, () => SceneNavigator.ToMainMenu(GetTree()), 14, 160));

			var spacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			footer.AddChild(spacer);

			footer.AddChild(UiTheme.CreateButton("CONTINUE >", UiTheme.Yellow, OnContinue, 14, 200));
			return footer;
		}

		private void OnMinus()
		{
			if (_playerCount <= MinPlayers) return;
			_playerCount--;
			ApplyCount();
		}

		private void OnPlus()
		{
			if (_playerCount >= MaxPlayers) return;
			_playerCount++;
			ApplyCount();
		}

		private void ToggleType(int index)
		{
			_isAi[index] = !_isAi[index];
			RefreshType(index);
		}

		private void RefreshType(int index)
		{
			if (index == 0) return;

			bool bot = _isAi[index];
			var button = _typeButtons[index];
			button.Text = bot ? "BOT" : "HUMAN";
			UiTheme.StyleButton(button, bot ? UiTheme.Red : UiTheme.Green, 11);
			_inputs[index].PlaceholderText = bot ? $"Bot {index + 1}" : $"Player {index + 1}";
		}

		private void ApplyCount()
		{
			_countLabel.Text = _playerCount.ToString();
			_minusButton.Disabled = _playerCount == MinPlayers;
			_plusButton.Disabled = _playerCount == MaxPlayers;

			for (int i = 0; i < _rows.Count; i++)
				_rows[i].Visible = i < _playerCount;
		}

		private void OnContinue()
		{
			GameSettings.Clear();

			for (int i = 0; i < _playerCount; i++)
			{
				bool isAi = i > 0 && _isAi[i];
				string name = _names[i].Trim();

				if (string.IsNullOrEmpty(name))
					name = isAi ? $"Bot {i + 1}" : $"Player {i + 1}";

				GameSettings.AddPlayer(name, PlayerManager.DefaultColors[i], isAi);
			}

			SceneNavigator.ToGame(GetTree());
		}
	}
}
