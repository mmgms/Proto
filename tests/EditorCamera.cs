using Godot;

public partial class EditorCamera: Node
{
	
	[Export]
	public Camera3D camera3D;
	[Export]
	public Node3D pitch;
	[Export]
	public Node3D yaw;

	private float speed = 10;

	private FPSCameraController3D fPSCameraController3D;

	public override void _Ready()
	{
		fPSCameraController3D = new FPSCameraController3D(camera3D, pitch, yaw);
		fPSCameraController3D.SetMouseInputCallback();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		fPSCameraController3D.handleInput(e);
	}

	public override void _PhysicsProcess(double delta)
	{
		var direction = Input.GetVector("left", "right", "forward", "back");
		var globalDir = camera3D.GlobalBasis.Z * direction.Y + camera3D.GlobalBasis.X * direction.X;
		yaw.GlobalPosition += globalDir * speed * (float)delta;

		fPSCameraController3D.updateCamera((float)delta);
		
	}
}