using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PinoyPoly
{
	public partial class CardPopup : CanvasLayer
	{
		private const int CardWidth = 480;
		private const int CardHeight = 314;

		private static readonly Dictionary<string, Texture2D> TextureCache = new();

		private Control _overlay;
		private Label _whoLabel;
		private Label _kindLabel;
		private TextureRect _image;
		private Control _fallback;
		private Label _fallbackText;

		private TaskCompletionSource<bool> _tcs;

		public override void _Ready()
		{
			Layer = 105;
			BuildUI();
			_overlay.Visible = false;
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
			column.AddThemeConstantOverride("separation", 10);
			panel.AddChild(column);

			_whoLabel = UiTheme.CreateHeading("", 12, UiTheme.Cream);
			_whoLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			_whoLabel.CustomMinimumSize = new Vector2(CardWidth, 0);
			column.AddChild(_whoLabel);

			_kindLabel = UiTheme.CreateHeading("", 14, UiTheme.Yellow);
			column.AddChild(_kindLabel);

			var area = new Control
			{
				CustomMinimumSize = new Vector2(CardWidth, CardHeight),
				SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
			};
			column.AddChild(area);

			_image = new TextureRect
			{
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				TextureFilter = CanvasItem.TextureFilterEnum.Linear
			};
			_image.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			area.AddChild(_image);

			_fallback = new CenterContainer();
			_fallback.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			area.AddChild(_fallback);

			_fallbackText = UiTheme.CreateBody("", 26, UiTheme.Cream, HorizontalAlignment.Center);
			_fallbackText.CustomMinimumSize = new Vector2(CardWidth - 40, 0);
			_fallback.AddChild(_fallbackText);

			var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new Vector2(0, 56) };
			column.AddChild(row);
			row.AddChild(UiTheme.CreateButton("OK", UiTheme.Green, Close, 14, 140));
		}

		public Task ShowCard(CardInfo card, string playerName)
		{
			_tcs?.TrySetResult(true);
			var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			_tcs = tcs;

			_whoLabel.Text = $"{playerName.ToUpper()} DREW";
			_kindLabel.Text = card.Title;

			Texture2D texture = LoadTexture(card.ImagePath);
			_image.Visible = texture != null;
			_fallback.Visible = texture == null;

			if (texture != null)
			{
				_image.Texture = texture;
			}
			else
			{
				GD.PushWarning($"[CardPopup] Missing card image: {card.ImagePath}");
				_fallbackText.Text = card.Description;
			}

			_overlay.Visible = true;
			return tcs.Task;
		}

		public void Close()
		{
			_overlay.Visible = false;
			_tcs?.TrySetResult(true);
		}

		private static Texture2D LoadTexture(string path)
		{
			if (TextureCache.TryGetValue(path, out var cached)) return cached;

			Texture2D texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
			TextureCache[path] = texture;
			return texture;
		}
	}
}