using NycGame.Player;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Plays a footstep for every stride of planar distance the player covers on the ground.</summary>
    public class Footsteps : MonoBehaviour
    {
        /// <summary>Speed where the walk clip plays at full speed in <see cref="NycGame.Player.PlayerAnimator"/>; above it the run blend starts.</summary>
        const float RunBlendStart = 1.6f;
        const float MinAirTime = 0.2f;

        [SerializeField] PlayerController player;
        [SerializeField] float walkStride = 0.83f;
        [SerializeField] float runStride = 1.97f;
        [SerializeField] float walkVolume = 0.35f;
        [SerializeField] float runVolume = 0.5f;

        AudioSource source;
        AudioClip[] clips;
        float travelled, airTime;
        int lastClip = -1;

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            clips = StreetSounds.Footsteps;

            var go = new GameObject("Footsteps");
            go.transform.SetParent(transform, false);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.5f;
            source.minDistance = 1f;
            source.maxDistance = 20f;
            source.dopplerLevel = 0f;
        }

        void Update()
        {
            if (player == null) return;
            if (player.IsRiding)
            {
                travelled = 0f;
                airTime = 0f;
                return;
            }
            if (!player.IsGrounded)
            {
                airTime += Time.deltaTime;
                return;
            }

            float speed = player.PlanarSpeed;
            bool running = speed > Mathf.Lerp(RunBlendStart, player.RunSpeed, 0.5f);
            if (airTime > MinAirTime)
            {
                Step(running ? runVolume : walkVolume);
                travelled = 0f;
            }
            airTime = 0f;

            float stride = running ? runStride : walkStride;
            travelled += speed * Time.deltaTime;
            if (travelled < stride) return;
            travelled = Mathf.Repeat(travelled, stride);
            Step(running ? runVolume : walkVolume);
        }

        void Step(float volume)
        {
            int index = Random.Range(0, clips.Length);
            if (index == lastClip) index = (index + 1) % clips.Length;
            lastClip = index;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(clips[index], volume);
        }
    }
}
