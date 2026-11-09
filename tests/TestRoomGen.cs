using Godot;
using System;

public partial class TestRoomGen : Node3D
{
	[Export]
	public GridMap gridMap;
	[Export]
	public PackedScene doorScene;

	public override void _Ready()
	{
		Engine.MaxFps = 60;
		var map = new MapGenerator.Map();

		var roomA = map.addRoomRect(new Vector2I(0, 0), new Vector2I(5, 6));
		var roomB = map.addRoomRect(new Vector2I(3, 3), new Vector2I(10, 6), false, roomA);
		var enclosiong = map.addRoomRect(map.getTl() + new Vector2I(-2, -2), map.getSize() + new Vector2I(4, 4), true);
		map.addDoor(roomA, roomB);
		map.addDoor(roomA, enclosiong);

		GD.Print(map.getRepr());

		var groundItem = 1;
		var wallItem = 0;
		foreach (var pos in map.iterateMap())
		{
			var tile = map.getTile(pos);
			var cell = new Vector3I(pos.X, 0, pos.Y);
			switch (tile.type)
			{
				case MapGenerator.Tile.Type.Door:
					var instance = doorScene.Instantiate() as DoorScene;
					GetTree().CurrentScene.AddChild(instance);
					var transform3D = new Transform3D(Basis.Identity, Vector3.Zero);
					transform3D.Origin = MathUtils.Funtions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down/2;
					instance.setup(transform3D, 0, false);
		
					gridMap.SetCellItem(cell, groundItem);
					break;
				case MapGenerator.Tile.Type.Ground:
					gridMap.SetCellItem(cell, groundItem);
					break;
				case MapGenerator.Tile.Type.Wall:
					gridMap.SetCellItem(cell, wallItem);
					break;
			}
		}
	}

}
