using Godot;

namespace Definitions;

public enum KeyId {SecurityRoom, StaffArea}
public enum NpcType {Guard, ShopKeeper}

public static class UI
{
	public static Vector2I itemIconSize = Vector2I.One * 64;
}

public static class Layers
{
	public static uint staticLayer = 0b1;
	public static uint hitboxLayer = 0b100;
	public static uint interactableLayer = 0b1000;
	public static uint rbLayer = 0b100000;
}

public static class Physics
{
	public static Vector3 gravity = 10 * Vector3.Down;
}


public class DamageInfo: HitBox3D.HitData
{
	public float damage;
	public bool addKnockbackOnProjectile;
	public float projectileKnockBack;
	public Vector3 projectileOrigin;
	public bool isLethal;
	public bool isExplosion;
	public Vector3 explosionCenter;
	public float explosionKnockBack;
}