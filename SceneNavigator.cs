using Godot;

namespace PinoyPoly
{
	/// <summary>
	/// The only place that knows scene paths. Unpauses, finds the first scene that exists,
	/// and clears GameSettings only when leaving for a menu.
	/// </summary>
	public static class SceneNavigator
	{
		private static readonly string[] MainMenuPaths =
		{
			"res://main_menu.tscn", "res://MainMenu.tscn",
			"res://scenes/main_menu.tscn", "res://scenes/MainMenu.tscn", "res://Scenes/MainMenu.tscn"
		};

		private static readonly string[] PlayerSelectionPaths =
		{
			"res://player.tscn", "res://PlayerSelection.tscn", "res://scenes/PlayerSelection.tscn"
		};

		private static readonly string[] GamePaths =
		{
			"res://node_2d.tscn", "res://Scenes/node_2d.tscn", "res://scenes/node_2d.tscn"
		};

		/// <summary>Replay with the same players.</summary>
		public static void Restart(SceneTree tree)
		{
			tree.Paused = false;
			tree.ReloadCurrentScene();
		}

		public static void ToMainMenu(SceneTree tree) => GoToMenu(tree, MainMenuPaths, "Main menu");

		public static void ToPlayerSelection(SceneTree tree) => GoToMenu(tree, PlayerSelectionPaths, "Player selection");

		/// <summary>Starts the board. Keeps GameSettings, which the board reads.</summary>
		public static void ToGame(SceneTree tree)
		{
			tree.Paused = false;
			string path = FindExisting(GamePaths);
			if (path == null)
			{
				GD.PushError("[SceneNavigator] Game scene not found.");
				return;
			}
			tree.ChangeSceneToFile(path);
		}

		private static void GoToMenu(SceneTree tree, string[] paths, string label)
		{
			tree.Paused = false;

			string path = FindExisting(paths);
			if (path == null)
			{
				GD.PushWarning($"[SceneNavigator] {label} scene not found. Reloading the current scene instead.");
				tree.ReloadCurrentScene();
				return;
			}

			GameSettings.Clear();
			tree.ChangeSceneToFile(path);
		}

		private static string FindExisting(string[] paths)
		{
			foreach (string path in paths)
				if (ResourceLoader.Exists(path))
					return path;
			return null;
		}
	}
}