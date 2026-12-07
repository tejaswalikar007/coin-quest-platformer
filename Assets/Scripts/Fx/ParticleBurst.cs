using UnityEngine;

namespace Week3
{
    /// <summary>
    /// One-shot particle bursts for coins, deaths and stomps. One component lives on the
    /// GameManager object with the dot sprite assigned; effects build themselves at runtime,
    /// so there are no particle prefabs to keep in sync.
    /// </summary>
    public class ParticleBurst : MonoBehaviour
    {
        public Sprite dotSprite;

        static ParticleBurst instance;
        Material material;

        void Awake()
        {
            instance = this;
        }

        public static void Spawn(Vector3 position, Color color, int count)
        {
            if (instance == null || instance.dotSprite == null) return;
            instance.Emit(position, color, count);
        }

        void Emit(Vector3 position, Color color, int count)
        {
            GameObject go = new GameObject("Particle burst");
            go.transform.position = position;
            // Configure while inactive; a newly added ParticleSystem can otherwise
            // begin playing before its duration and playOnAwake settings are applied.
            go.SetActive(false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 4.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startColor = color;
            main.gravityModifier = 1.7f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.material = MaterialForSprite();
                renderer.sortingOrder = 20;
            }

            go.SetActive(true);
            ps.Emit(count);
            Destroy(go, 1.6f);
        }

        Material MaterialForSprite()
        {
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return null;
                material = new Material(shader);
                material.mainTexture = dotSprite.texture;
            }
            return material;
        }
    }
}
