using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CharacterModel : Node3D
{

	[Export]
	public Material seeThroughMaterial;
	private List<MeshInstance3D> meshes;

	

	private bool isSeeTrough;

	private Node3D modelRoot;
	private Node3D modelCom;

	private CharacterBuilder characterBuilder;
	private CharacterBuilder.HumanoidParameters humanoidParameters;

	private bool setupComplete;

	private Func<bool> isWalking;
	public void setup(Func<bool> isWalking)
	{
		this.isWalking = isWalking;
		modelRoot = new Node3D();
		AddChild(modelRoot);
		modelCom = new Node3D();
		modelRoot.AddChild(modelCom);

		humanoidParameters = new CharacterBuilder.HumanoidParameters();
		
		modelCom.Translate(Vector3.Up * humanoidParameters.getComHeight());

		characterBuilder = CharacterBuilder.buildHumanoid(modelCom, humanoidParameters);
		meshes = GenericUtils.NodeUtilities.FindChildren(this, (x) => x is MeshInstance3D).Select((x) => (x as MeshInstance3D)).ToList();
		setupComplete = true;
	}

	public void setSeeThrough(bool enable)
	{
		if (isSeeTrough == enable)
		{
			return;
		}
		isSeeTrough = enable;
		foreach (var mesh in meshes)
		{
			if (enable)
			{
				mesh.MaterialOverride = seeThroughMaterial;
			}
			else
			{
				mesh.MaterialOverride = null;
			}
		}
	}

	public Vector3 getIdleLegTargetPosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * (Vector3.Zero + dir * humanoidParameters.hipWidth/2);
	}

	public Vector3 getWalkLegTargetPosition(Vector3 dir, float time, float freq, float maxAmp, float phaseOff)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * maxAmp * Mathf.Abs(Mathf.Sin(time * Mathf.Tau * freq + phaseOff)));
	}

	public Vector3 getIdleLegPolePosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * humanoidParameters.lowerLegLength + Vector3.Back);
	}


	public float idleFreq = 0.5f;
	public float currentTime = 0f;
	public void idleAnimation(float delta)
	{
		currentTime += delta;
		var ampl = humanoidParameters.hipLength/4;
		var offset = ampl * (Mathf.Sin(Mathf.Tau * idleFreq * currentTime)-1);
		
		characterBuilder.moveBoneLocal(characterBuilder.hipId, Vector3.Up * offset );
		
		foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
		{
			var upperLeg = dir.X > 0 ? characterBuilder.upperRightLegId : characterBuilder.upperLeftLegId; 
			var lowerLeg = dir.X > 0 ? characterBuilder.lowerRightLegId : characterBuilder.lowerLeftLegId; 
			characterBuilder.moveToTarget(
				upperLeg, 
				lowerLeg, 
				getIdleLegTargetPosition(dir),
				getIdleLegPolePosition(dir));
		}

	}

	public float walkFreq = 0.5f;
	public void walkAnimation(float delta)
	{
		currentTime += delta;
		// var ampl = humanoidParameters.hipLength/4;
		// var offset = ampl * (Mathf.Sin(Mathf.Tau * walkFreq * currentTime)-1);
		
		// characterBuilder.moveBoneLocal(characterBuilder.hipId, Vector3.Up * offset );
		
		foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
		{
			var upperLeg = dir.X > 0 ? characterBuilder.upperRightLegId : characterBuilder.upperLeftLegId; 
			var lowerLeg = dir.X > 0 ? characterBuilder.lowerRightLegId : characterBuilder.lowerLeftLegId; 
			var phaseOff = dir.X > 0 ? 0 : Mathf.Pi/2;
			characterBuilder.moveToTarget(
				upperLeg, 
				lowerLeg, 
				getWalkLegTargetPosition(dir, currentTime, walkFreq, humanoidParameters.lowerLegLength/2, phaseOff),
				getIdleLegPolePosition(dir));
		}

	}

	public void process(float delta)
	{
		if (!setupComplete)
		{
			return;
		}
		if (isWalking())
		{
			walkAnimation(delta);
		}
		else
		{	
			idleAnimation(delta);
		}
	}
}
