using UnityEngine;

/// <summary>
/// Wrist angle from Quest hand tracking. Preserves the original behavior: the
/// angle is read from the right OVRSkeleton and gated on the right OVRHand being
/// tracked. Use this source in the Quest (Android) scenes.
/// </summary>
public class OvrWristAngleSource : WristAngleSource
{
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private OVRSkeleton rightSkeleton;

    public override bool IsTracked => rightHand != null && rightHand.IsTracked;

    public override float WristAngleX => rightSkeleton.transform.rotation.eulerAngles.x;
}
