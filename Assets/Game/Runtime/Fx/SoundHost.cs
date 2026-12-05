using NycGame.Audio;
using UnityEngine;

namespace NycGame.Fx
{
    /// <summary>
    /// Created on first use by <see cref="EveningSounds"/>: parents its pooled voices and ticks their timed fades and
    /// the clip warm-up. It lives in the active scene, so a restart destroys it and the pool is rebuilt.
    /// </summary>
    [AddComponentMenu("")]
    public class SoundHost : MonoBehaviour
    {
        void Update() => EveningSounds.Tick();
    }
}
