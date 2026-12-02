using NycGame.World;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Crossfades street, interior, wind and elevator ambience based on the player's area.</summary>
    public class AmbientAudio : MonoBehaviour
    {
        [SerializeField] AreaTracker areaTracker;
        [SerializeField] float fadeSpeed = 1.2f;
        [SerializeField] float streetVolume = 0.5f;
        [SerializeField] float interiorVolume = 0.35f;
        [SerializeField] float windVolume = 0.55f;
        [SerializeField] float elevatorVolume = 0.4f;

        AudioSource street, interior, wind, elevator, oneShot;
        AudioClip ding;

        public static AmbientAudio Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            street = MakeLoop(ProceduralAudio.CityStreet());
            interior = MakeLoop(ProceduralAudio.InteriorHum());
            wind = MakeLoop(ProceduralAudio.Wind());
            elevator = MakeLoop(ProceduralAudio.ElevatorMotor());
            ding = ProceduralAudio.Ding();

            var go = new GameObject("OneShot");
            go.transform.SetParent(transform, false);
            oneShot = go.AddComponent<AudioSource>();
            oneShot.spatialBlend = 0.6f;
            oneShot.playOnAwake = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource MakeLoop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.Play();
            return source;
        }

        void Update()
        {
            Area area = areaTracker != null ? areaTracker.Current : Area.Street;
            float k = fadeSpeed * Time.unscaledDeltaTime;
            Fade(street, area == Area.Street ? streetVolume : area == Area.Lobby ? streetVolume * 0.25f : area == Area.Terrace ? streetVolume * 0.2f : 0f, k);
            Fade(interior, area == Area.Lobby || area == Area.Penthouse ? interiorVolume : area == Area.Elevator ? interiorVolume * 0.4f : 0f, k);
            Fade(wind, area == Area.Terrace ? windVolume : area == Area.Penthouse ? windVolume * 0.15f : 0f, k);
            Fade(elevator, area == Area.Elevator ? elevatorVolume : 0f, k);
        }

        static void Fade(AudioSource source, float target, float step) =>
            source.volume = Mathf.MoveTowards(source.volume, target, step);

        public void PlayDing(Vector3 position)
        {
            oneShot.transform.position = position;
            oneShot.PlayOneShot(ding, 0.7f);
        }
    }
}
