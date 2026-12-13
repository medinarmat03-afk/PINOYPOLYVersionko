using Godot;
using System;

namespace PinoyPoly
{
	/// <summary>
	/// A button that is just a picture (label baked into the PNG). Sized to the image,
	/// click sound included, and re-skinnable with SetSkin (used for the - / + toggles).
	/// </summary>
	public partial class SkinnedButton : Button
	{
		public SkinnedButton() { }   // required by Godot

		public SkinnedButton(SkinAsset asset, Action onPressed = null)
		{
			FocusMode = FocusModeEnum.None;
			SetSkin(asset);

			if (onPressed != null) Pressed += onPressed;
			UiTheme.AttachClickFx(this);
		}

		public void SetSkin(SkinAsset asset)
		{
			var tex = UiSkin.Texture(asset);
			if (tex == null)
			{
				Text = asset.FallbackText;   // keep the game usable without the PNG
				return;
			}

			Text = "";
			CustomMinimumSize = tex.GetSize();
			UiSkin.Restyle(this, asset);
		}
	}
}
