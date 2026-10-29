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

	public override void _Ready()
	{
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
