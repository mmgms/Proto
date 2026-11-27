using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class TestCharacterBuilder: Node
{
	[Export]
	public Node3D parent;


	private Vector3 ikTarget;
	private CharacterBuilder characterBuilder;
	public override void _Ready()
	{
		Engine.MaxFps = 60;

		characterBuilder = CharacterBuilder.buildHumanoid(parent, new CharacterBuilder.HumanoidParameters());

	}

	public override void _PhysicsProcess(double delta)
	{
	}
} 