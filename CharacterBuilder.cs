using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

public class BodyPart
{
	public Shape3D shape;
	public Mesh mesh;
	public float lengthZ;
	public Vector3 meshOffset;
}

public class BodyPartInfo
{
	public Node3D node;
	public Transform3D originalLocalTransform;
	public BodyPart bodyPart;
	public List<BodyPartInfo> children = [];
}

public class CharacterBuilder
{
	public Node3D root;

	private List<BodyPartInfo> bodyPartInfos = [];

	public int createRoot(Node3D parent, BodyPart bodyPart)
	{
		root = new Node3D();

		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = bodyPart.mesh;
		root.AddChild(meshInstance);
		meshInstance.Position = bodyPart.meshOffset;
		parent.AddChild(root);

		bodyPartInfos.Add(new BodyPartInfo{
			node = root, 
			bodyPart=bodyPart,
			originalLocalTransform = root.Transform
		});

		return bodyPartInfos.Count-1;
	}
	
	public int attachLimb(int parentId, BodyPart bodyPart, Transform3D localTransform)
	{
		var child = new Node3D();
		var parent = bodyPartInfos[parentId].node;
		parent.AddChild(child);
		child.Transform = localTransform;

		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = bodyPart.mesh;
		meshInstance.Position = bodyPart.meshOffset;
		child.AddChild(meshInstance);

		bodyPartInfos.Add(new BodyPartInfo{
			node = child, 
			bodyPart=bodyPart,
			originalLocalTransform = child.Transform});

		return bodyPartInfos.Count-1;
	} 

	public void moveToTarget(int bone1, int bone2, Vector3 targetPositionGlobalSpace)
	{
		var info1 = bodyPartInfos[bone1];
		var info2 = bodyPartInfos[bone2];
		var pole = (info1.node.GetParent() as Node3D).GlobalTransform * info1.originalLocalTransform * Vector3.Up; 
		DebugDraw3D.DrawSphere(pole, 0.1f, Colors.Red);

		var (a, b) = TwoBoneIK.solve(
			info1.node.GlobalTransform, 
			info2.originalLocalTransform, 
			info2.bodyPart.lengthZ,
			targetPositionGlobalSpace,
			pole
			);
		
		info1.node.GlobalTransform = a;
		info2.node.Transform = b;

	}

	public struct HumanoidParameters
	{
		public float hipWidth = 2;
		public float hipHeight = 1;
		public float hipDepth = 1;

		public float upperLegLength = 2.5f;
		public float upperLegSize = 0.5f;
		public float torsoLength = 3f;
		public float lowerLegLength = 3f;
		public float lowerLegSize = 0.4f;
		public float upperArmLength = 2.5f;
		public float upperArmSize = 0.5f;
		public float lowerArmLength = 3f;
		public float lowerArmSize = 0.4f;
		public float neckLength = 0.2f;
		public float neckWidth = 0.1f;
		public float neckDepth = 0.1f;
		public float headLength = 1f;
		public float headWidth = 0.5f;
		public float headDepth = 0.5f;

		public HumanoidParameters()
		{
		}
	}

	public static CharacterBuilder buildHumanoid(Node3D parent, HumanoidParameters parameters)
	{

		var characterBuilder = new CharacterBuilder();
		
		var root = characterBuilder.createRoot(parent, new BodyPart
		{
			mesh = new BoxMesh{Size = new Vector3(parameters.hipWidth, parameters.hipHeight, parameters.hipDepth)}
		});

		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperLegMesh = new BoxMesh{Size = new Vector3(parameters.upperLegSize, parameters.upperLegSize, parameters.upperLegLength)};
			var upperLeg = characterBuilder.attachLimb(root, new BodyPart
			{
				mesh = upperLegMesh,
				meshOffset = new Vector3(0, 0, parameters.upperLegLength/2),
				lengthZ = parameters.upperLegLength
			}, 
			new Transform3D(Basis.Identity, offset * parameters.hipWidth/2).RotatedLocal(Vector3.Right, Mathf.Pi/2));

			var lowerLegMesh = new BoxMesh{Size = new Vector3(parameters.lowerLegSize, parameters.lowerLegSize, parameters.lowerLegLength)};
			var lowerLeg = characterBuilder.attachLimb(upperLeg, new BodyPart
			{
				mesh = lowerLegMesh,
				meshOffset = new Vector3(0, 0, parameters.lowerLegLength/2),
				lengthZ = parameters.lowerLegLength
			}, 
			new Transform3D(Basis.Identity, Vector3.Back * parameters.upperLegLength));
		}

		var torsoWidth = parameters.hipWidth * 0.9f;
		var torsoDepth = parameters.hipDepth * 0.8f;
		var torsoMesh = new BoxMesh{Size = new Vector3(torsoWidth, parameters.torsoLength, torsoDepth)};

		var torso = characterBuilder.attachLimb(root, new BodyPart
		{
			mesh = torsoMesh,
			meshOffset = new Vector3(0, parameters.torsoLength/2, 0)
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.hipHeight/2));


		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperArmMesh = new BoxMesh{Size = new Vector3(parameters.upperArmSize, parameters.upperArmSize, parameters.upperArmLength)};
			var upperArm = characterBuilder.attachLimb(torso, new BodyPart
			{
				mesh = upperArmMesh,
				meshOffset = new Vector3(0, 0, parameters.upperArmLength/2),
				lengthZ = parameters.upperArmLength
			}, 
			new Transform3D(Basis.Identity, Vector3.Up * parameters.torsoLength + offset * torsoWidth/2).RotatedLocal(Vector3.Up, Mathf.Sign(offset.X) * Mathf.Pi/2));

			var lowerArmMesh = new BoxMesh{Size = new Vector3(parameters.lowerArmSize, parameters.lowerArmSize, parameters.lowerArmLength)};
			var lowerArm = characterBuilder.attachLimb(upperArm, new BodyPart
			{
				mesh = lowerArmMesh,
				meshOffset = new Vector3(0, 0, parameters.lowerArmLength/2),
				lengthZ = parameters.lowerArmLength
			}, 
			new Transform3D(Basis.Identity, Vector3.Back * parameters.upperArmLength));
		}

		var neckMesh = new BoxMesh{Size = new Vector3(parameters.neckWidth, parameters.neckLength, parameters.neckDepth)};

		var neck = characterBuilder.attachLimb(torso, new BodyPart
		{
			mesh = neckMesh,
			meshOffset = new Vector3(0, parameters.neckLength/2, 0)
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.torsoLength));

		var headMesh = new BoxMesh{Size = new Vector3(parameters.headWidth, parameters.headLength, parameters.headDepth)};

		var head = characterBuilder.attachLimb(neck, new BodyPart
		{
			mesh = headMesh,
			meshOffset = new Vector3(0, parameters.headLength/2, 0)
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.neckLength));

		return characterBuilder;
		
	}
	

}

public static class TwoBoneIK
{
	//z axis along bone
	//second bone can only move around x
	public static (Transform3D First, Transform3D Second) solve(
		Transform3D firstBoneGlobal,
		Transform3D secondBoneLocalOriginal,
		float bone2Length,
		Vector3 targetGlobalPosition,
		Vector3 poleGlobalPosition)
		{
			var a = firstBoneGlobal.Origin;
			var b = (firstBoneGlobal * secondBoneLocalOriginal).Origin;

			var p = poleGlobalPosition;
			var t = targetGlobalPosition;

			var toT = t - a;

			var bone1GlobalTransform = new Transform3D(Basis.Identity, a).LookingAt(p, null, true);

			var (founSol, angle1, angle2) = CalcIK_2D_TwoBoneAnalytic(false, a.DistanceTo(b), bone2Length, 
				new Vector2(toT.Dot(bone1GlobalTransform.Basis.Z), toT.Dot(bone1GlobalTransform.Basis.Y)) );

			bone1GlobalTransform = bone1GlobalTransform.RotatedLocal(Vector3.Right, -angle1);
			var bone2Local = secondBoneLocalOriginal.RotatedLocal(Vector3.Right, -angle2);

			return (bone1GlobalTransform, bone2Local);


		}

		///***************************************************************************************
		/// CalcIK_2D_TwoBoneAnalytic
		/// Given a two bone chain located at the origin (bone1 is the parent of bone2), this
		/// function will compute the bone angles needed for the end of the chain to line up
		/// with a target position. If there is no valid solution, the angles will be set to
		/// get as close to the target as possible.
		///  
		/// returns: True when a valid solution was found.
		///***************************************************************************************
		public static (bool, float, float) CalcIK_2D_TwoBoneAnalytic
		(
			bool solvePosAngle2, // Solve for positive angle 2 instead of negative angle 2
			float length1,      // Length of bone 1. Assumed to be >= zero
			float length2,      // Length of bone 2. Assumed to be >= zero
			Vector2 target
		)
		{
			Debug.Assert(length1 >= 0);
			Debug.Assert(length2 >= 0);
			var angle2 = 0f;
		
			const float epsilon = 0.0001f; // used to prevent division by small numbers
		
			bool foundValidSolution = true;
		
			float targetDistSqr = (target.X*target.X + target.Y*target.Y);
		
			//===
			// Compute a new value for angle2 along with its cosine
			float sinAngle2;
			float cosAngle2;
		
			float cosAngle2_denom = 2*length1*length2;
			if( cosAngle2_denom > epsilon )
			{
				cosAngle2 =   (targetDistSqr - length1*length1 - length2*length2)
							/ (cosAngle2_denom);
		
				// if our result is not in the legal cosine range, we can not find a
				// legal solution for the target
				if( (cosAngle2 < -1.0) || (cosAngle2 > 1.0) )
					foundValidSolution = false;
		
				// clamp our value into range so we can calculate the best
				// solution when there are no valid ones
				cosAngle2 = Mathf.Max(-1, Mathf.Min( 1, cosAngle2 ) );
		
				// compute a new value for angle2
				angle2 = Mathf.Acos( cosAngle2 );
		
				// adjust for the desired bend direction
				if( !solvePosAngle2 )
					angle2 = -angle2;
		
				// compute the sine of our angle
				sinAngle2 = Mathf.Sin( angle2 );
			}
			else
			{
				// At least one of the bones had a zero length. This means our
				// solvable domain is a circle around the origin with a radius
				// equal to the sum of our bone lengths.
				float totalLenSqr = (length1 + length2) * (length1 + length2);
				if(    targetDistSqr < (totalLenSqr-epsilon)
					|| targetDistSqr > (totalLenSqr+epsilon) )
				{
					foundValidSolution = false;
				}
		
				// Only the value of angle1 matters at this point. We can just
				// set angle2 to zero. 
				angle2    = 0.0f;
				cosAngle2 = 1.0f;
				sinAngle2 = 0.0f;
			}
		
			//===
			// Compute the value of angle1 based on the sine and cosine of angle2
			float triAdjacent = length1 + length2*cosAngle2;
			float triOpposite = length2*sinAngle2;
		
			float tanY = target.Y*triAdjacent - target.X*triOpposite;
			float tanX = target.X*triAdjacent + target.Y*triOpposite;
		
			// Note that it is safe to call Atan2(0,0) which will happen if targetX and
			// targetY are zero
			var angle1 = Mathf.Atan2( tanY, tanX );
		
			return (foundValidSolution, angle1, angle2);
		}
}