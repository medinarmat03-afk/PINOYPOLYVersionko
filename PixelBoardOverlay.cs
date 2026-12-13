using Godot;

namespace PinoyPoly
{
	public partial class PixelBoardOverlay : Node2D
	{
		// Measured from your 736x736 board.png (left/right column width, top/bottom row height)
		public const float CornerW = 0.143f;
		public const float CornerH = 0.117f;

		public Vector2 BoardSize = new Vector2(736, 736);

		private Font _font;
		private const int Px = 4; // "pixel" block size

		// Street band colors
		private static readonly Color Brown     = new Color("8B5A2B");
		private static readonly Color LightBlue = new Color("8FD3F4");
		private static readonly Color Pink      = new Color("E86FB0");
		private static readonly Color Orange    = new Color("F39237");
		private static readonly Color Red       = new Color("D94A3D");
		private static readonly Color Yellow    = new Color("F7D14A");
		private static readonly Color Green     = new Color("3FA34D");
		private static readonly Color DarkBlue  = new Color("2B4C9B");

		public override void _Ready()
		{
			_font = PixelTheme.LoadFont();
			QueueRedraw();
		}

		public override void _Draw()
		{
			float w = BoardSize.X, h = BoardSize.Y;
			float L = -w / 2f, T = -h / 2f;
			float cw = w * CornerW, ch = h * CornerH;

			// 1. Wooden pixel frame around the board
			PixelBox(new Rect2(L, T, w, h).Grow(14), PixelTheme.Wood, PixelTheme.WoodDark, 6, true);

			// 2. Checkered grass center
			var inner = new Rect2(L + cw, T + ch, w - 2 * cw, h - 2 * ch);
			int block = 16;
			for (float y = inner.Position.Y; y < inner.End.Y; y += block)
			{
				for (float x = inner.Position.X; x < inner.End.X; x += block)
				{
					bool alt = ((int)((x - inner.Position.X) / block) + (int)((y - inner.Position.Y) / block)) % 2 == 0;
					float bw = Mathf.Min(block, inner.End.X - x);
					float bh = Mathf.Min(block, inner.End.Y - y);
					DrawRect(new Rect2(x, y, bw, bh), alt ? PixelTheme.Grass1 : PixelTheme.Grass2);
				}
			}
			DrawRect(inner, PixelTheme.Ink, false, 4);

			// 3. Tiles
			for (int i = 0; i < 40; i++) DrawTile(i, w, h);

			// 4. Center boxes (Chance deck, Logo, Chest deck)
			Rect2 chanceBox = Norm(0.19f, 0.168f, 0.36f, 0.292f, w, h);
			Rect2 logoBox   = Norm(0.283f, 0.35f, 0.723f, 0.648f, w, h);
			Rect2 chestBox  = Norm(0.644f, 0.707f, 0.813f, 0.83f, w, h);

			PixelBox(chanceBox, new Color("F39237"), PixelTheme.Ink, Px, true);
			Text(chanceBox, "?", 40, PixelTheme.Cream, 0f);
			Text(chanceBox, "CHANCE", 10, PixelTheme.Ink, 0.36f);

			PixelBox(chestBox, PixelTheme.BluePx, PixelTheme.Ink, Px, true);
			Text(chestBox, "!", 40, PixelTheme.Cream, 0f);
			Text(chestBox, "CHEST", 10, PixelTheme.Cream, 0.36f);

			PixelBox(logoBox, PixelTheme.Cream, PixelTheme.Ink, 6, true);
			var logoInner = logoBox.Grow(-14);
			DrawRect(logoInner, PixelTheme.RedPx, false, 4);
			Text(logoBox, "PINOYPOLY", 30, PixelTheme.RedPx, -0.08f);
			Text(logoBox, "BAHAY KUBO EDITION", 11, PixelTheme.Ink, 0.22f);
		}

		// ---------------- Tiles ----------------

		private void DrawTile(int i, float w, float h)
		{
			Rect2 r = TileRect(i, w, h);
			Color fill = PixelTheme.Cream;

			if (i == 0)  fill = new Color("C8F0A0"); // GO
			if (i == 10) fill = new Color("F2C4A0"); // Jail
			if (i == 20) fill = new Color("FFE38A"); // Free parking
			if (i == 30) fill = new Color("F5A3A3"); // Go to jail

			DrawRect(r, fill);

			// Street color band
			Color? band = BandColor(i);
			if (band.HasValue)
			{
				Rect2 b = BandRect(i, r, Mathf.Min(w, h) * 0.028f);
				DrawRect(b, band.Value);
				DrawRect(b, PixelTheme.Ink, false, 2);
			}

			// Labels
			switch (i)
			{
				case 0:  Text(r, "GO", 22, PixelTheme.Ink, 0f); break;
				case 10:
					DrawJailBars(r);
					Text(r, "JAIL", 12, PixelTheme.Ink, 0.32f);
					break;
				case 20: Text(r, "PARK", 14, PixelTheme.Ink, 0f); break;
				case 30: Text(r, "ARREST", 11, PixelTheme.RedPx, 0f); break;
				default:
					string lbl = SpaceLabel(i);
					if (lbl != null) Text(r, lbl, 12, PixelTheme.Ink, 0f);
					break;
			}

			DrawRect(r, PixelTheme.Ink, false, 3);
		}

		private static string SpaceLabel(int i)
		{
			if (i < 0 || i >= BoardData.Spaces.Length) return null;
			return BoardData.Spaces[i].Type switch
			{
				SpaceType.Chance   => "?",
				SpaceType.Chest    => "!",
				SpaceType.Railroad => "LRT",
				SpaceType.Utility  => "PWR",
				SpaceType.Tax      => "TAX",
				_ => null
			};
		}

		private void DrawJailBars(Rect2 r)
		{
			var cell = new Rect2(r.Position + r.Size * 0.18f, r.Size * new Vector2(0.5f, 0.5f));
			DrawRect(cell, new Color("A0A0B0"));
			for (int b = 1; b <= 3; b++)
			{
				float x = cell.Position.X + cell.Size.X * b / 4f;
				DrawRect(new Rect2(x - 2, cell.Position.Y, 4, cell.Size.Y), PixelTheme.Ink);
			}
			DrawRect(cell, PixelTheme.Ink, false, 3);
		}

		private static Rect2 TileRect(int i, float w, float h)
		{
			float L = -w / 2f, T = -h / 2f, R = w / 2f, B = h / 2f;
			float cw = w * CornerW, ch = h * CornerH;
			float sw = (w - 2 * cw) / 9f, sh = (h - 2 * ch) / 9f;

			if (i == 0)  return new Rect2(R - cw, B - ch, cw, ch);
			if (i < 10)  return new Rect2(R - cw - i * sw, B - ch, sw, ch);
			if (i == 10) return new Rect2(L, B - ch, cw, ch);
			if (i < 20)  return new Rect2(L, B - ch - (i - 10) * sh, cw, sh);
			if (i == 20) return new Rect2(L, T, cw, ch);
			if (i < 30)  return new Rect2(L + cw + (i - 21) * sw, T, sw, ch);
			if (i == 30) return new Rect2(R - cw, T, cw, ch);
			return new Rect2(R - cw, T + ch + (i - 31) * sh, cw, sh);
		}

		private static Rect2 BandRect(int i, Rect2 r, float t)
		{
			if (i < 10) return new Rect2(r.Position.X, r.Position.Y, r.Size.X, t);            // bottom row: top edge
			if (i < 20) return new Rect2(r.End.X - t, r.Position.Y, t, r.Size.Y);             // left col: right edge
			if (i < 30) return new Rect2(r.Position.X, r.End.Y - t, r.Size.X, t);             // top row: bottom edge
			return new Rect2(r.Position.X, r.Position.Y, t, r.Size.Y);                        // right col: left edge
		}

		private static Color? BandColor(int i) => i switch
		{
			1 or 3 => Brown,
			6 or 8 or 9 => LightBlue,
			11 or 13 or 14 => Pink,
			16 or 18 or 19 => Orange,
			21 or 23 or 24 => Red,
			26 or 27 or 29 => Yellow,
			31 or 32 or 34 => Green,
			37 or 39 => DarkBlue,
			_ => null
		};

		// ---------------- Pixel helpers ----------------

		/// Box with notched (pixel) corners + hard drop shadow
		private void PixelBox(Rect2 r, Color fill, Color outline, int o, bool shadow)
		{
			if (shadow) Notched(new Rect2(r.Position + new Vector2(o * 1.5f, o * 1.5f), r.Size), PixelTheme.Shadow, o);
			Notched(r, outline, o);
			Notched(r.Grow(-o), fill, o);
		}

		private void Notched(Rect2 r, Color c, int o)
		{
			DrawRect(new Rect2(r.Position.X + o, r.Position.Y, r.Size.X - 2 * o, r.Size.Y), c);
			DrawRect(new Rect2(r.Position.X, r.Position.Y + o, r.Size.X, r.Size.Y - 2 * o), c);
		}

		/// Centered text; yShift = fraction of rect height (+ down)
		private void Text(Rect2 r, string s, int size, Color c, float yShift)
		{
			float baseline = r.Position.Y + r.Size.Y / 2f + size * 0.38f + r.Size.Y * yShift;
			DrawString(_font, new Vector2(r.Position.X, baseline + 2), s, HorizontalAlignment.Center, r.Size.X, size, PixelTheme.Shadow);
			DrawString(_font, new Vector2(r.Position.X, baseline), s, HorizontalAlignment.Center, r.Size.X, size, c);
		}

		private static Rect2 Norm(float x0, float y0, float x1, float y1, float w, float h)
		{
			return new Rect2(-w / 2f + x0 * w, -h / 2f + y0 * h, (x1 - x0) * w, (y1 - y0) * h);
		}
	}
}