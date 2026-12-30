// Screw Club - particle effects in the 3D world: metal sparks, wood dust, glow (camera-facing sprites).

using UnityEngine;

namespace ScrewClub.Game
{
    public static class Fx
    {
        private static ParticleSystem _sparks, _dust, _glow;

        public static void Init(Transform parent)
        {
            if (_sparks != null) return;
            _sparks = MakeSystem(parent, "FxSparks", "fx_spark", 1.6f, 0.35f, false);
            _dust = MakeSystem(parent, "FxDust", "fx_dust", -0.05f, 0.7f, true);
            _glow = MakeSystem(parent, "FxGlow", "fx_glow", 0f, 0.35f, false);
        }

        /// <summary>A particle system that only emits when told to (Emit). 'grow': puffs get bigger as they fade.</summary>
        public static ParticleSystem MakeSystem(Transform parent, string name, string sprite, float gravity, float life, bool grow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; // keeps running; nothing is emitted automatically (emission is off), only by Emit()
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = life;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grow ? AnimationCurve.Linear(0, 0.6f, 1, 1.8f) : AnimationCurve.Linear(0, 1f, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = GameAssets.ParticleMaterial(sprite);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        private static void Emit(ParticleSystem ps, Vector3 pos, int count, float speedMin, float speedMax, float sizeMin, float sizeMax, Color a, Color b, float life)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2);
                float sp = Random.Range(speedMin, speedMax);
                ep.position = pos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * 0.05f;
                ep.velocity = new Vector3(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp + sp * 0.4f, -sp * 0.5f);
                ep.startSize = Random.Range(sizeMin, sizeMax);
                ep.startColor = Color.Lerp(a, b, Random.value);
                ep.startLifetime = life * Random.Range(0.7f, 1.2f);
                ep.rotation = Random.Range(0f, 360f);
                ps.Emit(ep, 1);
            }
        }

        /// <summary>Little metal sparks where a screw turns.</summary>
        public static void Sparks(Vector3 pos, int count)
        {
            Emit(_sparks, pos, count, 1.5f, 3.8f, 0.08f, 0.16f, new Color(1f, 0.97f, 0.8f), new Color(1f, 0.78f, 0.35f), 0.32f);
        }

        /// <summary>Wood dust puff (plank lands, plank bumps into something).</summary>
        public static void Dust(Vector3 pos, int count, float spread)
        {
            if (_dust == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = pos + new Vector3(Random.Range(-spread, spread), Random.Range(-0.1f, 0.2f), 0);
                ep.velocity = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.3f, 1.4f), Random.Range(-0.6f, 0f));
                ep.startSize = Random.Range(0.35f, 0.7f);
                ep.startColor = Color.Lerp(new Color(0.93f, 0.82f, 0.64f, 0.75f), new Color(0.8f, 0.66f, 0.48f, 0.6f), Random.value);
                ep.startLifetime = Random.Range(0.5f, 0.9f);
                ep.rotation = Random.Range(0f, 360f);
                _dust.Emit(ep, 1);
            }
        }

        public static void Glow(Vector3 pos, float size, Color c)
        {
            if (_glow == null) return;
            var ep = new ParticleSystem.EmitParams();
            ep.position = pos;
            ep.velocity = Vector3.zero;
            ep.startSize = size;
            ep.startColor = c;
            ep.startLifetime = 0.35f;
            _glow.Emit(ep, 1);
        }
    }
}
