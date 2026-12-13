using Godot;
using System;
using System.Collections.Generic;

namespace PinoyPoly
{
	public partial class PixelHud : CanvasLayer
	{
		private const int MaxLogLines = 3;
		private const float ExpandedTop = -230f;
		private const float MinimizedTop = -64f;

		public event Action OnPausePressed;
		public event Action OnHudTogglePressed;

		private readonly Queue<string> _lines = new();

		private PanelContainer _logPanel;
		private VBoxContainer _logContent;
		private Label _logLabel;
		private Button _minimizeBtn;
		private Button _hudToggleBtn;
		private bool _isMinimized;

		public override void _Ready()
		{
			Layer = 15;
			BuildPauseButton();
			BuildHudToggleButton();
			BuildLog();
		}

		private void BuildPauseButton()
		{
			var pause = UiTheme.CreateButton("PAUSE", UiTheme.Blue, () => OnPausePressed?.Invoke(), 12, 120);
			pause.AnchorLeft = 1f;
			pause.AnchorRight = 1f;
			pause.AnchorTop = 0f;
			pause.AnchorBottom = 0f;
			pause.OffsetLeft = -132;
			pause.OffsetRight = -12;
			pause.OffsetTop = 12;
			pause.OffsetBottom = 60;
			pause.GrowHorizontal = Control.GrowDirection.Begin;
			AddChild(pause);
		}

		/// <summary>Sits under PAUSE. Hides or shows the cash panel and the game log completely.</summary>
		private void BuildHudToggleButton()
		{
			_hudToggleBtn = UiTheme.CreateButton("HIDE HUD", UiTheme.Gray, () => OnHudTogglePressed?.Invoke(), 10, 120);
			_hudToggleBtn.AnchorLeft = 1f;
			_hudToggleBtn.AnchorRight = 1f;
			_hudToggleBtn.AnchorTop = 0f;
			_hudToggleBtn.AnchorBottom = 0f;
			_hudToggleBtn.OffsetLeft = -132;
			_hudToggleBtn.OffsetRight = -12;
			_hudToggleBtn.OffsetTop = 68;
			_hudToggleBtn.OffsetBottom = 116;
			_hudToggleBtn.GrowHorizontal = Control.GrowDirection.Begin;
			AddChild(_hudToggleBtn);
		}

		/// <summary>Shows or hides the whole game log panel (not just its text).</summary>
		public void SetLogVisible(bool visible)
		{
			if (_logPanel != null) _logPanel.Visible = visible;
		}

		/// <summary>Keeps the toggle button label in sync with the HUD state.</summary>
		public void SetHudToggleLabel(bool hudHidden)
		{
			if (_hudToggleBtn != null) _hudToggleBtn.Text = hudHidden ? "SHOW HUD" : "HIDE HUD";
		}

		private void BuildLog()
		{
			_logPanel = UiTheme.CreatePanel(10, UiTheme.Yellow);
			_logPanel.AnchorLeft = 0f;
			_logPanel.AnchorRight = 0f;
			_logPanel.AnchorTop = 1f;
			_logPanel.AnchorBottom = 1f;
			_logPanel.OffsetLeft = 12;
			_logPanel.OffsetRight = 292;
			_logPanel.OffsetTop = ExpandedTop;
			_logPanel.OffsetBottom = -12;
			_logPanel.GrowHorizontal = Control.GrowDirection.End;
			_logPanel.GrowVertical = Control.GrowDirection.Begin;
			AddChild(_logPanel);

			var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			column.AddThemeConstantOverride("separation", 4);
			_logPanel.AddChild(column);

			var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			column.AddChild(header);

			var title = UiTheme.CreateHeading("GAME LOG", 10, UiTheme.Yellow, HorizontalAlignment.Left);
			title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			title.MouseFilter = Control.MouseFilterEnum.Ignore;
			header.AddChild(title);

			_minimizeBtn = UiTheme.CreateIconButton("-", ToggleMinimize, 12);
			header.AddChild(_minimizeBtn);

			_logContent = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			column.AddChild(_logContent);

			_logLabel = UiTheme.CreateBody("", 18, UiTheme.Cream);
			_logLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
			_logContent.AddChild(_logLabel);
		}

		public void ToggleMinimize()
		{
			_isMinimized = !_isMinimized;
			_logContent.Visible = !_isMinimized;
			_minimizeBtn.Text = _isMinimized ? "+" : "-";
			_logPanel.OffsetTop = _isMinimized ? MinimizedTop : ExpandedTop;
		}

		public void AddLog(string text)
		{
			if (string.IsNullOrWhiteSpace(text) || _logLabel == null) return;

			_lines.Enqueue(text.Trim());
			while (_lines.Count > MaxLogLines)
				_lines.Dequeue();

			_logLabel.Text = string.Join("\n", _lines);
		}
	}
}