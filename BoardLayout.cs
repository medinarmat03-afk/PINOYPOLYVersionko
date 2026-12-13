using Godot;

namespace PinoyPoly
{
	/// <summary>
	/// Maps tile indexes (0..39) to world positions on the board sprite and fits the camera.
	/// Layout: GO bottom-right, Jail bottom-left, Free Parking top-left, Go To Jail top-right.
	/// GetTileRect is the single source of tile geometry (the overlay and the house sprites use it too).
	///
	/// All numbers below were measured from the 736 x 736 board image, including its outer frame:
	/// the tile grid starts 11.5 px from the left/top, ends at 721 px (right) and 723.5 px (bottom),
	/// every corner tile is about 95 x 95 px, and a street's colour band is about 21 px thick.
	/// </summary>
	public class BoardLayout
	{
		/// <summary>Edges of the tile grid, as a fraction of the board size (the picture has a frame around it).</summary>
		public const float GridLeft = 0.0156f;
		public const float GridTop = 0.0156f;
		public const float GridRight = 0.9796f;
		public const float GridBottom = 0.9830f;

		/// <summary>Corner tile size as a fraction of the board size.</summary>
		public const float DefaultCornerW = 0.1294f;
		public const float DefaultCornerH = 0.1294f;

		/// <summary>Thickness of a street's colour band, as a fraction of the board width.</summary>
		public const float BandFraction = 0.0285f;

		private readonly Node2D _owner;
		private readonly Sprite2D _board;
		private readonly Camera2D _camera;

		public float CornerW { get; set; } = DefaultCornerW;
		public float CornerH { get; set; } = DefaultCornerH;

		/// <summary>How much of the screen the board fills (1 = edge to edge).</summary>
		public float ScreenFill { get; set; } = 0.95f;

		public BoardLayout(Node2D owner, Sprite2D board, Camera2D camera)
		{
			_owner = owner;
			_board = board;
			_camera = camera;
		}

		// ------------------------------------------------------------------
		// Geometry
		// ------------------------------------------------------------------

		/// <summary>Tile rectangle in a w x h board whose top-left corner is (0, 0).</summary>
		public static Rect2 GetTileRect(int index, float w, float h,
			float cornerW = DefaultCornerW, float cornerH = DefaultCornerH)
		{
			index = BoardData.Wrap(index);

			float gl = w * GridLeft, gt = h * GridTop, gr = w * GridRight, gb = h * GridBottom;
			float cw = w * cornerW, ch = h * cornerH;
			float tw = (gr - gl - 2f * cw) / 9f, th = (gb - gt - 2f * ch) / 9f;

			if (index == 0) return new Rect2(gr - cw, gb - ch, cw, ch);                          // GO
			if (index < 10) return new Rect2(gr - cw - index * tw, gb - ch, tw, ch);             // bottom row
			if (index == 10) return new Rect2(gl, gb - ch, cw, ch);                              // Jail
			if (index < 20) return new Rect2(gl, gb - ch - (index - 10) * th, cw, th);           // left column
			if (index == 20) return new Rect2(gl, gt, cw, ch);                                   // Free Parking
			if (index < 30) return new Rect2(gl + cw + (index - 21) * tw, gt, tw, ch);           // top row
			if (index == 30) return new Rect2(gr - cw, gt, cw, ch);                              // Go To Jail
			return new Rect2(gr - cw, gt + ch + (index - 31) * th, cw, th);                      // right column
		}

		/// <summary>Global (world) position of the center of a tile.</summary>
		public Vector2 GetTileCenter(int index)
		{
			if (_board == null) return Vector2.Zero;

			var (origin, w, h) = Measure();
			return _board.ToGlobal(origin + GetTileRect(index, w, h, CornerW, CornerH).GetCenter());
		}

		/// <summary>Tile rectangle in world coordinates (the board sprite itself is never rotated; the camera is).</summary>
		public Rect2 GetTileRectGlobal(int index)
		{
			if (_board == null) return new Rect2();

			var (origin, w, h) = Measure();
			Rect2 local = GetTileRect(index, w, h, CornerW, CornerH);
			Vector2 topLeft = _board.ToGlobal(origin + local.Position);
			return new Rect2(topLeft, local.Size * _board.GlobalScale.Abs());
		}

		/// <summary>Thickness of a street's colour band in world pixels.</summary>
		public float GetBandThickness()
		{
			if (_board == null) return 0f;

			var (_, w, _) = Measure();
			return w * BandFraction * _board.GlobalScale.Abs().X;
		}

		/// <summary>Size of a tile in board-local pixels (before sprite scale).</summary>
		public Vector2 GetTileSize(int index)
		{
			if (_board == null) return Vector2.Zero;

			var (_, w, h) = Measure();
			return GetTileRect(index, w, h, CornerW, CornerH).Size;
		}

		/// <summary>Spreads tokens in a small circle so players sharing a tile don't overlap.</summary>
		public Vector2 GetTokenPosition(int tileIndex, int slot, int total, float spacing = 14f)
		{
			Vector2 center = GetTileCenter(tileIndex);
			if (total <= 1) return center;

			float angle = Mathf.Tau * slot / total - Mathf.Pi / 2f;
			return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spacing;
		}

		// ------------------------------------------------------------------
		// Camera
		// ------------------------------------------------------------------

		/// <summary>Centers the camera on the board and zooms so the whole board is visible.</summary>
		public void FitCamera()
		{
			if (_camera == null || _board == null || _owner == null) return;
			if (!GodotObject.IsInstanceValid(_camera) || !GodotObject.IsInstanceValid(_board)) return;

			var (origin, w, h) = Measure();
			Vector2 scale = _board.GlobalScale.Abs();
			float boardW = w * scale.X, boardH = h * scale.Y;
			if (boardW <= 0 || boardH <= 0) return;

			Vector2 viewport = _owner.GetViewportRect().Size;
			float zoom = Mathf.Min(viewport.X / boardW, viewport.Y / boardH) * ScreenFill;

			_camera.GlobalPosition = _board.ToGlobal(origin + new Vector2(w, h) / 2f);
			_camera.Zoom = new Vector2(zoom, zoom);
		}

		/// <summary>Board rect in sprite-local space (respects Centered, Offset and Region).</summary>
		private (Vector2 origin, float w, float h) Measure()
		{
			Rect2 rect = _board.GetRect();
			return (rect.Position, rect.Size.X, rect.Size.Y);
		}
	}
}