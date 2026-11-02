using System;
using System.Collections.Generic;
using Godot;

public class AggroWaypointsManager
{
	
	private class Waypoint
	{
		public AggroWaypointUiScene scene;
		public WaypointUiManager waypointUiManager;
		public float perc;
		public int characterId;
	}

	private Dictionary<int, Waypoint> currentWaypoints = [];

	private Func<int, Vector3> getWaypointPositionPerCharacter;

	private Node rootNode;

	private PackedScene waypointScene;

	private Camera3D camera;
	private Func<Vector3> getPlayerPosition;
	private float maxRange;
	private AudioStreamPlayer audioStreamPlayer;

	public AggroWaypointsManager(Camera3D camera, AudioStreamPlayer audioStreamPlayer, 
		Node rootNode, PackedScene waypointScene, Func<int, Vector3> getWaypointPositionPerCharacter, Func<Vector3> getPlayerPosition, float maxRange)
	{
		this.camera = camera;
		this.rootNode = rootNode;
		this.audioStreamPlayer = audioStreamPlayer;
		this.waypointScene = waypointScene;
		this.getWaypointPositionPerCharacter = getWaypointPositionPerCharacter;
		this.getPlayerPosition = getPlayerPosition;
		this.maxRange = maxRange;
	}

	public void addWaypointPerCharacterId(int id)
	{
		var instance = waypointScene.Instantiate() as AggroWaypointUiScene;
		rootNode.AddChild(instance);
		var waypoint = new Waypoint{characterId = id, scene = instance, waypointUiManager = new WaypointUiManager(camera, instance, () => getWaypointPositionPerCharacter(id), true)};
		currentWaypoints.Add(id, waypoint);
	}

	public void resetWaypointPerCharacter(int id)
	{
		if (!currentWaypoints.TryGetValue(id, out Waypoint value))
		{
			return;
		}

		value.scene.Hide();
		value.perc = 0;
	}

	public void setWaypointPercentage(int id, float perc)
	{
		currentWaypoints[id].scene.setPercentage(perc);
		currentWaypoints[id].perc = perc;
	}

	private float maxPitchMultipluer = 2;
	public void process()
	{
		var playerPosition = getPlayerPosition();
		var maxPerc = float.NegativeInfinity;
		foreach (var (id, waypoint) in currentWaypoints)
		{
			waypoint.scene.Visible = getWaypointPositionPerCharacter(id).DistanceTo(playerPosition) < maxRange && waypoint.perc > 0 && waypoint.perc < 1;
			if(waypoint.scene.Visible == false)
			{
				continue;
			}
			var positioninfo = waypoint.waypointUiManager.process();
			switch (positioninfo)
			{
				case WaypointUiManager.PositionInfo.InBounds:
					waypoint.scene.Rotation = 0;
					break;
				case WaypointUiManager.PositionInfo.Left:
					waypoint.scene.Rotation = Mathf.Pi/2;
					break;
				case WaypointUiManager.PositionInfo.Right:
					waypoint.scene.Rotation = -Mathf.Pi/2;
					break;
				case WaypointUiManager.PositionInfo.Bottom:
					waypoint.scene.Rotation = 0;
					break;
				case WaypointUiManager.PositionInfo.Top:
					waypoint.scene.Rotation = Mathf.Pi;
					break;
				default:
					break;
			}
			if (waypoint.perc > maxPerc)
			{
				maxPerc = waypoint.perc;
			}
		}

		if(maxPerc <= 0)
		{
			if (audioStreamPlayer.Playing)
			{
				audioStreamPlayer.Stop();
			}
		}
		else
		{
			if (!audioStreamPlayer.Playing)
			{
				audioStreamPlayer.Play();
			}
			audioStreamPlayer.PitchScale = 1 + (maxPitchMultipluer * maxPerc); 		
		}
	}


}