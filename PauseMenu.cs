using Godot;

namespace PinoyPoly
{
	public partial class PauseMenu : CanvasLayer
	{
		private Control _overlay;

		public override void _Ready()
		{
			Layer = 200;
			ProcessMode = ProcessModeEnum.Always;
			BuildUI();
			UnpauseGame();
		}

		private void BuildUI()
		{
			_overlay = new Control { Visible = false };
			_overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			AddChild(_overlay);

			_overlay.AddChild(UiTheme.CreateDim());

			var center = new CenterContainer();
			center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			_overlay.AddChild(center);

			var panel = UiTheme.CreatePanel(32);
			panel.CustomMinimumSize = new Vector2(440, 0);
			center.AddChild(panel);

			var column = new VBoxContainer();
			column.AddThemeConstantOverride("separation", 16);
			panel.AddChild(column);

			column.AddChild(UiTheme.CreateHeading("PAUSED"));
			column.AddChild(UiTheme.CreateButton("RESUME GAME", UiTheme.Green, UnpauseGame));
			column.AddChild(UiTheme.CreateButton("RESTART GAME", UiTheme.Blue, () => SceneNavigator.Restart(GetTree())));
			column.AddChild(UiTheme.CreateButton("PLAYER SELECTION", UiTheme.Blue, () => SceneNavigator.ToPlayerSelection(GetTree())));
			column.AddChild(UiTheme.CreateButton("MAIN MENU", UiTheme.Red, () => SceneNavigator.ToMainMenu(GetTree())));
		}

		public override void _UnhandledInput(InputEvent @event)
		{
			if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
			{
				TogglePause();
				GetViewport().SetInputAsHandled();
			}
		}

		public void TogglePause()
		{
			if (GetTree().Paused) UnpauseGame();
			else PauseGame();
		}

		public void PauseGame()
		{
			GetTree().Paused = true;
			if (_overlay != null) _overlay.Visible = true;
		}

		public void UnpauseGame()
		{
			GetTree().Paused = false;
			if (_overlay != null) _overlay.Visible = false;
		}
	}
}