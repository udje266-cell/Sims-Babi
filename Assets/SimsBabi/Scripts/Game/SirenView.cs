using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>La rampe et la sirène d'une voiture de police ou d'une ambulance : éteintes en ronde, allumées en urgence.</summary>
    public sealed class SirenView : MonoBehaviour
    {
        const float RoofHeight = 1.93f, AmbulanceRoof = 2.26f, HalfBar = 0.55f, FlashSeconds = 0.24f, SirenSeconds = 1.2f, HearMeters = 50f, Loudness = 0.35f;

        /// <summary>Peinture des portes ; le reste de la voiture est blanc.</summary>
        public static readonly Color Doors = new Color(0.07f, 0.16f, 0.42f);
        static readonly Color Blue = new Color(0.15f, 0.4f, 1f), Red = new Color(1f, 0.14f, 0.12f), Dark = new Color(0.1f, 0.12f, 0.2f);
        static AudioClip shared;

        readonly Renderer[] lamps = new Renderer[2];
        Material blue, red, off;
        AudioSource siren;
        bool isOn;
        int shown = -1;

        /// <param name="body">Le modèle de la voiture : la rampe penche avec lui.</param>
        /// <param name="isAmbulance">Toit plus haut, et deux lampes bleues.</param>
        public void Initialize(Transform body, Shapes shapes, bool isAmbulance = false)
        {
            transform.SetParent(body, false);
            blue = shapes.GetMaterial(Blue);
            red = isAmbulance ? blue : shapes.GetMaterial(Red);
            float roof = isAmbulance ? AmbulanceRoof : RoofHeight;
            off = shapes.GetMaterial(Dark);
            AddBox(new Vector3(0f, roof, 0f), new Vector3(HalfBar * 2f + 0.1f, 0.05f, 0.3f), shapes.GetMaterial(new Color(0.08f, 0.08f, 0.09f)));
            lamps[0] = AddBox(new Vector3(-HalfBar / 2f, roof + 0.08f, 0f), new Vector3(HalfBar, 0.12f, 0.24f), off);
            lamps[1] = AddBox(new Vector3(HalfBar / 2f, roof + 0.08f, 0f), new Vector3(HalfBar, 0.12f, 0.24f), off);
            siren = gameObject.AddComponent<AudioSource>();
            siren.spatialBlend = 1f;
            siren.maxDistance = HearMeters;
            siren.volume = Loudness;
            siren.loop = true;
            siren.clip = MakeSiren();
        }

        Renderer AddBox(Vector3 place, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(transform, false);
            box.transform.localPosition = place;
            box.transform.localScale = size;
            var renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        public void Tick(bool isUrgent)
        {
            if (isUrgent != isOn)
            {
                isOn = isUrgent;
                if (isOn) siren.Play();
                else siren.Stop();
            }
            // Une lampe puis l'autre.
            int flash = isOn ? 1 + (int)(Time.time / FlashSeconds) % 2 : 0;
            if (flash == shown) return;
            shown = flash;
            lamps[0].sharedMaterial = flash == 1 ? blue : off;
            lamps[1].sharedMaterial = flash == 2 ? red : off;
        }

        /// <summary>Deux notes qui se répètent, fabriquées une fois.</summary>
        static AudioClip MakeSiren()
        {
            if (shared != null) return shared;
            const int rate = 22050;
            var samples = new float[(int)(rate * SirenSeconds)];
            float half = SirenSeconds / 2f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate, inNote = time < half ? time : time - half, edge = Mathf.Min(1f, Mathf.Min(inNote, half - inNote) * 60f);
                float hertz = time < half ? 435f : 580f;
                samples[i] = (Mathf.Sin(inNote * hertz * 2f * Mathf.PI) + 0.3f * Mathf.Sin(inNote * hertz * 4f * Mathf.PI)) * 0.3f * edge;
            }
            shared = AudioClip.Create("Sirène", samples.Length, 1, rate, false);
            shared.SetData(samples, 0);
            return shared;
        }
    }
}
