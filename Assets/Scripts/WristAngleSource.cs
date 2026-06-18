using UnityEngine;

/// <summary>
/// Abstract source of the right-wrist tilt angle that drives the pseudo-haptic
/// illusion. Implementations supply the angle from Quest hand tracking
/// (<see cref="OvrWristAngleSource"/>) or from an external program over TCP
/// (<see cref="TcpWristAngleSource"/>), so a scene can run on Quest or on a
/// flat-screen Windows build without changing the consumer scripts.
/// </summary>
public abstract class WristAngleSource : MonoBehaviour
{
    /// <summary>True when a live wrist angle is available this frame.</summary>
    public abstract bool IsTracked { get; }

    /// <summary>
    /// Raw wrist rotation about x, in the same 0-360 euler convention that
    /// OVRSkeleton reports. Consumers apply their own offset/inversion.
    /// </summary>
    public abstract float WristAngleX { get; }
}
