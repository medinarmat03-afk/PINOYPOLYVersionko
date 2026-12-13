using Godot;
using System;

namespace PinoyPoly
{
	public partial class HouseDisplay : Node2D
	{
		[Export] public float TargetHouseHeight = 55f;  // Laki ng Kubo sa board
		[Export] public float SpacingOffset = 22f;      // Agwat ng mga kubo
		[Export] public int CustomZIndex = 20;

		private Texture2D _greenHouseTexture;
		private Texture2D _redHotelTexture;
		private bool _diagnosed = false;

		public override void _Ready()
		{
			ZIndex = CustomZIndex;
			LoadTextures();
		}

		private void LoadTextures()
		{
			_greenHouseTexture = TryLoadTexture("house_green");
			_redHotelTexture = TryLoadTexture("house_red");

			if (!_diagnosed)
			{
				_diagnosed = true;
				GD.Print($"[HouseDisplay] house_green.png = {(_greenHouseTexture != null ? "OK" : "MISSING!")}");
				GD.Print($"[HouseDisplay] house_red.png   = {(_redHotelTexture != null ? "OK" : "MISSING!")}");
				if (_greenHouseTexture == null || _redHotelTexture == null)
					GD.PrintErr("[HouseDisplay] Siguraduhing nakalagay ang house_green.png at house_red.png sa res://assets/houses/ o res://houses/");
			}
		}

		private Texture2D TryLoadTexture(string baseName)
		{
			string[] candidatePaths = {
				$"res://assets/houses/{baseName}.png",
				$"res://houses/{baseName}.png",
				$"res://assets/buildings/{baseName}.png",
				$"res://assets/{baseName}.png",
				$"res://{baseName}.png"
			};

			foreach (string path in candidatePaths)
			{
				if (ResourceLoader.Exists(path))
				{
					var tex = GD.Load<Texture2D>(path);
					if (tex != null)
					{
						GD.Print($"[HouseDisplay] Nahanap: {path}");
						return tex;
					}
				}
			}
			return null;
		}

		public void UpdateHouses(int houseCount)
		{
			// Burahin ang lumang sprites bago i-render ang bago
			foreach (Node child in GetChildren())
				child.QueueFree();

			if (houseCount <= 0) return;

			if (_greenHouseTexture == null || _redHotelTexture == null)
				LoadTextures();

			if (houseCount >= 5)
			{
				AddChild(CreateHouseNode(_redHotelTexture, isHotel: true));
			}
			else
			{
				float startX = -((houseCount - 1) * SpacingOffset) / 2f;
				for (int i = 0; i < houseCount; i++)
				{
					var node = CreateHouseNode(_greenHouseTexture, isHotel: false);
					node.Position = new Vector2(startX + (i * SpacingOffset), 0);
					AddChild(node);
				}
			}
		}

		private Node2D CreateHouseNode(Texture2D texture, bool isHotel)
		{
			if (texture != null)
			{
				var sprite = new Sprite2D { Texture = texture };
				Vector2 texSize = texture.GetSize();
				if (texSize.Y > 0)
				{
					float s = TargetHouseHeight / texSize.Y;
					sprite.Scale = new Vector2(s, s);
				}
				return sprite;
			}

			// Fallback C# array
			var poly = new Polygon2D();

			if (isHotel)
			{
				poly.Color = new Color(0.85f, 0.2f, 0.2f);
				poly.Polygon = new Vector2[]
				{
					new Vector2(-18, 15), new Vector2(18, 15),
					new Vector2(18, -35), new Vector2(-18, -35)
				};
			}
			else
			{
				poly.Color = new Color(0.2f, 0.7f, 0.3f);
				poly.Polygon = new Vector2[]
				{
					new Vector2(-15, 15), new Vector2(15, 15),
					new Vector2(15, -8),  new Vector2(20, -8),
					new Vector2(0, -28),  new Vector2(-20, -8),
					new Vector2(-15, -8)
				};
			}
			return poly;
		}
	}
}
