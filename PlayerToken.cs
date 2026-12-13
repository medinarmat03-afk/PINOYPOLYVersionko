using Godot;

public partial class PlayerToken : Node2D
{
	public string PlayerName { get; set; }
	public Color PlayerColor { get; set; }
	public int Money { get; set; } = 1500;
	public int CurrentTileIndex { get; set; } = 0;
	public bool IsBankrupt { get; set; } = false;
	
	// AI Flag para sa Token
	public bool IsAI { get; set; } = false;

	public override void _Draw()
	{
		// Simpleng bilog na token batay sa PlayerColor
		DrawCircle(Vector2.Zero, 15f, PlayerColor);
		DrawArc(Vector2.Zero, 15f, 0, Mathf.Tau, 32, Colors.Black, 2f);
	}
}
