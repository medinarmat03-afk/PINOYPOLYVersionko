using Godot;
using System.Threading.Tasks;

namespace PinoyPoly
{
	public partial class DiceController : Node2D
	{
		private const int ShuffleFrames = 15;
		private const float DieGap = 14f;

		[Export] public Sprite2D Die1;
		[Export] public Sprite2D Die2;
		[Export] public Sprite2D Die3;
		[Export] public Sprite2D Die4;
		[Export] public Sprite2D Die5;
		[Export] public Sprite2D Die6;

		private Sprite2D[] _first;
		private Sprite2D[] _second;

		public bool IsRolling { get; private set; }

		public override void _Ready()
		{
			_first = new[] { Die1, Die2, Die3, Die4, Die5, Die6 };
			_second = BuildSecondSet(_first);
			ShowFaces(1, 1);
		}

		private static Sprite2D[] BuildSecondSet(Sprite2D[] source)
		{
			var copies = new Sprite2D[source.Length];

			for (int i = 0; i < source.Length; i++)
			{
				var face = source[i];
				if (face == null) continue;

				var copy = (Sprite2D)face.Duplicate();
				Vector2 size = face.Texture != null ? face.Texture.GetSize() * face.Scale : new Vector2(64, 64);
				copy.Position = face.Position + new Vector2(size.X + DieGap, 0);
				copy.Visible = false;

				face.GetParent().CallDeferred(Node.MethodName.AddChild, copy);
				copies[i] = copy;
			}

			return copies;
		}

		private void ShowFaces(int first, int second)
		{
			Apply(_first, first);
			Apply(_second, second);
		}

		private static void Apply(Sprite2D[] faces, int number)
		{
			if (faces == null) return;
			for (int i = 0; i < faces.Length; i++)
				if (faces[i] != null) faces[i].Visible = i == number - 1;
		}

		public async Task<(int first, int second)> RollPair()
		{
			if (IsRolling) return (1, 1);
			IsRolling = true;
			AudioManager.Play(Sfx.DiceRoll);

			int a = GD.RandRange(1, 6);
			int b = GD.RandRange(1, 6);

			for (int i = 0; i < ShuffleFrames; i++)
			{
				ShowFaces(GD.RandRange(1, 6), GD.RandRange(1, 6));
				double delay = 0.04 + i * 0.008;
				await ToSignal(GetTree().CreateTimer(delay, false), SceneTreeTimer.SignalName.Timeout);
			}

			ShowFaces(a, b);
			IsRolling = false;
			return (a, b);
		}

		public bool IsClicked(Vector2 screenPosition) => Hit(_first, screenPosition) || Hit(_second, screenPosition);

		private static bool Hit(Sprite2D[] faces, Vector2 screenPosition)
		{
			if (faces == null) return false;

			foreach (var face in faces)
			{
				if (face == null || !face.Visible || !face.IsInsideTree()) continue;

				Vector2 local = face.GetGlobalTransformWithCanvas().AffineInverse() * screenPosition;
				if (face.GetRect().HasPoint(local)) return true;
			}
			return false;
		}
	}
}
