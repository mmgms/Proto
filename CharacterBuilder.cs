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
	public Node3D parent;
	public Transform3D originalLocalTransform;
	public BodyPart bodyPart;
	public List<BodyPartInfo> children = [];
}

public class CharacterBuilder
{
	public Node3D root;

	private List<BodyPartInfo> bodyPartInfos = [];

	public int hipId = 0;
	public int upperRightLegId = 0;
	public int lowerRightLegId = 0;
	public int upperLeftLegId = 0;
	public int lowerLeftLegId = 0;

	public int upperRightArmId = 0;
	public int lowerRightArmId = 0;
	public int upperLeftArmId = 0;
	public int lowerLeftArmId = 0;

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
			parent = parent, 
			bodyPart=bodyPart,
			originalLocalTransform = child.Transform});

		return bodyPartInfos.Count-1;
	} 

	public Node3D getNode(int boneId)
	{
		return bodyPartInfos[boneId].node;
	}
	public BodyPartInfo getInfo(int boneId)
	{
		return bodyPartInfos[boneId];
	}

	public void moveToTarget(int bone1, int bone2, Vector3 targetPositionGlobalSpace, Vector3 polePositionGlobalSpace)
	{
		var info1 = bodyPartInfos[bone1];
		var info2 = bodyPartInfos[bone2];
		var pole = polePositionGlobalSpace; 

		var (a, b) = TwoBoneIK.solve(
			info1.parent.GlobalTransform * info1.originalLocalTransform, 
			info2.originalLocalTransform, 
			info2.bodyPart.lengthZ,
			targetPositionGlobalSpace,
			pole
			);
		
		info1.node.GlobalTransform = a;
		info2.node.Transform = b;

	}

	public void moveBoneLocal(int id, Vector3 offset)
	{
		var info = bodyPartInfos[id];
		info.node.Position = info.originalLocalTransform.Origin + offset;
	}

	public class HumanoidParameters
	{
		public float height = 2f;
		public float width = 2f;
		public float depth = 0.1f;

		public float lTorsoHipPerc = 0.25f;
		public float lLegsPerc = 0.6f;
		public float lHeadNeckPerc {get {return 1 - lTorsoHipPerc -  lLegsPerc;}}

		public float lHipPerc = 0.2f;
		public float lTorsoPerc {get {return 1 - lHipPerc;}}
		public float lUpperLegperc = 0.5f;
		public float lLowerLegperc {get {return 1 - lUpperLegperc;}}
		public float lNeckPerc {get {return 1 - lHeadperc;}}
		public float lHeadperc = 0.8f;

		public float wArmsPerc = 0.8f;
		public float whipPerc {get {return 1 - wArmsPerc;}}

		public float lUpperArmPerc = 0.5f;
		public float lLowerArmPerc {get {return 1 - lUpperArmPerc;}}

		public float hipWidth {get {return width * whipPerc;}}
		public float hipLength {get {return height * lTorsoHipPerc * lHipPerc;}}
		public float hipDepth {get {return depth;}}
		public float upperLegLength {get {return height * lLegsPerc * lUpperLegperc;}}
		public float upperLegSize {get {return hipWidth * 0.25f;}}
		public float torsoWidth {get {return hipWidth * 0.9f;}}
		public float torsoDepth {get {return hipDepth * 0.8f;}}

		public float torsoLength {get {return height * lTorsoHipPerc * lTorsoPerc;}}
		public float lowerLegLength {get {return height * lLegsPerc * lLowerLegperc;}}
		public float lowerLegSize {get {return upperLegSize * 0.8f;}}
		public float upperArmLength {get {return width * wArmsPerc * lUpperArmPerc/2;}}
		public float upperArmSize {get {return torsoLength * 0.2f;}}
		public float lowerArmLength {get {return width * wArmsPerc * lLowerArmPerc/2;}}
		public float lowerArmSize {get {return upperArmSize * 0.8f;}}
		public float neckLength {get {return height * lHeadNeckPerc * lNeckPerc;}}
		public float neckWidth {get {return headWidth * 0.5f;}}
		public float neckDepth {get {return headDepth * 0.5f;}}
		public float headLength {get {return height * lHeadNeckPerc * lHeadperc;}}
		public float headWidth {get {return torsoWidth * 0.4f;}}
		public float headDepth {get {return torsoDepth * 0.3f;}}

		public HumanoidParameters(float height=2.1f, float width=3, float depth=0.3f)
		{
			this.height = height;
			this.width = width;
			this.depth = depth;
		}

		public float getComHeight()
		{
			return upperLegLength + lowerLegLength;
		}

	}

	public static CharacterBuilder buildHumanoid(Node3D parent, HumanoidParameters parameters)
	{

		var characterBuilder = new CharacterBuilder();
		
		var hip = characterBuilder.createRoot(parent, new BodyPart
		{
			mesh = new BoxMesh{Size = new Vector3(parameters.hipWidth, parameters.hipLength, parameters.hipDepth)}
		});
		characterBuilder.hipId = hip;

		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperLegMesh = new BoxMesh{Size = new Vector3(parameters.upperLegSize, parameters.upperLegSize, parameters.upperLegLength)};
			var upperLeg = characterBuilder.attachLimb(hip, new BodyPart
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

			if (offset.X > 0)
			{
				characterBuilder.upperRightLegId = upperLeg;
				characterBuilder.lowerRightLegId = lowerLeg;
			}
			else
			{
				characterBuilder.upperLeftLegId = upperLeg;
				characterBuilder.lowerLeftLegId = lowerLeg;
			}
		}

		var torsoMesh = new BoxMesh{Size = new Vector3(parameters.torsoWidth, parameters.torsoLength, parameters.torsoDepth)};

		var torso = characterBuilder.attachLimb(hip, new BodyPart
		{
			mesh = torsoMesh,
			meshOffset = new Vector3(0, parameters.torsoLength/2, 0)
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.hipLength/2));


		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperArmMesh = new BoxMesh{Size = new Vector3(parameters.upperArmSize, parameters.upperArmSize, parameters.upperArmLength)};
			var upperArm = characterBuilder.attachLimb(torso, new BodyPart
			{
				mesh = upperArmMesh,
				meshOffset = new Vector3(0, 0, parameters.upperArmLength/2),
				lengthZ = parameters.upperArmLength
			}, 
			new Transform3D(Basis.Identity, Vector3.Up * parameters.torsoLength + offset * parameters.torsoWidth/2).RotatedLocal(Vector3.Up, Mathf.Sign(offset.X) * Mathf.Pi/2));

			var lowerArmMesh = new BoxMesh{Size = new Vector3(parameters.lowerArmSize, parameters.lowerArmSize, parameters.lowerArmLength)};
			var lowerArm = characterBuilder.attachLimb(upperArm, new BodyPart
			{
				mesh = lowerArmMesh,
				meshOffset = new Vector3(0, 0, parameters.lowerArmLength/2),
				lengthZ = parameters.lowerArmLength
			}, 
			new Transform3D(Basis.Identity, Vector3.Back * parameters.upperArmLength));

			if (offset.X > 0)
			{
				characterBuilder.upperRightArmId = upperArm;
				characterBuilder.lowerRightArmId = lowerArm;
			}
			else
			{
				characterBuilder.upperLeftArmId = upperArm;
				characterBuilder.lowerLeftArmId = lowerArm;
			}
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
			meshOffset = new Vector3(0, parameters.headLength/2, parameters.neckDepth)
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.neckLength));

		return characterBuilder;
		
	}
	

}

public static class TwoBoneIK
{
	public static (Transform3D First, Transform3D Second) solve(
		Transform3D firstBoneGlobalOriginal,
		Transform3D secondBoneLocalOriginal,
		float bone2Length,
		Vector3 targetGlobalPosition,
		Vector3 poleGlobalPosition)
		{
			var a = firstBoneGlobalOriginal.Origin;
			var b = (firstBoneGlobalOriginal * secondBoneLocalOriginal).Origin;

			var p = poleGlobalPosition;
			var t = targetGlobalPosition;

			var toT = t - a;

			var plane = new Plane(a, p, t);
			var z = (p - a).Normalized();
			var x = -plane.Normal;
			var y = z.Cross(x);

			// var bone1GlobalTransform = firstBoneGlobalOriginal.LookingAt(p, null, true);
			var bone1GlobalTransform = new Transform3D(new Basis(x, y, z), a);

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