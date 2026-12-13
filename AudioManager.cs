using Godot;
using System;
using System.Collections.Generic;

namespace PinoyPoly
{
	public enum Sfx { DiceRoll, TokenMove, Start, Win, Click }

	/// <summary>
	/// One place for all sound. Static, so any script can call AudioManager.Play(Sfx.X).
	/// Its players live on the scene-tree root, so music keeps playing across scene changes and pause.
	/// Audio files are found by NAME anywhere in the project (mp3, ogg or wav), and the Output panel
	/// prints exactly which file each sound resolved to, or why it could not be loaded.
	/// </summary>
	public static class AudioManager
	{
		private const string MusicFile = "BG-MUSIC.mp3";

		private const float MusicDb = -16f;
		private const float SfxDb = 0f;

		private static readonly Dictionary<Sfx, string> Files = new()
		{
			{ Sfx.DiceRoll,  "DICE_ROLL_SOUND_EFFECT.mp3" },
			{ Sfx.TokenMove, "GAME_TOKEN_MOVE_SOUND_EFFECT.mp3" },
			{ Sfx.Start,     "START_SOUND_EFFECT.mp3" },
			{ Sfx.Win,       "WINNING_SOUND_EFFECT.mp3" },
			{ Sfx.Click,     "CLICK_SOUND_EFFECT.wav" },
		};

		private static readonly string[] SearchFolders =
		{
			"res://assets/audio/", "res://assets/sounds/", "res://assets/sfx/", "res://assets/sound/",
			"res://audio/", "res://sounds/", "res://sfx/", "res://assets/", "res://"
		};

		private static readonly string[] AudioExtensions = { ".mp3", ".ogg", ".wav" };

		private static readonly Dictionary<Sfx, AudioStreamPlayer> Players = new();
		private static readonly HashSet<Sfx> Warned = new();
		private static readonly Dictionary<AudioStreamPlayer, Tween> Fades = new();

		private static Node _host;
		private static AudioStreamPlayer _music;
		private static bool _musicWanted;
		private static bool _muted;

		public static bool IsMuted => _muted;

		// ------------------------------------------------------------------
		// Sound effects
		// ------------------------------------------------------------------

		/// <summary>Plays a sound effect from the start. Replaying the same effect restarts it.</summary>
		public static void Play(Sfx sfx)
		{
			if (!EnsureHost() || !Players.TryGetValue(sfx, out var player)) return;
			if (player.Stream == null)
			{
				if (Warned.Add(sfx)) GD.PushWarning($"[AudioManager] {sfx} has no audio loaded, nothing to play.");
				return;
			}

			KillFade(player);
			player.VolumeDb = SfxDb;
			Fire(player);
		}

		/// <summary>Fades an effect out and stops it (used for the token move sound, which is longer than a hop).</summary>
		public static void Stop(Sfx sfx, float fadeSeconds = 0.15f)
		{
			if (Players.TryGetValue(sfx, out var player))
				FadeOutAndStop(player, fadeSeconds, SfxDb);
		}

		// ------------------------------------------------------------------
		// Music
		// ------------------------------------------------------------------

		/// <summary>The click sound used by every button (see UiTheme.AttachClickFx).</summary>
		public static void PlayClick() => Play(Sfx.Click);

		/// <summary>Starts the looping background music. Safe to call many times; it never restarts the track.</summary>
		public static void PlayMusic()
		{
			if (_musicWanted) return;
			if (!EnsureHost() || _music == null || _music.Stream == null) return;

			_musicWanted = true;
			KillFade(_music);
			_music.VolumeDb = MusicDb;
			Fire(_music);
		}

		public static void StopMusic(float fadeSeconds = 0.5f)
		{
			_musicWanted = false;
			FadeOutAndStop(_music, fadeSeconds, MusicDb);
		}

		// ------------------------------------------------------------------
		// Mute (Master bus)
		// ------------------------------------------------------------------

		public static bool ToggleMute()
		{
			_muted = !_muted;
			AudioServer.SetBusMute(0, _muted);
			return _muted;
		}

		// ------------------------------------------------------------------
		// Setup
		// ------------------------------------------------------------------

		private static bool EnsureHost()
		{
			if (_host != null && GodotObject.IsInstanceValid(_host)) return true;
			if (Engine.GetMainLoop() is not SceneTree tree) return false;

			Players.Clear();
			Fades.Clear();

			_host = new Node { Name = "AudioManager", ProcessMode = Node.ProcessModeEnum.Always };

			foreach (var pair in Files)
			{
				var player = new AudioStreamPlayer { Stream = LoadStream(pair.Key.ToString(), pair.Value, false), VolumeDb = SfxDb };
				_host.AddChild(player);
				Players[pair.Key] = player;
			}

			_music = new AudioStreamPlayer { Stream = LoadStream("Music", MusicFile, true), VolumeDb = MusicDb };
			_host.AddChild(_music);

			// Deferred: the root can be busy while a scene is still setting itself up.
			tree.Root.CallDeferred(Node.MethodName.AddChild, _host);
			return true;
		}

		/// <summary>Plays now when the player is already in the tree, otherwise right after the host is added.</summary>
		private static void Fire(AudioStreamPlayer player)
		{
			if (player.IsInsideTree()) player.Play();
			else player.CallDeferred("play");
		}

		// ------------------------------------------------------------------
		// Finding and loading files
		// ------------------------------------------------------------------

		private static AudioStream LoadStream(string label, string fileName, bool loop)
		{
			string path = Resolve(fileName);

			if (path == null)
			{
				GD.PushWarning($"[AudioManager] {label}: '{fileName}' was not found anywhere in the project.");
				return null;
			}

			if (!ResourceLoader.Exists(path))
			{
				GD.PushWarning($"[AudioManager] {label}: found {path} but it is not imported yet. " +
							   "Click the Godot editor window so it imports the file, then run again.");
				return null;
			}

			var stream = GD.Load<AudioStream>(path);
			if (stream == null)
			{
				GD.PushWarning($"[AudioManager] {label}: {path} could not be loaded.");
				return null;
			}

			if (loop)
			{
				if (stream is AudioStreamMP3 mp3) mp3.Loop = true;
				else if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
			}

			GD.Print($"[AudioManager] {label} -> {path} ({stream.GetLength():0.00}s)");
			return stream;
		}

		/// <summary>Known folders first (any audio extension), then a case-insensitive scan of the whole project.</summary>
		private static string Resolve(string fileName)
		{
			string stem = System.IO.Path.GetFileNameWithoutExtension(fileName);

			foreach (string folder in SearchFolders)
				foreach (string ext in AudioExtensions)
				{
					string path = $"{folder}{stem}{ext}";
					if (ResourceLoader.Exists(path)) return path;
				}

			return Scan("res://", stem, 0);
		}

		private static string Scan(string dir, string stem, int depth)
		{
			if (depth > 6) return null;

			var access = DirAccess.Open(dir);
			if (access == null) return null;

			foreach (string file in access.GetFiles())
			{
				string name = file.EndsWith(".import") ? file.Substring(0, file.Length - ".import".Length) : file;
				if (!IsAudio(name)) continue;

				string found = System.IO.Path.GetFileNameWithoutExtension(name);
				if (string.Equals(found, stem, StringComparison.OrdinalIgnoreCase))
					return dir.PathJoin(name);
			}

			foreach (string sub in access.GetDirectories())
			{
				string result = Scan(dir.PathJoin(sub), stem, depth + 1);
				if (result != null) return result;
			}

			return null;
		}

		private static bool IsAudio(string name)
		{
			foreach (string ext in AudioExtensions)
				if (name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return true;
			return false;
		}

		// ------------------------------------------------------------------
		// Fading
		// ------------------------------------------------------------------

		private static void FadeOutAndStop(AudioStreamPlayer player, float seconds, float restoreDb)
		{
			if (player == null || !GodotObject.IsInstanceValid(player)) return;
			KillFade(player);

			if (seconds <= 0f || !player.IsInsideTree())
			{
				player.CallDeferred("stop");
				return;
			}

			var tween = player.CreateTween();
			tween.TweenProperty(player, "volume_db", -40f, seconds);
			tween.TweenCallback(Callable.From(() =>
			{
				if (!GodotObject.IsInstanceValid(player)) return;
				player.Stop();
				player.VolumeDb = restoreDb;
			}));
			Fades[player] = tween;
		}

		private static void KillFade(AudioStreamPlayer player)
		{
			if (Fades.Remove(player, out var tween) && tween.IsValid())
				tween.Kill();
		}
	}
}