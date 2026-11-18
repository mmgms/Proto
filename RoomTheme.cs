using Godot;

[GlobalClass]
public partial class RoomTheme: Resource
{
	[Export]
	public Material floorMaterial;
	[Export]
	public Material wallMaterial;
	[Export]
	public Material ceilingMaterial;
	[Export]
	public bool hideCeiling;
	[Export]
	public Tile.Material floorTileMaterial;
}