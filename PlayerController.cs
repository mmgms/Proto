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

		if (e.IsActionPressed("inventory_next"))
		{
			characterScene.requestSelectNextSlot(1);
		}

		if (e.IsActionPressed("inventory_prev"))
		{
			characterScene.requestSelectNextSlot(-1);
		}

		if (e.IsActionPressed("select_slot_1"))
		{
			characterScene.requestSelectSlot(0);
		}

		if (e.IsActionPressed("select_slot_2"))
		{
			characterScene.requestSelectSlot(1);
		}

		if (e.IsActionPressed("select_slot_3"))
		{
			characterScene.requestSelectSlot(2);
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
			characterScene.requestAttack();
			characterScene.reuestReleaseThrow();
		}
	}
}