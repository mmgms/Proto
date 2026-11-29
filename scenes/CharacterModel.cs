using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class CharacterModel : Node3D
{

	[Export]
	public Material seeThroughMaterial;
	private List<MeshInstance3D> meshes;	

	private bool isSeeTrough;

	private Node3D modelRoot;
	private Node3D modelCom;

	public CharacterBuilder characterBuilder;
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
		_ = deferCreateRagdoll();
		setupComplete = true;
	}

	public async Task deferCreateRagdoll()
	{
		await Task.Delay(10);	
		characterBuilder.createRagdoll(modelCom, Definitions.Layers.rbLayer, Definitions.Layers.staticLayer);
		// await Task.Delay(1000);	
		// foreach (var joint in GenericUtils.NodeUtilities.FindChildren(characterBuilder.ragdollParent, (x) => x is Joint3D))
		// {
		// 	DebugDraw3D.DrawGizmo((joint as Node3D).GlobalTransform, null, false, 1000);
		// }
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

	public Vector3 getLeftArmWeaponPlacement()
	{
		return currentWeaponParent.GlobalTransform * (Vector3.Zero );
	}

	private float weaponLength = 0.5f;
	public Vector3 getRightArmWeaponPlacement()
	{
		return currentWeaponParent.GlobalTransform * (Vector3.Back *  weaponLength * 0.7f);
	}

	public Vector3 getIdleLegPolePosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * humanoidParameters.lowerLegLength + Vector3.Back);
	}

	public Vector3 getIdleArmPolePosition(Vector3 dir)
	{
		return characterBuilder.getNode(characterBuilder.hipId).GlobalTransform * 
			(Vector3.Up * humanoidParameters.torsoLength / 2 + dir * (humanoidParameters.hipWidth*3/2) * 2 + Vector3.Forward);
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
		var ampl = humanoidParameters.hipLength/4;
		// var offset = ampl * (Mathf.Sin(Mathf.Tau * walkFreq * currentTime)-1);
		
		characterBuilder.moveBoneLocal(characterBuilder.hipId, - Vector3.Up * ampl );
		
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

	private Node3D currentWeaponParent; 
	public void equipWeapon(PackedScene packedScene, Vector3 scale)
	{
		if (currentWeaponParent != null)
		{
			currentWeaponParent.QueueFree();
			currentWeaponParent = null;
		}
		currentWeaponParent = new Node3D();
		characterBuilder.getNode(characterBuilder.hipId).AddChild(currentWeaponParent);

		var instance = packedScene.Instantiate() as Node3D;
		currentWeaponParent.AddChild(instance);

		unAimWeapon();
		instance.Scale = scale;
	}

	public void aimWeapon()
	{
		currentWeaponParent.Basis = Basis.Identity;
		currentWeaponParent.Position = 
			Vector3.Back * humanoidParameters.hipDepth + Vector3.Up * humanoidParameters.torsoLength / 2;
		
	}

	public void unAimWeapon()
	{
		currentWeaponParent.Basis = Basis.Identity;
		currentWeaponParent.Position = 
			Vector3.Back * humanoidParameters.hipDepth + Vector3.Up * humanoidParameters.torsoLength / 2 + Vector3.Left * humanoidParameters.torsoWidth*1.1f/2;
		currentWeaponParent.RotateY(Mathf.Pi/2);
		
	}

	private bool isRagdoll;
	public void setRagdoll()
	{
		isRagdoll = true;
		
		characterBuilder.setRagdollToMeshes();
		characterBuilder.activateRagdoll();
	}

	public (Node3D, Vector3) getHeadNodeAndSize()
	{
		var info = characterBuilder.getInfo(characterBuilder.headId);

		return (info.meshInstance, info.bodyPart.size);
	}

	public (Node3D, Vector3) getTorsoNodeAndSize()
	{
		var info = characterBuilder.getInfo(characterBuilder.torsoId);

		return (info.meshInstance, info.bodyPart.size);
	}

	public void addImpulseToHips(Vector3 impulse)
	{
		characterBuilder.getInfo(characterBuilder.hipId).rb.ApplyImpulse(impulse);
	}

	public void addImpulseToHead(Vector3 impulse)
	{
		characterBuilder.getInfo(characterBuilder.headId).rb.ApplyImpulse(impulse);
	}

	public void placeArmsOnCurrentWeapon()
	{
		if (currentWeaponParent == null)
		{
			return;
		}
		// var size = 0.1f;
		// DebugDraw3D.DrawSphere(getLeftArmWeaponPlacement(), size, Colors.RebeccaPurple);
		// DebugDraw3D.DrawSphere(getIdleArmPolePosition(Vector3.Left), size, Colors.Red);

		// DebugDraw3D.DrawSphere(getRightArmWeaponPlacement(), size, Colors.Green);
		// DebugDraw3D.DrawSphere(getIdleArmPolePosition(Vector3.Right), size, Colors.OrangeRed);
		var info = characterBuilder.getInfo(characterBuilder.upperLeftArmId);
		// DebugDraw3D.DrawGizmo(info.node.GlobalTransform);
		// DebugDraw3D.DrawGizmo(info.parent.GlobalTransform * info.originalLocalTransform);
		characterBuilder.moveToTarget(
				characterBuilder.upperLeftArmId, 
				characterBuilder.lowerLeftArmId, 
				getLeftArmWeaponPlacement(),
				getIdleArmPolePosition(Vector3.Left));

		characterBuilder.moveToTarget(
				characterBuilder.upperRightArmId, 
				characterBuilder.lowerRightArmId, 
				getRightArmWeaponPlacement(),
				getIdleArmPolePosition(Vector3.Right));
	}

	public void process(float delta)
	{
		if (!setupComplete)
		{
			return;
		}
		if (isRagdoll)
		{
			characterBuilder.setMeshesToRagdoll();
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

		placeArmsOnCurrentWeapon();
	}
}
