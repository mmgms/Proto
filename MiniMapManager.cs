using System;
using Godot;

public partial class MiniMapManager: Node
{
	
	[Export]
	public TileMapLayer tileMapLayer;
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

	private float cameraSpeed;

	public void setup(Func<Transform3D> getPlayerTransform)
	{

		this.getPlayerTransform = getPlayerTransform;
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

	}

	public void moveCameraToPlayer()
	{
		camera2D.Position = playerSprite.Position;
		camera2D.Rotation = playerSprite.Rotation;
	}


	public void setTile(LevelGenerator.GridMapTile.Type tileType, Vector2I pos, int rotIdx )
	{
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
		var angleDeg = Mathf.Wrap(Mathf.RadToDeg(MathUtils.Definitions.Rotations[rotIdx]), 0, 360);
		TileMapUtils.SetTileRotationDeg(tileMapLayer, pos, 0, atlasId, angleDeg);
	}
}