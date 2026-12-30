// Stand-ins for the Unity 3D, lighting and physics API used by the 3D views (compile check only).
using System;

namespace UnityEngine
{
    public enum MaterialGlobalIlluminationFlags { None, RealtimeEmissive, BakedEmissive }

    public sealed class Mesh : Object
    {
        public UnityEngine.Rendering.IndexFormat indexFormat { get; set; }
        public Vector3[] vertices { get; set; }
        public Vector3[] normals { get; set; }
        public Vector2[] uv { get; set; }
        public int[] triangles { get; set; }
        public Bounds bounds { get { return new Bounds(); } }
        public void RecalculateBounds() { }
    }

    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }

    public sealed class MaterialPropertyBlock
    {
        public void SetColor(int n, Color c) { }
        public void SetColor(string n, Color c) { }
    }

    public sealed class MeshRenderer : Renderer
    {
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public void SetPropertyBlock(MaterialPropertyBlock b) { }
        public void GetPropertyBlock(MaterialPropertyBlock b) { }
    }

    public enum LightType { Directional, Point, Spot }
    public enum LightShadows { None, Hard, Soft }

    public sealed class Light : Behaviour
    {
        public LightType type { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
        public float shadowBias { get; set; }
        public float shadowNormalBias { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
    }

    public enum CubemapFace { PositiveX, NegativeX, PositiveY, NegativeY, PositiveZ, NegativeZ }

    public sealed class Cubemap : Texture
    {
        public Cubemap(int size, TextureFormat f, bool mips) { }
        public void SetPixels(Color[] c, CubemapFace f) { }
        public void Apply(bool mips, bool readOnly) { }
    }

    public static class RenderSettings
    {
        public static Light sun { get; set; }
        public static UnityEngine.Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static UnityEngine.Rendering.SphericalHarmonicsL2 ambientProbe { get; set; }
        public static float ambientIntensity { get; set; }
        public static UnityEngine.Rendering.DefaultReflectionMode defaultReflectionMode { get; set; }
        public static Texture customReflectionTexture { get; set; }
        public static float reflectionIntensity { get; set; }
    }

    public static class SystemInfo
    {
        public static int systemMemorySize { get { return 0; } }
        public static int processorCount { get { return 0; } }
    }

    public struct Ray
    {
        public Vector3 origin { get { return new Vector3(); } }
        public Vector3 direction { get { return new Vector3(); } }
    }

    public class Collider : Component { }
    public sealed class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
    }

    public struct RaycastHit { public Collider collider { get { return null; } } }

    public static class Physics
    {
        public static Vector3 gravity { get; set; }
        public static bool Raycast(Ray r, out RaycastHit hit, float distance) { hit = new RaycastHit(); return false; }
    }

    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
    public enum CollisionDetectionMode { Discrete, Continuous }

    public sealed class Rigidbody : Component
    {
        public float mass { get; set; }
        public float linearDamping { get; set; }
        public float angularDamping { get; set; }
        public RigidbodyInterpolation interpolation { get; set; }
        public CollisionDetectionMode collisionDetectionMode { get; set; }
        public Vector3 linearVelocity { get; set; }
        public Vector3 angularVelocity { get; set; }
        public Vector3 worldCenterOfMass { get { return new Vector3(); } }
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum AmbientMode { Skybox, Trilight, Flat }
    public enum DefaultReflectionMode { Skybox, Custom }

    public struct SphericalHarmonicsL2
    {
        public void AddAmbientLight(Color c) { }
        public void AddDirectionalLight(Vector3 d, Color c, float intensity) { }
    }
}
