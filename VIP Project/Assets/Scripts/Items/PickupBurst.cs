using UnityEngine;

namespace VIPProject.Items
{
    /// <summary>
    /// Blockout particle burst for picking something up: a few small shrinking cubes that fly outwards, tinted
    /// with the item's color. Built in code from the item's own material, so it needs no assets and works for
    /// pickups spawned at runtime. The burst object destroys itself when done. Swap it for a real VFX prefab later.
    /// </summary>
    public static class PickupBurst
    {
        private const int Count = 16;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static MaterialPropertyBlock _block;
        private static Mesh _cube;

        public static void Play(Vector3 position, Color color, Material material)
        {
            if (material == null) return; // Without a material the particles render magenta.

            var go = new GameObject("PickupBurst");
            go.transform.position = position;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // AddComponent auto-plays with defaults.

            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.gravityModifier = 0.6f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            if (_cube == null) _cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (_block == null) _block = new MaterialPropertyBlock();
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Mesh;
            rend.mesh = _cube;
            rend.sharedMaterial = material;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color); // HDRP / URP Lit
            _block.SetColor(ColorId, color);     // Built-in / Unlit
            rend.SetPropertyBlock(_block);

            ps.Play();
        }
    }
}
