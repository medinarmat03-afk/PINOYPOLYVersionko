using Godot;
using System.Collections.Generic;

namespace PinoyPoly
{
	/// <summary>
	/// One skin image and how it may be stretched. Immutable description only - no Godot nodes here.
	/// Images are pre-scaled to the size the game displays them at, so margins are plain pixels.
	/// </summary>
	public sealed class SkinAsset
	{
		public string File { get; }
		public string FallbackText { get; }   // shown only if the PNG is missing
		public int TopBand { get; }           // panels: height of the part that holds the baked-in title
		public int BottomBand { get; }
		public int Side { get; }
		public int Slice { get; }             // stretchable buttons: 9-slice margin (0 = never stretch)

		private SkinAsset(string file, string fallback, int top, int bottom, int side, int slice)
		{
			File = file; FallbackText = fallback;
			TopBand = top; BottomBand = bottom; Side = side; Slice = slice;
		}

		/// <summary>Button with its label baked into the image. Drawn at exactly the image size.</summary>
		public static SkinAsset Fixed(string file, string fallbackText) => new(file, fallbackText, 0, 0, 0, 0);

		/// <summary>Blank button that can be stretched; the caller supplies the label.</summary>
		public static SkinAsset Stretchy(string file, int slice) => new(file, "", 0, 0, 0, slice);

		/// <summary>Panel with a baked-in title. Grows taller/shorter, never wider.</summary>
		public static SkinAsset Panel(string file, int top, int bottom, int side) => new(file, "", top, bottom, side, 0);
	}

	/// <summary>Registry of every skin image plus the loading/caching of their textures.</summary>
	public static class UiSkin
	{
		private const string Dir = "res://assets/ui/skin/";
		private static readonly Dictionary<string, Texture2D> Cache = new();

		// ---- Menu buttons (label baked in) ----
		public static readonly SkinAsset BtnStart = SkinAsset.Fixed("btn_start.png", "START");
		public static readonly SkinAsset BtnQuit = SkinAsset.Fixed("btn_quit.png", "QUIT");
		public static readonly SkinAsset BtnBack = SkinAsset.Fixed("btn_back.png", "BACK");
		public static readonly SkinAsset BtnContinue = SkinAsset.Fixed("btn_continue.png", "CONTINUE");
		public static readonly SkinAsset BtnMinus = SkinAsset.Fixed("btn_minus.png", "-");
		public static readonly SkinAsset BtnPlus = SkinAsset.Fixed("btn_plus.png", "+");

		// ---- Pause menu buttons ----
		public static readonly SkinAsset BtnResume = SkinAsset.Fixed("btn_resume.png", "RESUME GAME");
		public static readonly SkinAsset BtnRestart = SkinAsset.Fixed("btn_restart.png", "RESTART GAME");
		public static readonly SkinAsset BtnPlayerSelect = SkinAsset.Fixed("btn_player_select.png", "PLAYER SELECTION");
		public static readonly SkinAsset BtnMainMenu = SkinAsset.Fixed("btn_main_menu.png", "MAIN MENU");

		// ---- Blank button for text (PAUSE, HIDE HUD, ...) ----
		public static readonly SkinAsset BtnBlank = SkinAsset.Stretchy("btn_blank.png", 10);

		// ---- Panels (title baked in) ----
		public static readonly SkinAsset PanelLog = SkinAsset.Panel("panel_log.png", 47, 13, 13);
		public static readonly SkinAsset PanelCash = SkinAsset.Panel("panel_cash.png", 54, 14, 14);
		public static readonly SkinAsset PanelPause = SkinAsset.Panel("panel_pause.png", 71, 19, 19);
		public static readonly SkinAsset PanelWhosPlaying = SkinAsset.Panel("panel_whos_playing.png", 107, 19, 19);

		/// <summary>Returns the texture, or null (with a warning) if the PNG is missing.</summary>
		public static Texture2D Texture(SkinAsset asset)
		{
			if (Cache.TryGetValue(asset.File, out var cached)) return cached;

			string path = Dir + asset.File;
			Texture2D tex = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
			if (tex == null) GD.PushWarning($"[UiSkin] Missing skin image: {path}");

			Cache[asset.File] = tex;
			return tex;
		}

		/// <summary>One StyleBox for one button state. Tint darkens/brightens it for hover and pressed.</summary>
		public static StyleBoxTexture MakeBox(SkinAsset asset, Color tint)
		{
			var tex = Texture(asset);
			if (tex == null) return null;

			var box = new StyleBoxTexture { Texture = tex, ModulateColor = tint };
			if (asset.Slice > 0)
			{
				box.TextureMarginLeft = asset.Slice;
				box.TextureMarginRight = asset.Slice;
				box.TextureMarginTop = asset.Slice;
				box.TextureMarginBottom = asset.Slice;
			}
			return box;
		}

		/// <summary>
		/// Puts a skin on any Button (normal / hover / pressed). Used for buttons whose text still comes
		/// from code, e.g. one made by UiTheme.CreateButton. Returns false if the PNG is missing.
		/// </summary>
		public static bool Restyle(Button button, SkinAsset asset, Color? textColor = null)
		{
			var normal = MakeBox(asset, Colors.White);
			if (normal == null) return false;

			button.AddThemeStyleboxOverride("normal", normal);
			button.AddThemeStyleboxOverride("hover", MakeBox(asset, new Color(1.12f, 1.12f, 1.12f)));
			button.AddThemeStyleboxOverride("pressed", MakeBox(asset, new Color(0.8f, 0.8f, 0.8f)));
			button.AddThemeStyleboxOverride("hover_pressed", MakeBox(asset, new Color(0.8f, 0.8f, 0.8f)));
			button.AddThemeStyleboxOverride("disabled", MakeBox(asset, new Color(0.6f, 0.6f, 0.6f)));
			button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

			if (textColor.HasValue)
			{
				foreach (string key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
					button.AddThemeColorOverride(key, textColor.Value);
			}
			return true;
		}
	}
}
