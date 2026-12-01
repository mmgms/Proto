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

	public void moveCamera(Vector2 direction)
	{
		camera2D.Position += direction * cameraSpeed; 
	}


	public void updateCharacterPositions(float delta)
	{
		var playerTransform = getPlayerTransform();
		var rotation = -Mathf.Pi/2+Mathf.Pi/2 - playerTransform.Basis.GetEuler().Y ;
		var position = new Vector2(playerTransform.Origin.X, playerTransform.Origin.Z) * tileSize;
		playerSprite.Position = position;
		playerSprite.Rotation = rotation;

		var playerFloor = getPlayerFloor(playerTransform);
		showfloor(playerFloor);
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
			}
			else
			{
				layer.Hide();
			}
		}
	}

	public void moveCameraToPlayer()
	{
		camera2D.Position = playerSprite.Position;
		camera2D.Rotation = playerSprite.Rotation;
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
				atlasId = atlasIdPerWallTile;
				break;
		}
		var floorLayer = floorToTileMapLayer[floor];
		var angleDeg = Mathf.Wrap(Mathf.RadToDeg(MathUtils.Definitions.Rotations[rotIdx]), 0, 360);
		TileMapUtils.SetTileRotationDeg(floorLayer, new Vector2I(pos.X, pos.Y), 0, atlasId, angleDeg);
	}
}