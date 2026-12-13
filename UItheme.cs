using Godot;

namespace PinoyPoly
{
	public static class UiTheme
	{
		public const int Border = 3;
		public const int Radius = 0;
		public const int Shadow = 5;

		public static readonly Color Ground = new("0B1A33");
		public static readonly Color GroundLight = new("0F2C57");
		public static readonly Color Navy = new("12233F");
		public static readonly Color Cream = new("F0E3CB");
		public static readonly Color CreamBorder = new("D4C4A8");
		public static readonly Color Yellow = new("F5B000");
		public static readonly Color Green = new("2E8B57");
		public static readonly Color Blue = new("1B3A6B");
		public static readonly Color Red = new("C0392B");
		public static readonly Color Gray = new("7F8C8D");
		public static readonly Color White = new("FFFFFF");

		private static Font _display;
		private static Font _body;

		public static Font DisplayFont => _display ??= LoadFont("res://assets/fonts/PressStart2P-Regular.ttf");
		public static Font BodyFont => _body ??= LoadFont("res://assets/fonts/VT323-Regular.ttf");

		private static Font LoadFont(string path)
		{
			if (!ResourceLoader.Exists(path)) return ThemeDB.FallbackFont;
			var font = GD.Load<Font>(path);
			if (font is FontFile file) file.Antialiasing = TextServer.FontAntialiasing.None;
			return font;
		}

		public static StyleBoxFlat MakeBox(Color bg, Color border, int radius, int borderWidth,
			int marginX = 12, int marginY = 8, int shadowOffset = 0)
		{
			var box = new StyleBoxFlat
			{
				BgColor = bg,
				BorderColor = border,
				ContentMarginLeft = marginX,
				ContentMarginRight = marginX,
				ContentMarginTop = marginY,
				ContentMarginBottom = marginY
			};
			box.SetCornerRadiusAll(radius);
			box.SetBorderWidthAll(borderWidth);

			if (shadowOffset > 0)
			{
				box.ShadowColor = Colors.Black;
				box.ShadowOffset = new Vector2(shadowOffset, shadowOffset);
				box.ShadowSize = 1;
			}
			return box;
		}

		public static PanelContainer CreatePanel(int padding = 28, Color? border = null, Color? fill = null)
		{
			var panel = new PanelContainer { TextureFilter = CanvasItem.TextureFilterEnum.Nearest };

			bool accent = border.HasValue && border.Value.IsEqualApprox(Yellow);
			StyleBox style = (StyleBox)UiSprites.Panel(accent, padding)
				?? MakeBox(fill ?? Navy, border ?? Cream, Radius, Border, padding, padding, Shadow + 1);

			panel.AddThemeStyleboxOverride("panel", style);
			return panel;
		}

		public static ColorRect CreateBackdrop()
		{
			var rect = new ColorRect { Color = Ground };
			rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			return rect;
		}

		public static Control CreateDitherBackdrop()
		{
			var texture = UiSprites.Load("bg_dither_tile.png");
			if (texture == null) return CreateBackdrop();

			var rect = new TextureRect
			{
				Texture = texture,
				StretchMode = TextureRect.StretchModeEnum.Tile,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			return rect;
		}

		public static ColorRect CreateDim(float alpha = 0.7f)
		{
			var rect = new ColorRect { Color = new Color(0, 0, 0, alpha) };
			rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			return rect;
		}

		public static Label CreateHeading(string text, int size = 22, Color? color = null,
			HorizontalAlignment align = HorizontalAlignment.Center)
		{
			var label = new Label { Text = text, HorizontalAlignment = align };
			label.AddThemeFontOverride("font", DisplayFont);
			label.AddThemeFontSizeOverride("font_size", size);
			label.AddThemeColorOverride("font_color", color ?? Yellow);
			return label;
		}

		public static Label CreateBody(string text, int size = 22, Color? color = null,
			HorizontalAlignment align = HorizontalAlignment.Left)
		{
			var label = new Label { Text = text, HorizontalAlignment = align, AutowrapMode = TextServer.AutowrapMode.WordSmart };
			label.AddThemeFontOverride("font", BodyFont);
			label.AddThemeFontSizeOverride("font_size", size);
			label.AddThemeColorOverride("font_color", color ?? Cream);
			return label;
		}

		public static Button CreateButton(string text, Color color, System.Action onPressed,
			int fontSize = 12, float minWidth = 0)
		{
			var button = new Button
			{
				Text = text,
				CustomMinimumSize = new Vector2(minWidth, 48),
				FocusMode = Control.FocusModeEnum.None
			};
			StyleButton(button, color, fontSize);
			if (onPressed != null) button.Pressed += onPressed;
			AttachClickFx(button);
			return button;
		}

		public static Button CreateIconButton(string text, System.Action onPressed, int fontSize = 12)
		{
			var button = new Button
			{
				Text = text,
				Flat = true,
				FocusMode = Control.FocusModeEnum.None,
				CustomMinimumSize = new Vector2(28, 24),
				MouseDefaultCursorShape = Control.CursorShape.PointingHand
			};
			button.AddThemeFontOverride("font", DisplayFont);
			button.AddThemeFontSizeOverride("font_size", fontSize);
			button.AddThemeColorOverride("font_color", Yellow);
			button.AddThemeColorOverride("font_hover_color", Colors.White);
			button.AddThemeColorOverride("font_pressed_color", Colors.White);
			if (onPressed != null) button.Pressed += onPressed;
			AttachClickFx(button);
			return button;
		}

		/// <summary>
		/// Click feedback for a button: a click sound and a quick press "pop".
		/// Safe to call more than once on the same button. Use it on any button you build by hand.
		/// </summary>
		public static void AttachClickFx(Button button)
		{
			if (button == null || button.HasMeta("click_fx")) return;
			button.SetMeta("click_fx", true);

			button.ButtonDown += () =>
			{
				AudioManager.PlayClick();

				button.PivotOffset = button.Size / 2f;
				button.Scale = Vector2.One;

				var tween = button.CreateTween();
				tween.TweenProperty(button, "scale", new Vector2(0.93f, 0.93f), 0.05);
				tween.TweenProperty(button, "scale", Vector2.One, 0.10)
					.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			};
		}

		public static Color TileColor(BoardSpace tile) => tile.Type switch
		{
			SpaceType.Railroad => Gray,
			SpaceType.Utility => White,
			_ => tile.Group switch
			{
				StreetGroup.Brown => new Color("8B5A2B"),
				StreetGroup.LightBlue => new Color("8FD3F4"),
				StreetGroup.Pink => new Color("E86FB0"),
				StreetGroup.Orange => new Color("F39237"),
				StreetGroup.Red => new Color("D94A3D"),
				StreetGroup.Yellow => new Color("F7D14A"),
				StreetGroup.Green => new Color("3FA34D"),
				StreetGroup.DarkBlue => new Color("2B4C9B"),
				_ => Cream
			}
		};

		public static LineEdit CreateInput(string text, int maxLength = 30)
		{
			var input = new LineEdit
			{
				Text = text,
				MaxLength = maxLength,
				CustomMinimumSize = new Vector2(0, 48),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};

			StyleBox normal = (StyleBox)UiSprites.Input(false) ?? MakeBox(Cream, Colors.Black, Radius, Border, 14, 8);
			StyleBox focus = (StyleBox)UiSprites.Input(true) ?? MakeBox(Cream, Yellow, Radius, Border, 14, 8);
			input.AddThemeStyleboxOverride("normal", normal);
			input.AddThemeStyleboxOverride("focus", focus);
			input.AddThemeFontOverride("font", BodyFont);
			input.AddThemeFontSizeOverride("font_size", 22);
			input.AddThemeColorOverride("font_color", Navy);
			input.AddThemeColorOverride("font_placeholder_color", new Color(Navy, 0.5f));
			input.AddThemeColorOverride("caret_color", Navy);
			return input;
		}

		public static void StyleButton(Button button, Color color, int fontSize = 12, Color? textColor = null)
		{
			Color text = textColor ?? (color.IsEqualApprox(Yellow) || color.IsEqualApprox(Cream) || color.IsEqualApprox(White) ? Navy : Colors.White);

			button.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;

			if (!UiSprites.ApplyButton(button, color))
			{
				button.AddThemeStyleboxOverride("normal", ButtonBox(color, 0));
				button.AddThemeStyleboxOverride("hover", ButtonBox(color.Lightened(0.12f), 0));
				button.AddThemeStyleboxOverride("pressed", ButtonBox(color.Darkened(0.12f), 3));
				button.AddThemeStyleboxOverride("disabled", ButtonBox(color.Darkened(0.4f), 0));
				button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
			}

			button.AddThemeFontOverride("font", DisplayFont);
			button.AddThemeFontSizeOverride("font_size", fontSize);
			button.AddThemeColorOverride("font_color", text);
			button.AddThemeColorOverride("font_hover_color", text);
			button.AddThemeColorOverride("font_pressed_color", text);
			button.AddThemeColorOverride("font_disabled_color", new Color(text, 0.5f));

			button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
		}

		private static StyleBoxFlat ButtonBox(Color color, int pressed)
		{
			var box = MakeBox(color, Colors.Black, Radius, Border, 24, 14, Shadow - pressed);
			box.ContentMarginTop += pressed;
			box.ContentMarginBottom -= pressed;
			return box;
		}
	}
}