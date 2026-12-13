using Godot;

namespace PinoyPoly
{
	/// Shared pixel-theme colors + font loader
	public static class PixelTheme
	{
		public static readonly Color Ink      = new Color("1B1B2F");
		public static readonly Color Cream    = new Color("F4E9C8");
		public static readonly Color Shadow   = new Color(0, 0, 0, 0.35f);
		public static readonly Color Wood     = new Color("6B4423");
		public static readonly Color WoodDark = new Color("3B2412");
		public static readonly Color Grass1   = new Color("8CC65C");
		public static readonly Color Grass2   = new Color("7DB84F");
		public static readonly Color Gold     = new Color("F7C948");
		public static readonly Color RedPx    = new Color("D94A3D");
		public static readonly Color BluePx   = new Color("3E6FD8");

		private static Font _font;

		public static Font LoadFont()
		{
			if (_font != null) return _font;

			string[] paths =
			{
				"res://assets/fonts/PressStart2P-Regular.ttf",
				"res://assets/fonts/PressStart2P.ttf",
				"res://fonts/PressStart2P-Regular.ttf"
			};

			foreach (var p in paths)
			{
				if (ResourceLoader.Exists(p))
				{
					var f = GD.Load<FontFile>(p);
					f.Antialiasing = TextServer.FontAntialiasing.None;
					_font = f;
					return _font;
				}
			}

			_font = ThemeDB.FallbackFont;
			return _font;
		}
	}

	public class BoardStyling
	{
		public void ApplyTheme(Node2D boardManager, Sprite2D boardSprite)
		{
			if (boardManager == null || boardSprite == null || boardSprite.Texture == null) return;

			// Crisp pixels for everything under BoardManager (board, dice, tokens, houses)
			boardManager.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;

			Vector2 size = boardSprite.Texture.GetSize();
			var overlay = new PixelBoardOverlay
			{
				Name = "PixelBoardOverlay",
				BoardSize = size,
				Position = boardSprite.Centered ? boardSprite.Offset : boardSprite.Offset + size / 2f
			};

			// Child of the Board sprite = drawn right after the board,
			// but BEFORE dice/tokens/houses (they stay on top)
			boardSprite.AddChild(overlay);
		}
	}
}