using Godot;
using System.Collections.Generic;

namespace PinoyPoly
{
	public static class UiSprites
	{
		private const string Root = "res://assets/ui/";

		private static readonly Dictionary<string, Texture2D> Cache = new();

		private static readonly (Color color, string name)[] ButtonColors =
		{
			(UiTheme.Yellow, "yellow"),
			(UiTheme.Green, "green"),
			(UiTheme.Blue, "blue"),
			(UiTheme.Red, "red"),
			(UiTheme.Cream, "cream"),
			(UiTheme.White, "white"),
			(UiTheme.Gray, "gray")
		};

		public static Texture2D Load(string file)
		{
			if (Cache.TryGetValue(file, out var cached)) return cached;

			string path = Root + file;
			Texture2D texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
			if (texture == null) GD.PushWarning($"[UiSprites] Missing sprite: {path}");

			Cache[file] = texture;
			return texture;
		}

		private static string ColorName(Color color)
		{
			foreach (var (candidate, name) in ButtonColors)
				if (candidate.IsEqualApprox(color)) return name;
			return null;
		}

		public static StyleBoxTexture Panel(bool accent, int padding)
		{
			var texture = Load(accent ? "panel_navy_yellow.png" : "panel_navy.png");
			if (texture == null) return null;

			return new StyleBoxTexture
			{
				Texture = texture,
				TextureMarginLeft = 3,
				TextureMarginTop = 3,
				TextureMarginRight = 9,
				TextureMarginBottom = 9,
				ContentMarginLeft = padding,
				ContentMarginTop = padding,
				ContentMarginRight = padding + 6,
				ContentMarginBottom = padding + 6
			};
		}

		public static StyleBoxTexture Input(bool focused)
		{
			var texture = Load(focused ? "input_focus.png" : "input_normal.png");
			if (texture == null) return null;

			return new StyleBoxTexture
			{
				Texture = texture,
				TextureMarginLeft = 3,
				TextureMarginTop = 3,
				TextureMarginRight = 3,
				TextureMarginBottom = 3,
				ContentMarginLeft = 14,
				ContentMarginRight = 14,
				ContentMarginTop = 8,
				ContentMarginBottom = 8
			};
		}

		public static bool ApplyButton(Button button, Color color)
		{
			string name = ColorName(color);
			if (name == null) return false;

			var normal = ButtonBox(name, "normal");
			var hover = ButtonBox(name, "hover");
			var pressed = ButtonBox(name, "pressed");
			var disabled = ButtonBox(name, "disabled");
			if (normal == null || hover == null || pressed == null || disabled == null) return false;

			button.AddThemeStyleboxOverride("normal", normal);
			button.AddThemeStyleboxOverride("hover", hover);
			button.AddThemeStyleboxOverride("pressed", pressed);
			button.AddThemeStyleboxOverride("disabled", disabled);
			button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
			return true;
		}

		private static StyleBoxTexture ButtonBox(string name, string state)
		{
			var texture = Load($"buttons/button_{name}_{state}.png");
			if (texture == null) return null;

			bool pressed = state == "pressed";
			return new StyleBoxTexture
			{
				Texture = texture,
				TextureMarginLeft = 3,
				TextureMarginRight = 3,
				TextureMarginTop = pressed ? 6 : 3,
				TextureMarginBottom = pressed ? 5 : 8,
				ContentMarginLeft = 24,
				ContentMarginRight = 24,
				ContentMarginTop = pressed ? 17 : 14,
				ContentMarginBottom = pressed ? 16 : 19
			};
		}
	}
}