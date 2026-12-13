using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PinoyPoly
{
	/// <summary>Buying, building and the house/hotel sprites. Rent math lives in BoardSpace.</summary>
	public class PropertyManager
	{
		/// <summary>Design rule: buying a street includes its first Bahay Kubo.</summary>
		private static readonly bool FreeStarterHouse = true;

		private static readonly string[] Extensions = { ".png", ".jpeg", ".jpg", ".webp" };
		private static readonly string[] Folders = { "res://assets/houses/", "res://assets/", "res://houses/", "res://" };

		private readonly Node2D _parent;
		private readonly BoardLayout _layout;
		private readonly Dictionary<int, List<Sprite2D>> _houseSprites = new();

		private readonly Texture2D _houseTexture;
		private readonly Texture2D _hotelTexture;

		public event Action OnHudUpdate;
		public event Action<string> OnLog;

		public PropertyManager(Node2D parent, BoardLayout layout)
		{
			_parent = parent;
			_layout = layout;
			_houseTexture = LoadTexture("house_green");
			_hotelTexture = LoadTexture("house_red");
		}

		// ------------------------------------------------------------------
		// Buying
		// ------------------------------------------------------------------

		public bool CanBuy(PlayerState player, BoardSpace tile) =>
			player != null && tile != null && tile.IsOwnable && !tile.IsOwned && player.CanAfford(tile.Price);

		public bool BuyProperty(PlayerState player, BoardSpace tile)
		{
			if (!CanBuy(player, tile) || !player.TryPay(tile.Price)) return false;

			tile.Owner = player;
			player.Properties.Add(tile);

			bool gotHouse = FreeStarterHouse && tile.CanHaveBuildings;
			if (gotHouse) tile.HouseCount = 1;

			Log($"{player.Name} bought {tile.Name} for ₱{tile.Price:N0}" +
				(gotHouse ? " and got the 1st Bahay Kubo!" : "."));

			RefreshTileHouseVisual(BoardData.IndexOf(tile));
			OnHudUpdate?.Invoke();
			return true;
		}

		// ------------------------------------------------------------------
		// Building: full color group + even building + enough money
		// ------------------------------------------------------------------

		public bool CanBuild(PlayerState player, BoardSpace tile)
		{
			if (player == null || tile == null) return false;
			if (!tile.CanHaveBuildings || tile.Owner != player || tile.IsHotel) return false;
			if (!BoardData.Lookup.OwnsFullGroup(player, tile.Group)) return false;

			int fewest = BoardData.Lookup.GetGroup(tile.Group).Min(s => s.HouseCount);
			if (tile.HouseCount > fewest) return false;

			return player.CanAfford(tile.NextBuildCost);
		}

		public bool BuildKubo(PlayerState player, BoardSpace tile)
		{
			if (!CanBuild(player, tile)) return false;

			int cost = tile.NextBuildCost;
			if (!player.TryPay(cost)) return false;

			tile.HouseCount++;
			string what = tile.IsHotel ? "a Red Hotel" : $"Bahay Kubo #{tile.HouseCount}";
			Log($"{player.Name} built {what} on {tile.Name} for ₱{cost:N0}!");

			RefreshTileHouseVisual(BoardData.IndexOf(tile));
			OnHudUpdate?.Invoke();
			return true;
		}

		// ------------------------------------------------------------------
		// Lifecycle
		// ------------------------------------------------------------------

		public void Reset() => ClearAllSprites();

		public void RegisterHouseDisplays() => RefreshAllHouseVisuals();

		// ------------------------------------------------------------------
		// Visuals
		// ------------------------------------------------------------------

		public void RefreshAllHouseVisuals()
		{
			ClearAllSprites();
			for (int i = 0; i < BoardData.Spaces.Length; i++)
				RefreshTileHouseVisual(i);
		}

		public void RefreshTileHouseVisual(int tileIndex)
		{
			ClearSprites(tileIndex);

			if (tileIndex < 0 || tileIndex >= BoardData.Spaces.Length) return;
			if (!GodotObject.IsInstanceValid(_parent)) return;

			var tile = BoardData.Spaces[tileIndex];
			if (tile.HouseCount <= 0 || !tile.CanHaveBuildings) return;

			Rect2 rect = _layout.GetTileRectGlobal(tileIndex);
			if (rect.Size == Vector2.Zero) return;

			float band = _layout.GetBandThickness();
			int side = tileIndex / 10;                       // 0 bottom row, 1 left column, 2 top row, 3 right column
			bool horizontal = side == 0 || side == 2;        // tiles in a row run left to right, in a column top to bottom
			float along = horizontal ? rect.Size.X : rect.Size.Y;
			Vector2 mid = rect.GetCenter();

			// The colour band is always on the inner edge of a tile, so the houses sit on it.
			Vector2 bandCenter = side switch
			{
				0 => new Vector2(mid.X, rect.Position.Y + band / 2f),
				1 => new Vector2(rect.End.X - band / 2f, mid.Y),
				2 => new Vector2(mid.X, rect.End.Y - band / 2f),
				_ => new Vector2(rect.Position.X + band / 2f, mid.Y)
			};

			var sprites = new List<Sprite2D>();
			_houseSprites[tileIndex] = sprites;

			if (tile.IsHotel)
			{
				if (_hotelTexture != null)
					sprites.Add(CreateSprite(_hotelTexture, bandCenter, Mathf.Min(band * 1.8f, along * 0.75f)));
				return;
			}

			if (_houseTexture == null) return;

			int count = tile.HouseCount;
			float slot = count == 1 ? along : along / count;     // room for each house along the band
			float size = Mathf.Min(band * 1.3f, slot * 1.05f);
			Vector2 axis = horizontal ? Vector2.Right : Vector2.Down;

			for (int i = 0; i < count; i++)
			{
				float offset = (i - (count - 1) / 2f) * slot;
				sprites.Add(CreateSprite(_houseTexture, bandCenter + axis * offset, size));
			}
		}

		private Sprite2D CreateSprite(Texture2D tex, Vector2 position, float targetSize)
		{
			var sprite = new Sprite2D
			{
				Texture = tex,
				ZIndex = 15,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};

			float maxDim = Mathf.Max(tex.GetWidth(), tex.GetHeight());
			if (maxDim > 0) sprite.Scale = Vector2.One * (targetSize / maxDim);

			_parent.AddChild(sprite);
			sprite.GlobalPosition = position;   // set after AddChild so it is really global
			return sprite;
		}

		private void ClearSprites(int tileIndex)
		{
			if (!_houseSprites.Remove(tileIndex, out var list)) return;
			foreach (var s in list)
				if (GodotObject.IsInstanceValid(s)) s.QueueFree();
		}

		private void ClearAllSprites()
		{
			foreach (int key in _houseSprites.Keys.ToList())
				ClearSprites(key);
		}

		private static Texture2D LoadTexture(string baseName)
		{
			foreach (string folder in Folders)
				foreach (string ext in Extensions)
				{
					string path = $"{folder}{baseName}{ext}";
					if (ResourceLoader.Exists(path))
						return GD.Load<Texture2D>(path);
				}

			GD.PushWarning($"[PropertyManager] {baseName} texture not found.");
			return null;
		}

		private void Log(string msg) => OnLog?.Invoke(msg);
	}
}