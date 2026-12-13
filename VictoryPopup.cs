using Godot;

namespace PinoyPoly
{
	public partial class VictoryPopup : CanvasLayer
	{
		private PanelContainer _cardPanel;
		private Label _lblTrophy;
		private Label _lblWinnerName;
		private Label _lblMoney;

		private Tween _popTween;
		private Tween _pulseTween;

		public override void _Ready()
		{
			Layer = 150;                           // above HUD (15-20) and popups (105), below Pause (200)
			ProcessMode = ProcessModeEnum.Always;
			BuildUI();
			Visible = false;
		}

		public override void _ExitTree()
		{
			_popTween?.Kill();
			_pulseTween?.Kill();
			base._ExitTree();
		}

		private void BuildUI()
		{
			var overlay = new Control { AnchorRight = 1, AnchorBottom = 1 };
			AddChild(overlay);

			overlay.AddChild(new ColorRect { AnchorRight = 1, AnchorBottom = 1, Color = new Color(0, 0, 0, 0.8f) });

			var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
			overlay.AddChild(center);

			_cardPanel = new PanelContainer
			{
				CustomMinimumSize = new Vector2(480, 420),
				PivotOffset = new Vector2(240, 210)   // zoom-bounce pivots around the center
			};
			_cardPanel.AddThemeStyleboxOverride("panel", UiTheme.MakeBox(UiTheme.Navy, UiTheme.Yellow, 16, 3, 24, 24));
			center.AddChild(_cardPanel);

			var vbox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			vbox.AddThemeConstantOverride("separation", 16);
			_cardPanel.AddChild(vbox);

			_lblTrophy = new Label { Text = "🏆", HorizontalAlignment = HorizontalAlignment.Center, PivotOffset = new Vector2(30, 30) };
			_lblTrophy.AddThemeFontSizeOverride("font_size", 64);
			vbox.AddChild(_lblTrophy);

			vbox.AddChild(MakeLabel("VICTORY!", 32, UiTheme.Yellow));
			_lblWinnerName = MakeLabel("", 28, Colors.White);
			vbox.AddChild(_lblWinnerName);
			_lblMoney = MakeLabel("", 20, Colors.LightGreen);
			vbox.AddChild(_lblMoney);

			var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			buttons.AddThemeConstantOverride("separation", 16);
			vbox.AddChild(buttons);

			AddButton(buttons, "REPLAY", UiTheme.Green, () => SceneNavigator.Restart(GetTree()));
			AddButton(buttons, "PLAYERS", UiTheme.Blue, () => SceneNavigator.ToPlayerSelection(GetTree()));
			AddButton(buttons, "MAIN MENU", UiTheme.Red, () => SceneNavigator.ToMainMenu(GetTree()));
		}

		private static Label MakeLabel(string text, int size, Color color)
		{
			var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
			label.AddThemeFontSizeOverride("font_size", size);
			label.AddThemeColorOverride("font_color", color);
			return label;
		}

		private static void AddButton(Container parent, string text, Color color, System.Action onPressed)
		{
			var button = new Button { Text = text, CustomMinimumSize = new Vector2(130, 46), FocusMode = Control.FocusModeEnum.None };
			UiTheme.StyleButton(button, color, 14);
			button.Pressed += onPressed;
			UiTheme.AttachClickFx(button);
			parent.AddChild(button);
		}

		public void ShowVictory(PlayerState winner)
		{
			_lblWinnerName.Text = $"{winner.Name} WINS!";
			_lblWinnerName.AddThemeColorOverride("font_color", winner.Color);
			_lblMoney.Text = $"Final Net Worth: ₱{winner.Money:N0}";

			Visible = true;

			_cardPanel.Scale = new Vector2(0.2f, 0.2f);
			_cardPanel.Modulate = new Color(1, 1, 1, 0);

			_popTween?.Kill();
			_popTween = CreateTween().SetParallel(true);
			_popTween.TweenProperty(_cardPanel, "scale", Vector2.One, 0.5)
				.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			_popTween.TweenProperty(_cardPanel, "modulate:a", 1.0f, 0.3);

			_pulseTween?.Kill();
			_pulseTween = CreateTween().SetLoops();
			_pulseTween.TweenProperty(_lblTrophy, "scale", new Vector2(1.25f, 1.25f), 0.6);
			_pulseTween.TweenProperty(_lblTrophy, "scale", Vector2.One, 0.6);
		}
	}
}