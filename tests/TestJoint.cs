using Godot;
using System;
using System.Threading.Tasks;

public partial class TestJoint : Node3D
{

	public override void _Ready()
	{
		Engine.MaxFps = 60;
		_ = setupAsync();
	}

	public RigidBody3D addRigidbodyAt(Transform3D transform3D, float lenZ)
	{
		var rb = new RigidBody3D();
		AddChild(rb);
		rb.Transform = transform3D;

		var coll = new CollisionShape3D();
		var shape = new BoxShape3D();
		coll.Shape = shape;
		shape.Size = new Vector3(0.1f, 0.1f, lenZ );
		coll.Position = Vector3.Back * lenZ/2;

		var meshInstance = new MeshInstance3D();
		var mesh = new BoxMesh();
		mesh.Size = shape.Size;
		meshInstance.Mesh = mesh;
		rb.AddChild(meshInstance);
		meshInstance.Transform = coll.Transform;

		rb.AddChild(coll);

		return rb;

	}
	

	public async Task setupAsync()
	{
		var tree = GetTree();
		var rb = addRigidbodyAt(Transform3D.Identity, 0.5f);

		// rb.AxisLockLinearX = true;
		// rb.AxisLockLinearY = true;
		// rb.AxisLockLinearZ = true;

		rb.Freeze = true;

		var childRb = addRigidbodyAt(Transform3D.Identity.Translated(Vector3.Back * 0.5f), 0.5f);
		var childRbchild = addRigidbodyAt(Transform3D.Identity.Translated(Vector3.Back * 0.5f * 2), 0.5f);

		var child1Rb = addRigidbodyAt(Transform3D.Identity.Rotated(Vector3.Up, Mathf.Pi/2).TranslatedLocal(Vector3.Back * 0.1f), 0.5f);

		await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
		await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

		Joint3D joint = addJoint(rb, childRb);
		Joint3D joint1 = addJoint(rb, child1Rb);
		Joint3D jj = addJoint(childRb, childRbchild);

		DebugDraw3D.DrawGizmo(joint.GlobalTransform, null, false, 1000);
		DebugDraw3D.DrawGizmo(joint1.GlobalTransform, null, false, 1000);
		await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);




	}

	private Joint3D addJoint(RigidBody3D rb, RigidBody3D childRb)
	{
		var joint = new Generic6DofJoint3D();
		// joint.RotateY(Mathf.Pi/2);
		joint.ExcludeNodesFromCollision = true;

		AddChild(joint);
		joint.GlobalTransform = childRb.GlobalTransform;//.RotatedLocal(Vector3.Up, Mathf.Pi/2);

		joint.SetParamX(Generic6DofJoint3D.Param.AngularLowerLimit, Mathf.DegToRad(-45));
		joint.SetParamX(Generic6DofJoint3D.Param.AngularUpperLimit, Mathf.DegToRad(0));

		joint.NodeA = joint.GetPathTo(rb);
		joint.NodeB = joint.GetPathTo(childRb);
		return joint;
	}
}
