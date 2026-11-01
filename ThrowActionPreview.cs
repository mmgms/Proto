using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class ThrowActionPreview
{
	
	private Func<Vector3, Vector3, Vector3?> getObstaclePosition;
	private Func<int, Vector3> getCharacterHeadPosition;
	private bool enabled;
	private float deltaTime = 1f/60;
	private int maxPoints = 100;
	private int updateSteps = 5;
	private int lockedOnCharacterId = -1;

	private Control lockedOnUi;
	private Camera3D camera;
	private MeshInstance3D meshInstance3D;
	private ImmediateMesh previewMesh;

	private List<Vector3> points;
	public ThrowActionPreview(Camera3D camera, Control lockedOnUi, MeshInstance3D meshInstance3D, Func<Vector3, Vector3, Vector3?> getObstaclePosition, Func<int, Vector3> getCharacterHeadPosition)
	{
		this.meshInstance3D = meshInstance3D;
		this.previewMesh = meshInstance3D.Mesh as ImmediateMesh;
		this.camera = camera;
		this.lockedOnUi = lockedOnUi; 
		this.lockedOnUi.Visible = false;
		this.getObstaclePosition = getObstaclePosition;
		this.getCharacterHeadPosition = getCharacterHeadPosition;
		points = new List<Vector3>(maxPoints);

	}

	public void setEnabled(bool enabled)
	{
		this.enabled = enabled;
		if (!enabled)
		{
			meshInstance3D.Hide();
			lockedOnUi.Hide();
			lockedOnCharacterId = -1;
		}
	}

	public void setLockedOn(int characteId)
	{
		lockedOnCharacterId = characteId;
	}

	public void show(Vector3 startPosition, Vector3 velocity)
	{
		if (!enabled)
		{
			return;
		}

		if (lockedOnCharacterId != -1)
		{
			var pos = camera.UnprojectPosition(getCharacterHeadPosition(lockedOnCharacterId));
			lockedOnUi.Position = pos;
			lockedOnUi.Visible = true;
			meshInstance3D.Visible = false;
			return;
		}

		lockedOnUi.Visible = false;
		meshInstance3D.Visible = true;

		points.Add(startPosition);
		var currentPosition = startPosition;
		var currentVelocity = velocity;

		while (points.Count < maxPoints)
		{
			var nextPosition = currentPosition;
			foreach (var i in Enumerable.Range(0, updateSteps))
			{
				currentVelocity += Definitions.Physics.gravity * deltaTime;
				nextPosition += currentVelocity * deltaTime;
			}
			var obstaclePosition = getObstaclePosition(currentPosition, nextPosition);
			if(obstaclePosition != null)
			{
				points.Add(obstaclePosition.Value);
				break;
			}
			currentPosition = nextPosition;
			points.Add(currentPosition);
		}

		// foreach (var i in Enumerable.Range(0, points.Count-1))
		// {
		// 	DebugDraw3D.DrawLine(points[i], points[i+1], Colors.White, deltaTime);
		// }

		updateMesh();
		
		points.Clear();
	}

	private void updateMesh()
	{
		previewMesh.ClearSurfaces();

		previewMesh.SurfaceBegin(Mesh.PrimitiveType.Lines);

		foreach (var i in Enumerable.Range(0, points.Count-1))
		{
			previewMesh.SurfaceAddVertex(points[i]);
			previewMesh.SurfaceAddVertex(points[i+1]);
		}

		previewMesh.SurfaceEnd();
	}


}