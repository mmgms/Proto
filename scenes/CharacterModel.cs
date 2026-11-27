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

	private Node3D modelScale;
	private Node3D modelRoot;

	private CharacterBuilder characterBuilder;

	public override void _Ready()
	{


		modelScale = new Node3D();
		AddChild(modelScale);
		modelRoot = new Node3D();
		modelScale.AddChild(modelRoot);

		var humanoidParameters = new CharacterBuilder.HumanoidParameters();
		var totalHeight = humanoidParameters.upperLegLength + humanoidParameters.lowerLegLength 
			+ humanoidParameters.torsoLength + humanoidParameters.neckLength + humanoidParameters.headLength;
		var desiredHeight = 2f;
		var scaleFactor = desiredHeight/totalHeight;

		modelScale.Scale = Vector3.One * scaleFactor;

		modelRoot.Translate(Vector3.Up * (humanoidParameters.upperLegLength + humanoidParameters.lowerLegLength));
		characterBuilder = CharacterBuilder.buildHumanoid(modelRoot, humanoidParameters);
		meshes = GenericUtils.NodeUtilities.FindChildren(this, (x) => x is MeshInstance3D).Select((x) => (x as MeshInstance3D)).ToList();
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
}
