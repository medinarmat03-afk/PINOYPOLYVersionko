using Godot;
using System;

namespace PinoyPoly
{
	/// <summary>Owns the six die face sprites: shows one face and detects clicks on it. Null-safe.</summary>
	public class DiceDisplay
	{
		private readonly Sprite2D[] _faces;

		public DiceDisplay(params Sprite2D[] faces) => _faces = faces;

		public void Show(int number)
		{
			for (int i = 0; i < _faces.Length; i++)
				if (_faces[i] != null) _faces[i].Visible = (i == number - 1);
		}

		/// <summary>True if the screen position hits any currently visible die face.</summary>
		public bool IsClicked(Vector2 screenPosition)
		{
			foreach (Sprite2D die in _faces)
			{
				if (die == null || !die.Visible) continue;

				Vector2 localMouse = die.GetGlobalTransformWithCanvas().AffineInverse() * screenPosition;
				if (die.GetRect().HasPoint(localMouse)) return true;
			}
			return false;
		}
	}

	public partial class BoardManager : Node2D
	{
		[Export] public Sprite2D Board;
		[Export] public Sprite2D Player;
		[Export] public Sprite2D Die1;
		[Export] public Sprite2D Die2;
		[Export] public Sprite2D Die3;
		[Export] public Sprite2D Die4;
		[Export] public Sprite2D Die5;
		[Export] public Sprite2D Die6;
		[Export] public DiceController Dice;
		[Export] public Camera2D Camera;
		[Export] public int NameFontSize = 26;
		[Export] public bool UseDesignedBoard = true;

		// ---- Managers ----
		private BoardLayout _layout;
		private PlayerManager _playerMgr;
		private PropertyManager _propertyMgr;
		private TurnController _turnCtrl;

		// ---- UI ----
		private DiceDisplay _diceDisplay;
		private CardPopup _cardPopup;
		private PropertyPopup _propertyPopup;
		private PauseMenu _pauseMenu;
		private VictoryPopup _victoryPopup;
		private PlayerMoneyHud _moneyHud;
		private PixelHud _pixelHud;
		private BoardOverlay _boardOverlay;

		private Viewport _viewport;

		// ---- Board rotation ----
		private Tween _rotateTween;
		private int _rotationSteps;   // quarter turns, kept in 0..3

		// ---- HUD visibility ----
		private bool _hudHidden;

		public override void _Ready()
		{
			_diceDisplay = new DiceDisplay(Die1, Die2, Die3, Die4, Die5, Die6);
			_diceDisplay.Show(1);

			if (Camera != null) Camera.IgnoreRotation = false;   // Godot 4 cameras ignore rotation by default

			AudioManager.PlayMusic();   // looping background music (does nothing if already playing)

			BuildUI();
			BuildManagers();
			BuildBoardOverlay();
			WireEvents();
			StartNewGame();
		}

		// ------------------------------------------------------------------
		// Setup
		// ------------------------------------------------------------------

		private T AddUi<T>() where T : Node, new()
		{
			var node = new T();
			AddChild(node);
			return node;
		}

		private void BuildUI()
		{
			_cardPopup = AddUi<CardPopup>();
			_propertyPopup = AddUi<PropertyPopup>();
			_moneyHud = AddUi<PlayerMoneyHud>();
			_pauseMenu = AddUi<PauseMenu>();
			_victoryPopup = AddUi<VictoryPopup>();
			_pixelHud = AddUi<PixelHud>();
		}

		private void BuildManagers()
		{
			_layout = new BoardLayout(this, Board, Camera);
			_playerMgr = new PlayerManager(this, Player, _layout, NameFontSize);
			_propertyMgr = new PropertyManager(this, _layout);
			_turnCtrl = new TurnController(this, _playerMgr, _propertyMgr, Dice, _cardPopup, _propertyPopup);
		}

		private void BuildBoardOverlay()
		{
			if (Board == null) return;

			_boardOverlay = new BoardOverlay { DrawStaticArt = !UseDesignedBoard };
			_boardOverlay.Attach(Board);
		}

		/// <summary>All subscriptions in one place. UnwireEvents mirrors this with -=.</summary>
		private void WireEvents()
		{
			_pixelHud.OnPausePressed += _pauseMenu.TogglePause;
			_pixelHud.OnHudTogglePressed += ToggleHud;

			_playerMgr.OnHudUpdate += UpdateHud;
			_playerMgr.OnLog += LogEvent;
			_propertyMgr.OnHudUpdate += UpdateHud;
			_propertyMgr.OnLog += LogEvent;

			_turnCtrl.OnLog += LogEvent;
			_turnCtrl.OnHudUpdate += UpdateHud;
			_turnCtrl.OnVictory += HandleVictory;

			_viewport = GetViewport();
			_viewport.SizeChanged += _layout.FitCamera;
		}

		private void UnwireEvents()
		{
			if (_viewport != null && IsInstanceValid(_viewport) && _layout != null)
				_viewport.SizeChanged -= _layout.FitCamera;

			if (_pixelHud != null && _pauseMenu != null)
				_pixelHud.OnPausePressed -= _pauseMenu.TogglePause;

			if (_pixelHud != null)
				_pixelHud.OnHudTogglePressed -= ToggleHud;

			if (_playerMgr != null)
			{
				_playerMgr.OnHudUpdate -= UpdateHud;
				_playerMgr.OnLog -= LogEvent;
			}

			if (_propertyMgr != null)
			{
				_propertyMgr.OnHudUpdate -= UpdateHud;
				_propertyMgr.OnLog -= LogEvent;
			}

			if (_turnCtrl != null)
			{
				_turnCtrl.OnLog -= LogEvent;
				_turnCtrl.OnHudUpdate -= UpdateHud;
				_turnCtrl.OnVictory -= HandleVictory;
			}
		}

		/// <summary>Fresh game state so nothing leaks from a previous game.</summary>
		private void StartNewGame()
		{
			BoardData.ResetAll();
			CardDeck.Reset();
			_propertyMgr.Reset();
			_playerMgr.Reset();

			BoardData.PrintSummary();

			Camera?.MakeCurrent();
			_layout.FitCamera();
			Callable.From(_layout.FitCamera).CallDeferred();

			_playerMgr.SpawnPlayers();
			_propertyMgr.RegisterHouseDisplays();

			UpdateHud();
			LogEvent("Game started. Magandang bwelta!");
			AudioManager.Play(Sfx.Start);

			_turnCtrl.Start();   // only after players exist
		}

		// ------------------------------------------------------------------
		// Lifecycle
		// ------------------------------------------------------------------

		public override void _ExitTree()
		{
			_turnCtrl?.Stop();   // otherwise the loop keeps running after a scene reload
			_rotateTween?.Kill();
			UnwireEvents();
			_propertyMgr?.Reset();
			_playerMgr?.Reset();
			base._ExitTree();
		}

		public override void _UnhandledInput(InputEvent @event)
		{
			if (@event is InputEventKey { Pressed: true, Echo: false } rotKey)
			{
				switch (rotKey.Keycode)
				{
					case Key.Q: RotateBoard(-1); GetViewport().SetInputAsHandled(); return;
					case Key.E: RotateBoard(1);  GetViewport().SetInputAsHandled(); return;
					case Key.R: ResetRotation(); GetViewport().SetInputAsHandled(); return;
					case Key.H: ToggleHud();     GetViewport().SetInputAsHandled(); return;
					case Key.M: LogEvent(AudioManager.ToggleMute() ? "Sound off." : "Sound on."); GetViewport().SetInputAsHandled(); return;
				}
			}

			bool clickedDice = @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse
				&& (_diceDisplay.IsClicked(mouse.Position) || (Dice != null && Dice.IsClicked(mouse.Position)));

			bool pressedRollKey = @event is InputEventKey { Pressed: true, Echo: false } key
				&& (key.Keycode == Key.Space || key.Keycode == Key.Enter);

			if (!clickedDice && !pressedRollKey) return;

			_turnCtrl.RequestRoll();
			GetViewport().SetInputAsHandled();
		}

		// ------------------------------------------------------------------
		// Handlers
		// ------------------------------------------------------------------

		// ------------------------------------------------------------------
		// Board rotation (Q = counter-clockwise, E = clockwise, R = reset)
		// ------------------------------------------------------------------

		private void RotateBoard(int quarterTurns)
		{
			if (Camera == null) return;

			_rotationSteps += quarterTurns;
			float target = Mathf.DegToRad(90f * _rotationSteps);

			_rotateTween?.Kill();
			_rotateTween = CreateTween();
			_rotateTween.TweenProperty(Camera, "rotation", target, 0.35)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			_rotateTween.TweenCallback(Callable.From(NormalizeRotation));
		}

		/// <summary>Keeps the step count in 0..3 so reset never spins several times.</summary>
		private void NormalizeRotation()
		{
			_rotationSteps = ((_rotationSteps % 4) + 4) % 4;
			if (Camera != null) Camera.Rotation = Mathf.DegToRad(90f * _rotationSteps);
		}

		private void ResetRotation()
		{
			if (Camera == null) return;
			_rotationSteps = 0;

			_rotateTween?.Kill();
			_rotateTween = CreateTween();
			_rotateTween.TweenProperty(Camera, "rotation", 0f, 0.35)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		}

		// ------------------------------------------------------------------
		// HUD visibility (H key or the HIDE HUD button)
		// ------------------------------------------------------------------

		/// <summary>Hides or shows the cash panel and the game log completely.</summary>
		private void ToggleHud()
		{
			_hudHidden = !_hudHidden;
			_moneyHud?.SetHudVisible(!_hudHidden);
			_pixelHud?.SetLogVisible(!_hudHidden);
			_pixelHud?.SetHudToggleLabel(_hudHidden);
		}

		private void HandleVictory(PlayerState winner)
		{
			AudioManager.StopMusic();
			AudioManager.Play(Sfx.Win);
			_victoryPopup.ShowVictory(winner);
		}

		private void UpdateHud()
		{
			if (_playerMgr == null || _playerMgr.Players.Count == 0) return;

			_moneyHud?.UpdateHud(_playerMgr.Players, _playerMgr.CurrentTurnIndex);

			if (_boardOverlay != null)
			{
				_boardOverlay.HighlightIndex = _playerMgr.CurrentPlayer?.Position ?? -1;
				_boardOverlay.QueueRedraw();
			}
		}

		private void LogEvent(string msg)
		{
			GD.Print(msg);
			_pixelHud?.AddLog(msg);
		}
	}
}
