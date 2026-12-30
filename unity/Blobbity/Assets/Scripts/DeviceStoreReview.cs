namespace Blobbity.Player
{

// iOS only for now; every other platform does nothing.
internal sealed class DeviceStoreReview : IStoreReview
{
    public void Request()
    {
#if UNITY_IOS && !UNITY_EDITOR
        UnityEngine.iOS.Device.RequestStoreReview();
#endif
    }
}
}
