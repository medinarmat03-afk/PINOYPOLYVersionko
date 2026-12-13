using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PinoyPoly
{
	public partial class PropertyPopup : CanvasLayer
	{
		private const int CardWidth = 270;
		private const int CardHeight = 412;

		private static readonly Dictionary<string, Texture2D> TextureCache = new();

		private Control _overlay;
		private Label _whoLabel;
		private Label _actionLabel;
		private TextureRect _cardImage;
		private Control _fallback;
		private Label _fallbackName;
		private Label _fallbackDetails;
		private Label _infoLabel;
		private Button _primaryButton;
		private Button _secondaryButton;

		private Action _primaryAction;
		private Action _secondaryAction;

		private TaskCompletionSource<bool> _buyTcs;
		private TaskCompletionSource<int> _buildTcs;
		private TaskCompletionSource<bool> _noticeTcs;

		public override void _Ready()
		{
			Layer = 105;
			BuildUI();
			Hide();
		}

		private void BuildUI()
		{
			_overlay = new Control();
			_overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			AddChild(_overlay);

			_overlay.AddChild(UiTheme.CreateDim(0.6f));

			var center = new CenterContainer();
			center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			_overlay.AddChild(center);

			var panel = UiTheme.CreatePanel(20);
			center.AddChild(panel);

			var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			column.AddThemeConstantOverride("separation", 8);
			panel.AddChild(column);

			_whoLabel = UiTheme.CreateHeading("", 12, UiTheme.Cream);
			_whoLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			_whoLabel.CustomMinimumSize = new Vector2(CardWidth + 40, 0);
			column.AddChild(_whoLabel);

			_actionLabel = UiTheme.CreateHeading("", 14, UiTheme.Yellow);
			_actionLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			column.AddChild(_actionLabel);

			var area = new Control
			{
				CustomMinimumSize = new Vector2(CardWidth, CardHeight),
				SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
			};
			column.AddChild(area);

			_cardImage = new TextureRect
			{
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				TextureFilter = CanvasItem.TextureFilterEnum.Linear
			};
			_cardImage.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			area.AddChild(_cardImage);

			_fallback = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			_fallback.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			area.AddChild(_fallback);

			_fallbackName = UiTheme.CreateBody("", 26, UiTheme.Cream, HorizontalAlignment.Center);
			_fallback.AddChild(_fallbackName);
			_fallbackDetails = UiTheme.CreateBody("", 22, UiTheme.Cream, HorizontalAlignment.Center);
			_fallback.AddChild(_fallbackDetails);

			_infoLabel = UiTheme.CreateBody("", 20, UiTheme.Cream, HorizontalAlignment.Center);
			_infoLabel.AutowrapMode = TextServer.AutowrapMode.Off;
			_infoLabel.CustomMinimumSize = new Vector2(0, 24);
			column.AddChild(_infoLabel);

			var row = new HBoxContainer
			{
				Alignment = BoxContainer.AlignmentMode.Center,
				CustomMinimumSize = new Vector2(0, 56)
			};
			row.AddThemeConstantOverride("separation", 14);
			column.AddChild(row);

			_primaryButton = UiTheme.CreateButton("", UiTheme.Green, () => _primaryAction?.Invoke(), 14, 140);
			row.AddChild(_primaryButton);
			_secondaryButton = UiTheme.CreateButton("", UiTheme.Red, () => _secondaryAction?.Invoke(), 14, 140);
			row.AddChild(_secondaryButton);
		}

		public Task<bool> ShowProperty(int tileIndex, PlayerState player, BoardSpace space)
		{
			_buyTcs?.TrySetResult(false);
			var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			_buyTcs = tcs;

			Present(player, space, "BUY PROPERTY?", $"Price ₱{space.Price:N0}  |  Cash ₱{player.Money:N0}");
			SetButtons("BUY", UiTheme.Green, () => Finish(tcs, true), "PASS", UiTheme.Red, () => Finish(tcs, false));
			return tcs.Task;
		}

		public Task<int> ShowBuildOptions(int tileIndex, PlayerState player, BoardSpace space)
		{
			_buildTcs?.TrySetResult(0);
			var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
			_buildTcs = tcs;

			string next = space.HouseCount >= BoardSpace.MaxHouses
				? "Hotel"
				: $"Kubo {space.HouseCount + 1} of {BoardSpace.MaxHouses}";

			Present(player, space, "BUILD HERE?", $"{next}  ₱{space.NextBuildCost:N0}  |  Cash ₱{player.Money:N0}");
			SetButtons("BUILD", UiTheme.Green, () => Finish(tcs, 1), "SKIP", UiTheme.Gray, () => Finish(tcs, 0));
			return tcs.Task;
		}

		public async Task ShowNotice(PlayerState player, BoardSpace space, string headline, string detail, double seconds = 2.2)
		{
			_noticeTcs?.TrySetResult(true);
			var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			_noticeTcs = tcs;

			Present(player, space, headline, detail);
			SetButtons("OK", UiTheme.Blue, () => Finish(tcs, true), null, UiTheme.Gray, null);

			_ = CloseAfterAsync(tcs, seconds);
			await tcs.Task;
		}

		private async Task CloseAfterAsync(TaskCompletionSource<bool> tcs, double seconds)
		{
			if (!IsInsideTree()) return;

			await ToSignal(GetTree().CreateTimer(seconds, false), SceneTreeTimer.SignalName.Timeout);

			if (tcs.Task.IsCompleted) return;

			if (_noticeTcs == tcs) Hide();
			tcs.TrySetResult(true);
		}

		private void Finish<T>(TaskCompletionSource<T> tcs, T value)
		{
			Hide();
			tcs.TrySetResult(value);
		}

		private void Present(PlayerState player, BoardSpace space, string action, string info)
		{
			_whoLabel.Text = player.Name.ToUpper();
			_actionLabel.Text = action;
			_infoLabel.Text = info;
			LoadDeed(space);
			_overlay.Visible = true;
		}

		private void SetButtons(string primaryText, Color primaryColor, Action primary,
			string secondaryText, Color secondaryColor, Action secondary)
		{
			_primaryAction = primary;
			_secondaryAction = secondary;

			_primaryButton.Text = primaryText;
			UiTheme.StyleButton(_primaryButton, primaryColor, 14);

			_secondaryButton.Visible = secondaryText != null;
			if (secondaryText == null) return;

			_secondaryButton.Text = secondaryText;
			UiTheme.StyleButton(_secondaryButton, secondaryColor, 14);
		}

		private void LoadDeed(BoardSpace space)
		{
			string path = space.DeedImagePath;   // the space knows its own deed image
			Texture2D texture = LoadTexture(path);

			_cardImage.Visible = texture != null;
			_fallback.Visible = texture == null;

			if (texture != null)
			{
				_cardImage.Texture = texture;
				return;
			}

			GD.PushWarning($"[PropertyPopup] Missing deed image: {path}");
			_fallbackName.Text = space.Name;
			_fallbackDetails.Text = $"Price ₱{space.Price:N0}\nRent ₱{space.Rent0:N0}";
		}

		private static Texture2D LoadTexture(string path)
		{
			if (TextureCache.TryGetValue(path, out var cached)) return cached;

			Texture2D texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
			TextureCache[path] = texture;
			return texture;
		}

		private new void Hide()
		{
			if (_overlay != null) _overlay.Visible = false;
		}
	}
}
