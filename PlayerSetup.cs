using Godot;
using System;
using System.Collections.Generic;

namespace PinoyPoly
{
	public partial class PlayerSetup : Control
	{
		private const int MinPlayers = 2;
		private const int MaxPlayers = 4;

		// Original scene paths mo.
		private const string MainMenuPath = "res://main_menu.tscn";
		private const string BoardPath = "res://node_2d.tscn";

		// Original retro colors.
		private static readonly Color Navy = new("12233F");
		private static readonly Color Cream = new("F0E3CB");
		private static readonly Color Yellow = new("F5B000");
		private static readonly Color RedBot = new("C0392B");

		// Original token color order.
		private static readonly Color[] TokenColors =
		{
			new("C0392B"),
			new("1B3A6B"),
			new("2E8B57"),
			new("F5B000")
		};

		private int count = 3;
		private bool isAiEnabled = true;

		private readonly List<Control> rows = new();
		private readonly List<LineEdit> inputs = new();
		private readonly List<Label> typeLabels = new();

		private Label countLabel;
		private Button minusButton;
		private Button plusButton;
		private Button aiButton;
		private Button backButton;
		private Button continueButton;
		private VBoxContainer playerList;

		public override void _Ready()
		{
			// Hanapin ang nodes kahit hindi naka-unique name (%).
			countLabel = FindNodeByName<Label>(this, "CountLabel");
			minusButton = FindNodeByName<Button>(this, "MinusButton");
			plusButton = FindNodeByName<Button>(this, "PlusButton");

			aiButton =
				FindNodeByName<Button>(this, "AIButton") ??
				FindNodeByName<Button>(this, "AI");

			backButton = FindNodeByName<Button>(this, "BackButton");

			continueButton =
				FindNodeByName<Button>(this, "ContinueButton") ??
				FindNodeByName<Button>(this, "ContinueButto");

			playerList = FindNodeByName<VBoxContainer>(this, "PlayerList");

			// Malinaw na error sa Output kung may kulang na node.
			if (countLabel == null ||
				minusButton == null ||
				plusButton == null ||
				aiButton == null ||
				backButton == null ||
				continueButton == null ||
				playerList == null)
			{
				GD.PushError(
					"PlayerSetup: May kulang na UI node. Kailangan ang " +
					"CountLabel, MinusButton, PlusButton, AIButton (o AI), " +
					"BackButton, ContinueButton (o ContinueButto), " +
                    "at VBoxContainer na PlayerList."
				);

				return;
			}

			StyleCard();

			StyleCircleButton(minusButton);
			StyleCircleButton(plusButton);
			StylePillButton(backButton, Colors.White);
			StylePillButton(continueButton, Yellow);

			// Tanggalin ang quotes kung naisama sa text sa Inspector.
			minusButton.Text = "-";
			plusButton.Text = "+";

			minusButton.Pressed += OnMinusPressed;
			plusButton.Pressed += OnPlusPressed;
			aiButton.Pressed += ToggleAi;
			backButton.Pressed += OnBack;
			continueButton.Pressed += OnContinue;

			BuildRows();
			SetCount(count);
			UpdateAiUi();
		}

		private void OnMinusPressed()
		{
			SetCount(count - 1);
		}

		private void OnPlusPressed()
		{
			SetCount(count + 1);
		}

		// Gumawa ng apat na row nang isang beses lang.
		// Ipapakita o itatago na lang ang rows kapag nagbago ang count.
		private void BuildRows()
		{
			// PlayerList ay nakalaan para sa generated player rows.
			foreach (Node child in playerList.GetChildren())
			{
				playerList.RemoveChild(child);
				child.QueueFree();
			}

			rows.Clear();
			inputs.Clear();
			typeLabels.Clear();

			for (int i = 0; i < MaxPlayers; i++)
			{
				var row = new HBoxContainer
				{
					Alignment = BoxContainer.AlignmentMode.Center
				};

				row.AddThemeConstantOverride("separation", 10);

				var swatch = new Panel
				{
					CustomMinimumSize = new Vector2(18, 18),
					SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
				};

				swatch.AddThemeStyleboxOverride(
					"panel",
					MakeBox(TokenColors[i], Navy, 5, 2)
				);

				var input = new LineEdit
				{
					CustomMinimumSize = new Vector2(240, 44),
					SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
					MaxLength = 30
				};

				input.AddThemeStyleboxOverride(
					"normal",
					MakeBox(Cream, new Color("E0CDA5"), 8, 1)
				);

				input.AddThemeStyleboxOverride(
					"focus",
					MakeBox(Cream, Navy, 8, 2)
				);

				input.AddThemeColorOverride("font_color", Navy);
				input.AddThemeColorOverride(
					"font_placeholder_color",
					new Color("8A7A5C")
				);

				input.TextChanged += text => FitFont(input, text);

				var typeLabel = new Label
				{
					CustomMinimumSize = new Vector2(65, 0),
					SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
					HorizontalAlignment = HorizontalAlignment.Center
				};

				typeLabel.AddThemeFontSizeOverride("font_size", 12);

				row.AddChild(swatch);
				row.AddChild(input);
				row.AddChild(typeLabel);
				playerList.AddChild(row);

				rows.Add(row);
				inputs.Add(input);
				typeLabels.Add(typeLabel);
			}
		}

		private void SetCount(int value)
		{
			count = Mathf.Clamp(value, MinPlayers, MaxPlayers);
			countLabel.Text = count.ToString();

			for (int i = 0; i < rows.Count; i++)
			{
				rows[i].Visible = i < count;
			}

			minusButton.Disabled = count == MinPlayers;
			plusButton.Disabled = count == MaxPlayers;

			UpdateRowLabels();
		}

		private void ToggleAi()
		{
			isAiEnabled = !isAiEnabled;
			UpdateAiUi();
		}

		private void UpdateAiUi()
		{
			aiButton.Text = isAiEnabled ? "AI: ON" : "AI: OFF";

			StylePillButton(aiButton, isAiEnabled ? RedBot : Cream);

			Color textColor = isAiEnabled ? Colors.White : Navy;
			aiButton.AddThemeColorOverride("font_color", textColor);
			aiButton.AddThemeColorOverride("font_hover_color", textColor);
			aiButton.AddThemeColorOverride("font_pressed_color", textColor);

			// Kung naka-Toggle Mode sa Inspector, panatilihing synchronized.
			if (aiButton.ToggleMode)
			{
				aiButton.SetPressedNoSignal(isAiEnabled);
			}

			UpdateRowLabels();
		}

		private void UpdateRowLabels()
		{
			for (int i = 0; i < inputs.Count; i++)
			{
				bool isAi = i > 0 && isAiEnabled;

				inputs[i].PlaceholderText = GetDefaultName(i, isAi);

				if (i == 0)
				{
					typeLabels[i].Text = "(YOU)";
					typeLabels[i].AddThemeColorOverride("font_color", Navy);
				}
				else if (isAi)
				{
					typeLabels[i].Text = "(BOT)";
					typeLabels[i].AddThemeColorOverride("font_color", RedBot);
				}
				else
				{
					typeLabels[i].Text = "(HUMAN)";
					typeLabels[i].AddThemeColorOverride("font_color", Navy);
				}
			}
		}

		private static string GetDefaultName(int index, bool isAi)
		{
			if (!isAi)
				return $"Player {index + 1}";

			return index switch
			{
				1 => "Bot Juan",
				2 => "Bot Pedro",
				3 => "Bot Mario",
				_ => $"Bot {index + 1}"
			};
		}

		private static void FitFont(LineEdit input, string text)
		{
			const int baseSize = 16;
			const int minSize = 10;

			Font font = input.GetThemeFont("font");
			if (font == null)
				return;

			float available = input.CustomMinimumSize.X - 24;
			float width = font.GetStringSize(
				text,
				HorizontalAlignment.Left,
				-1,
				baseSize
			).X;

			int size = width <= available || width <= 0
				? baseSize
				: Mathf.Max(minSize, (int)(baseSize * available / width));

			input.AddThemeFontSizeOverride("font_size", size);
		}

		private void OnBack()
		{
			GetTree().ChangeSceneToFile(MainMenuPath);
		}

		private void OnContinue()
		{
			if (inputs.Count < count)
			{
				GD.PushError("PlayerSetup: Hindi nabuo ang player rows.");
				return;
			}

			GameSettings.Clear();

			for (int i = 0; i < count; i++)
			{
				bool isAi = i > 0 && isAiEnabled;
				string playerName = inputs[i].Text.Trim();

				if (string.IsNullOrEmpty(playerName))
					playerName = GetDefaultName(i, isAi);

				GameSettings.AddPlayer(
					playerName,
					TokenColors[i],
					isAi
				);
			}

			GetTree().ChangeSceneToFile(BoardPath);
		}

		// ---------- Original retro styling ----------

		private static StyleBoxFlat MakeBox(
			Color bg,
			Color border,
			int radius,
			int borderWidth
		)
		{
			var box = new StyleBoxFlat
			{
				BgColor = bg,
				BorderColor = border,
				CornerRadiusTopLeft = radius,
				CornerRadiusTopRight = radius,
				CornerRadiusBottomLeft = radius,
				CornerRadiusBottomRight = radius,
				ContentMarginLeft = 12,
				ContentMarginRight = 12
			};

			box.SetBorderWidthAll(borderWidth);
			return box;
		}

		private void StyleCard()
		{
			var card =
				GetNodeOrNull<PanelContainer>("Center/Card") ??
				FindNodeByName<PanelContainer>(this, "Card");

			if (card == null)
			{
				GD.PushWarning(
                    "PlayerSetup: Hindi nahanap ang PanelContainer na Card."
				);
				return;
			}

			var box = MakeBox(Colors.White, Navy, 20, 2);
			box.ShadowColor = Navy;
			box.ShadowOffset = new Vector2(8, 8);
			box.ShadowSize = 0;

			card.AddThemeStyleboxOverride("panel", box);
		}

		private static void StyleCircleButton(Button button)
		{
			button.CustomMinimumSize = new Vector2(44, 44);

			var box = MakeBox(Cream, Navy, 22, 2);

			button.AddThemeStyleboxOverride("normal", box);
			button.AddThemeStyleboxOverride("hover", box);
			button.AddThemeStyleboxOverride("pressed", box);
			button.AddThemeStyleboxOverride("disabled", box);
			button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

			button.AddThemeColorOverride("font_color", Navy);
			button.AddThemeColorOverride("font_hover_color", Navy);
			button.AddThemeColorOverride("font_pressed_color", Navy);
			button.AddThemeColorOverride(
				"font_disabled_color",
				new Color("12233F", 0.35f)
			);

			button.MouseDefaultCursorShape =
				Control.CursorShape.PointingHand;
		}

		private static void StylePillButton(Button button, Color background)
		{
			button.CustomMinimumSize = new Vector2(0, 54);

			var box = MakeBox(background, Navy, 12, 2);
			box.ContentMarginLeft = 24;
			box.ContentMarginRight = 24;
			box.ShadowColor = Navy;
			box.ShadowOffset = new Vector2(4, 4);
			box.ShadowSize = 0;

			button.AddThemeStyleboxOverride("normal", box);
			button.AddThemeStyleboxOverride("hover", box);
			button.AddThemeStyleboxOverride("pressed", box);
			button.AddThemeColorOverride("font_color", Navy);

			button.MouseDefaultCursorShape =
				Control.CursorShape.PointingHand;
		}

		private static T FindNodeByName<T>(Node parent, string nodeName)
			where T : Node
		{
			if (parent is T match &&
				parent.Name.ToString().Equals(
					nodeName,
					StringComparison.OrdinalIgnoreCase
				))
			{
				return match;
			}

			foreach (Node child in parent.GetChildren())
			{
				T found = FindNodeByName<T>(child, nodeName);

				if (found != null)
					return found;
			}

			return null;
		}
	}
}
