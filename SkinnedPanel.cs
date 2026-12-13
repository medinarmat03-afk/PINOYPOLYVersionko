using Godot;

namespace PinoyPoly
{
	/// <summary>
	/// Panel whose frame and title are one picture. The picture is cut into top / middle / bottom:
	/// the top (with the title) and bottom keep their size, only the plain middle stretches, so the
	/// panel grows with its content without distorting the title.
	/// Add your widgets to <see cref="Content"/>. Use <see cref="PlaceInTitleBar"/> for a small button on the title.
	/// </summary>
	public partial class SkinnedPanel : Control
	{
		private readonly SkinAsset _asset;
		private readonly MarginContainer _body;

		/// <summary>Add your labels, rows and buttons here.</summary>
		public VBoxContainer Content { get; }

		public SkinnedPanel() { }   // required by Godot

		public SkinnedPanel(SkinAsset asset)
		{
			_asset = asset;
			MouseFilter = MouseFilterEnum.Ignore;

			var tex = UiSkin.Texture(asset);
			if (tex != null) BuildFrame(tex);
			else AddChild(new Panel { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });   // plain fallback

			_body = new MarginContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
			_body.AddThemeConstantOverride("margin_left", asset.Side);
			_body.AddThemeConstantOverride("margin_right", asset.Side);
			_body.AddThemeConstantOverride("margin_top", asset.TopBand);
			_body.AddThemeConstantOverride("margin_bottom", asset.BottomBand);
			AddChild(_body);

			Content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
			Content.AddThemeConstantOverride("separation", 6);
			_body.AddChild(Content);

			if (tex != null) CustomMinimumSize = new Vector2(tex.GetWidth(), 0);
			_body.MinimumSizeChanged += UpdateMinimumSize;
		}

		public override Vector2 _GetMinimumSize() => _body != null ? _body.GetCombinedMinimumSize() : Vector2.Zero;

		/// <summary>Pins a control to the right end of the title bar, vertically centred (e.g. the - / + button).</summary>
		public void PlaceInTitleBar(Control control)
		{
			Vector2 size = control.CustomMinimumSize;

			control.AnchorLeft = 1; control.AnchorRight = 1;
			control.AnchorTop = 0; control.AnchorBottom = 0;
			control.OffsetRight = -_asset.Side;
			control.OffsetLeft = control.OffsetRight - size.X;
			control.OffsetTop = (_asset.TopBand - size.Y) / 2f;
			control.OffsetBottom = control.OffsetTop + size.Y;
			AddChild(control);
		}

		private void BuildFrame(Texture2D tex)
		{
			int w = (int)tex.GetWidth();
			int h = (int)tex.GetHeight();
			int top = _asset.TopBand;
			int bottom = _asset.BottomBand;

			AddSlice(tex, new Rect2(0, 0, w, top), 0, 0, 0, top);
			AddSlice(tex, new Rect2(0, top, w, h - top - bottom), 0, 1, top, -bottom);
			AddSlice(tex, new Rect2(0, h - bottom, w, bottom), 1, 1, -bottom, 0);
		}

		private void AddSlice(Texture2D tex, Rect2 region, float anchorTop, float anchorBottom, float offsetTop, float offsetBottom)
		{
			var piece = new TextureRect
			{
				Texture = new AtlasTexture { Atlas = tex, Region = region },
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				MouseFilter = MouseFilterEnum.Ignore,
				AnchorLeft = 0, AnchorRight = 1,
				AnchorTop = anchorTop, AnchorBottom = anchorBottom,
				OffsetLeft = 0, OffsetRight = 0,
				OffsetTop = offsetTop, OffsetBottom = offsetBottom
			};
			AddChild(piece);
		}
	}
}
