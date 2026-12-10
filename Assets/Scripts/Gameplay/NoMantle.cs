using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Marker for colliders Rudolph must not climb with the ledge mantle (level boundary snowbanks),
    /// so the mantle can't be used to leave the playable route.
    /// </summary>
    [DisallowMultipleComponent]
    public class NoMantle : MonoBehaviour
    {
    }
}
