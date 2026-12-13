using Godot;

namespace PinoyPoly
{
	public partial class BoardOverlay : Node2D
	{
		private const int BandThickness = 14;
		private const int OwnerThickness = 8;
		private const int FrameInset = 8;
		private const int OuterReserve = FrameInset + OwnerThickness + 2;
		private const int NameSize = 14;
		private const int PriceSize = 15;

		private static readonly Color Ink = new("1B1B2F");
		private static readonly Color Paper = new("F4E9C8");
		private static readonly Color ChanceColor = new("F39237");
		private static readonly Color ChestColor = new("3E6FD8");

		private Sprite2D _board;

		public int HighlightIndex { get; set; } = -1;
		public bool DrawStaticArt { get; set; } = true;

		public void Attach(Sprite2D board)
		{
			_board = board;
			TextureFilter = TextureFilterEnum.Nearest;
			board.AddChild(this);
			QueueRedraw();
		}

		public override void _Draw()
		{
			if (_board == null) return;

			Rect2 board = _board.GetRect();
			if (DrawStaticArt) DrawCenter(board);

			for (int i = 0; i < BoardData.Spaces.Length; i++)
			{
				Rect2 rect = TileRect(i, board);
				if (DrawStaticArt) DrawTile(i, rect);
			}

		}

		private static Rect2 TileRect(int index, Rect2 board)
		{
			Rect2 local = BoardLayout.GetTileRect(index, board.Size.X, board.Size.Y);
			return new Rect2(board.Position + local.Position, local.Size);
		}

		private static int SideOf(int index) => index % 10 == 0 ? -1 : index / 10;

		private static Rect2 ContentRect(Rect2 r, int side, bool hasBand)
		{
			float band = hasBand ? BandThickness : 0;
			return side switch
			{
				0 => new Rect2(r.Position.X, r.Position.Y + band, r.Size.X, r.Size.Y - band - OuterReserve),
				1 => new Rect2(r.Position.X + OuterReserve, r.Position.Y, r.Size.X - band - OuterReserve, r.Size.Y),
				2 => new Rect2(r.Position.X, r.Position.Y + OuterReserve, r.Size.X, r.Size.Y - band - OuterReserve),
				_ => new Rect2(r.Position.X + band, r.Position.Y, r.Size.X - band - OuterReserve, r.Size.Y)
			};
		}

		private static Rect2 BandRect(Rect2 r, int side) => side switch
		{
			0 => new Rect2(r.Position.X, r.Position.Y, r.Size.X, BandThickness),
			1 => new Rect2(r.End.X - BandThickness, r.Position.Y, BandThickness, r.Size.Y),
			2 => new Rect2(r.Position.X, r.End.Y - BandThickness, r.Size.X, BandThickness),
			_ => new Rect2(r.Position.X, r.Position.Y, BandThickness, r.Size.Y)
		};

		private static Rect2 OwnerRect(Rect2 r, int side) => side switch
		{
			0 => new Rect2(r.Position.X + 2, r.End.Y - FrameInset - OwnerThickness, r.Size.X - 4, OwnerThickness),
			1 => new Rect2(r.Position.X + FrameInset, r.Position.Y + 2, OwnerThickness, r.Size.Y - 4),
			2 => new Rect2(r.Position.X + 2, r.Position.Y + FrameInset, r.Size.X - 4, OwnerThickness),
			_ => new Rect2(r.End.X - FrameInset - OwnerThickness, r.Position.Y + 2, OwnerThickness, r.Size.Y - 4)
		};

		private void DrawTile(int index, Rect2 r)
		{
			var space = BoardData.Spaces[index];
			int side = SideOf(index);

			switch (space.Type)
			{
				case SpaceType.Go:
					DrawCorner(r, "GO", 26, "COLLECT ₱200", UiTheme.Green);
					break;
				case SpaceType.Jail:
					DrawCorner(r, "JAIL", 18, "JUST VISITING", Ink);
					break;
				case SpaceType.FreeParking:
					DrawCorner(r, "PARK", 18, "FREE PARKING", Ink);
					break;
				case SpaceType.GoToJail:
					DrawCorner(r, "ARREST", 14, "GO TO JAIL", UiTheme.Red);
					break;
				case SpaceType.Chance:
					DrawCardTile(r, side, "?", "CHANCE", ChanceColor);
					break;
				case SpaceType.Chest:
					DrawCardTile(r, side, "!", "CHEST", ChestColor);
					break;
				case SpaceType.Tax:
					DrawTaxTile(r, side, space);
					break;
				default:
					DrawOwnableTile(r, side, space);
					break;
			}
		}

		private void DrawOwnableTile(Rect2 r, int side, BoardSpace space)
		{
			Rect2 content = ContentRect(r, side, true);
			Rect2 band = BandRect(r, side);

			DrawRect(band, UiTheme.TileColor(space));
			DrawRect(band, Ink, false, 2);

			DrawMultilineString(UiTheme.BodyFont, new Vector2(content.Position.X, content.Position.Y + NameSize),
				ShortName(space.Name), HorizontalAlignment.Center, content.Size.X, NameSize, 2, Ink);
			DrawString(UiTheme.BodyFont, new Vector2(content.Position.X, content.End.Y - 1),
				$"₱{space.Price}", HorizontalAlignment.Center, content.Size.X, PriceSize, Ink);

			DrawOwnerMark(space, r, side);
		}

		private void DrawOwnerMark(BoardSpace space, Rect2 r, int side)
		{
			if (side < 0 || !space.IsOwnable || space.Owner == null) return;

			Rect2 mark = OwnerRect(r, side);
			DrawRect(mark, space.Owner.Color);
			DrawRect(mark, Ink, false, 2);
		}

		private void DrawCardTile(Rect2 r, int side, string glyph, string label, Color color)
		{
			Rect2 content = ContentRect(r, side, false);
			DrawString(UiTheme.DisplayFont, new Vector2(content.Position.X, content.Position.Y + content.Size.Y * 0.55f),
				glyph, HorizontalAlignment.Center, content.Size.X, 26, color);
			DrawString(UiTheme.BodyFont, new Vector2(content.Position.X, content.End.Y - 1),
				label, HorizontalAlignment.Center, content.Size.X, NameSize, Ink);
		}

		private void DrawTaxTile(Rect2 r, int side, BoardSpace space)
		{
			Rect2 content = ContentRect(r, side, false);
			DrawString(UiTheme.DisplayFont, new Vector2(content.Position.X, content.Position.Y + content.Size.Y * 0.5f),
				"TAX", HorizontalAlignment.Center, content.Size.X, 12, UiTheme.Red);
			DrawString(UiTheme.BodyFont, new Vector2(content.Position.X, content.End.Y - 1),
				$"₱{space.TaxAmount}", HorizontalAlignment.Center, content.Size.X, PriceSize, Ink);
		}

		private void DrawCorner(Rect2 r, string title, int titleSize, string caption, Color titleColor)
		{
			DrawString(UiTheme.DisplayFont, new Vector2(r.Position.X, r.Position.Y + r.Size.Y * 0.5f),
				title, HorizontalAlignment.Center, r.Size.X, titleSize, titleColor);
			DrawString(UiTheme.BodyFont, new Vector2(r.Position.X, r.Position.Y + r.Size.Y * 0.5f + 22),
				caption, HorizontalAlignment.Center, r.Size.X, NameSize, Ink);
		}

		private void DrawCenter(Rect2 board)
		{
			float cw = board.Size.X * BoardLayout.DefaultCornerW;
			float ch = board.Size.Y * BoardLayout.DefaultCornerH;
			var inner = new Rect2(board.Position + new Vector2(cw, ch), board.Size - new Vector2(cw * 2, ch * 2));
			Vector2 mid = inner.GetCenter();

			var logo = new Rect2(mid - new Vector2(190, 80), new Vector2(380, 160));
			DrawShadowBox(logo, Paper, 4);
			DrawString(UiTheme.DisplayFont, new Vector2(logo.Position.X, logo.Position.Y + 70),
				"PINOY POLY", HorizontalAlignment.Center, logo.Size.X, 30, UiTheme.Red);
			DrawString(UiTheme.BodyFont, new Vector2(logo.Position.X, logo.Position.Y + 118),
				"BAHAY KUBO EDITION", HorizontalAlignment.Center, logo.Size.X, 22, Ink);

			var chance = new Rect2(inner.Position + new Vector2(36, 36), new Vector2(130, 86));
			DrawDeck(chance, "CHANCE", "?", ChanceColor, Ink);

			var chest = new Rect2(new Vector2(inner.End.X - 166, inner.Position.Y + 36), new Vector2(130, 86));
			DrawDeck(chest, "CHEST", "!", ChestColor, Paper);
		}

		private void DrawDeck(Rect2 box, string label, string glyph, Color fill, Color text)
		{
			DrawShadowBox(box, fill, 4);
			DrawString(UiTheme.DisplayFont, new Vector2(box.Position.X, box.Position.Y + 50),
				glyph, HorizontalAlignment.Center, box.Size.X, 30, text == Ink ? Paper : text);
			DrawString(UiTheme.DisplayFont, new Vector2(box.Position.X, box.Position.Y + 76),
				label, HorizontalAlignment.Center, box.Size.X, 10, text);
		}

		private void DrawShadowBox(Rect2 box, Color fill, int border)
		{
			DrawRect(new Rect2(box.Position + new Vector2(5, 5), box.Size), new Color(0, 0, 0, 0.35f));
			DrawRect(box, Ink);
			DrawRect(box.Grow(-border), fill);
		}

		private static string ShortName(string name)
		{
			int comma = name.IndexOf(',');
			string text = comma >= 0 ? name.Substring(0, comma) : name;

			return text
				.Replace(" Street", " St")
				.Replace(" Avenue", " Ave")
				.Replace(" Boulevard", " Blvd")
				.Replace(" Center", " Ctr")
				.Replace(" Road", " Rd")
				.Replace(" Bus Carousel", " Bus")
				.Replace(" Railway", "")
				.Replace(" Line", "");
		}
	}
}