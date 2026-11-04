using System;
using System.Linq;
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

		if (e is InputEventKey)
		{
			var keyPress = e as InputEventKey;
			foreach (var i in Enumerable.Range((int)Key.Key0, 9))
			{
				if (keyPress.Pressed && keyPress.Keycode == (Key)i) 
				{
					characterScene.requestSelectSlot(i - (int)Key.Key0-1);				
				}	
			}
		}

		if (e.IsActionPressed("crouch"))
		{
			characterScene.requestCrouchToggle();
		}

		// if (e.IsActionPressed("crouch"))
		// {
		// 	characterScene.requestCrouch();
		// }

		// if (e.IsActionReleased("crouch"))
		// {
		// 	characterScene.requestUnCrouch();
		// }

		if (e.IsActionPressed("use"))
		{
			characterScene.requestUse();
		}

		if (e.IsActionPressed("throw"))
		{
			characterScene.requestAim();
			characterScene.requestChargeThrow();
		}

		if (e.IsActionReleased("throw"))
		{
			characterScene.requestUnAim();
			characterScene.requestUnChargeThrow();
		}

		if (e.IsActionPressed("shoot"))
		{
			characterScene.requestShoot();
			characterScene.reuestReleaseThrow();
		}
	}
}