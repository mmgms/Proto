using System;
using Godot;

public class PlayerController
{

	private CharacterScene characterScene;
	private Node3D cameraYaw;
	public PlayerController(CharacterScene characterScene, Node3D yaw)
	{
		this.characterScene = characterScene;
		cameraYaw = yaw; 
	}

	public void process(float delta)
	{
		var direction = Input.GetVector("left", "right", "forward", "back");
		
		characterScene.setLocalMovementDirection(direction);
		characterScene.setDesiredHeading(-cameraYaw.GlobalBasis.Z);

	}

	public void handleInput(InputEvent e)
	{
		if (e.IsActionPressed("jump"))
		{
			characterScene.requestJump();
		}

		if (e.IsActionPressed("climb"))
		{
			characterScene.requestClimb();
		}
	}
}