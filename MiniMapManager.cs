using System;
using System.Collections.Generic;
using Godot;

public partial class MiniMapManager: Node
{
	
	[Export]
	public Node2D tileMapLayerParent;
	[Export]
	public TileSet tileSet;
	[Export]
	public Camera2D camera2D;
	[Export]
	public Sprite2D playerSprite;
	[Export]
	public Sprite2D playerArrowSprite;
	[Export]
	public SubViewportContainer subViewportContainer;

	private Vector2I atlasIdPerGroundTile = new Vector2I(0, 0);
	private Vector2I atlasIdPerWallTile = new Vector2I(1, 0);
	private Vector2I atlasIdPerDoorTile  = new Vector2I(2, 0);
	private Vector2I atlasIdPerCornerTile = new Vector2I(3, 0);

	private Func<Transform3D> getPlayerTransform;

	private Vector2I tileSize = Vector2I.One * 16;
	private Vector2I size = new Vector2I(200, 172);

	private Dictionary<int, TileMapLayer> floorToTileMapLayer = [];

	private float cameraSpeed;

	private float floorHeight;

	private int maxFloor = int.MinValue;
	private int minFloor = int.MaxValue;

	public void setup(Func<Transform3D> getPlayerTransform, float floorHeight)
	{
		playerArrowSprite.Hide();
		this.getPlayerTransform = getPlayerTransform;
		this.floorHeight = floorHeight;
		cameraSpeed = tileSize.X/2;
		setFullScreen(false);
		subViewportContainer.CustomMinimumSize = size;
		(subViewportContainer.GetChild(0) as SubViewport).Size = size;

	}
	private bool fullScreen;

	public bool isFullScreen()
	{
		return fullScreen;
	}

	public void setFullScreen(bool isFullScreen)
	{
		this.fullScreen = isFullScreen;
		if (isFullScreen)
		{
			subViewportContainer.SetAnchorsPreset(Control.LayoutPreset.FullRect, true);
		}
		else
		{
			subViewportContainer.SetAnchorsPreset(Control.LayoutPreset.TopRight, true);
		}
	}

	public void moveFloor(int dir)
	{
		currentFloor = Math.Clamp(currentFloor + dir, minFloor, maxFloor);
		showfloor(currentFloor);
		if (currentFloor == playerCurrentFloor)
		{
			playerArrowSprite.Hide();
		}
		else
		{
			playerArrowSprite.GlobalPosition = playerSprite.Position + Vector2.One * 10;
			playerArrowSprite.Show();
			playerArrowSprite.GlobalRotation = currentFloor < playerCurrentFloor ? 0 : Mathf.Pi; 
		}
	}

	public void moveCamera(Vector2 direction)
	{
		camera2D.Position += direction * cameraSpeed; 
	}

	private int currentFloor;
	private int playerCurrentFloor;
	public void updatePlayerPosition(float delta)
	{
		var playerTransform = getPlayerTransform();
		var rotation = -Mathf.Pi/2+Mathf.Pi/2 - playerTransform.Basis.GetEuler().Y ;
		var position = new Vector2(playerTransform.Origin.X, playerTransform.Origin.Z) * tileSize;
		playerSprite.Position = position;
		playerSprite.Rotation = rotation;

		var playerFloor = getPlayerFloor(playerTransform);
		showfloor(playerFloor);

		currentFloor = playerFloor;
		playerCurrentFloor = playerFloor;
	}

	public int getPlayerFloor(Transform3D transform3D)
	{
		return Math.Clamp((int)Math.Floor(transform3D.Origin.Y/floorHeight), minFloor, maxFloor);
	}

	public void showfloor(int floor)
	{
		foreach (var (f, layer) in floorToTileMapLayer)
		{
			if (f == floor)
			{
				layer.Show();
				layer.Modulate = layer.Modulate with {A = 1f};
			}
			else if (f > floor)
			{
				layer.Hide();
			}
			else
			{
				layer.Modulate = layer.Modulate with {A = 0.25f};
			}
		}

		foreach (var (f, icons) in floorToStairsIcon)
		{
			if (f == floor)
			{
				icons.ForEach((x) => {
					x.Show();
					(x.GetChild(0) as Node2D).Rotation = 0;
				});
			}
			else if (f == floor - 1)
			{
				
				icons.ForEach((x) => {
					x.Show();
					(x.GetChild(0) as Node2D).Rotation = Mathf.Pi;
				});

			}
			else
			{
				icons.ForEach((x) => x.Hide());
				
			}
		}
	}

	public void moveCameraToPlayer()
	{
		camera2D.Position = playerSprite.Position;
		camera2D.Rotation = playerSprite.Rotation;
	}

	[Export]
	public Texture2D stairsIcon;
	[Export]
	public Texture2D stairsArrowIcon;
	[Export]
	public Node2D iconParent;

	private Dictionary<int, List<Node2D>> floorToStairsIcon=[];

	public void setStairs(Vector3I pos, int dir)
	{
		var floor = pos.Z;
		var sprite = new Sprite2D();
		sprite.Texture = stairsIcon;

		var spriteArr = new Sprite2D();
		spriteArr.Texture = stairsArrowIcon;

		iconParent.AddChild(sprite);
		sprite.AddChild(spriteArr);
		spriteArr.Position = -Vector2.One * 10; 
		sprite.Position = new Vector2(pos.X, pos.Y) * tileSize;

		if (!floorToStairsIcon.TryGetValue(floor, out List<Node2D> value))
		{
			value = [];
			floorToStairsIcon[floor] = value;
		}

		value.Add(sprite);
		
	}


	public void setTile(LevelGenerator.GridMapTile.Type tileType, Vector3I pos, int rotIdx )
	{
		var floor = pos.Z;
		if (!floorToTileMapLayer.ContainsKey(floor))
		{
			var layer = new TileMapLayer();
			tileMapLayerParent.AddChild(layer);
			layer.TileSet = tileSet;
			floorToTileMapLayer[floor] = layer;
			if (floor > maxFloor)
			{
				maxFloor = floor;
			}
			if (floor < minFloor)
			{
				minFloor = floor;
			}
		}
		var atlasId = Vector2I.One;
		switch (tileType)
		{
			case LevelGenerator.GridMapTile.Type.Ground:
				atlasId = atlasIdPerGroundTile;
				break;
			case LevelGenerator.GridMapTile.Type.Corner:
				atlasId = atlasIdPerCornerTile;
				break;
			case LevelGenerator.GridMapTile.Type.Door:
				atlasId = atlasIdPerDoorTile;
				break;
			case LevelGenerator.GridMapTile.Type.StraightWall:
			case LevelGenerator.GridMapTile.Type.Window:
				atlasId = atlasIdPerWallTile;
				break;
		}
		var floorLayer = floorToTileMapLayer[floor];
		var angleDeg = Mathf.Wrap(Mathf.RadToDeg(MathUtils.Definitions.Rotations[rotIdx]), 0, 360);
		TileMapUtils.SetTileRotationDeg(floorLayer, new Vector2I(pos.X, pos.Y), 0, atlasId, angleDeg);
	}
}