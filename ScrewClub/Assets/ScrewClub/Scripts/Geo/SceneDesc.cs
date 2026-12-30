// Screw Club - a scene described as a tree of parts (mesh + material + position), in plain C#.
// Unity turns each Part into a GameObject (HomeWorld.cs); the preview tool draws the same list.

using System.Collections.Generic;

namespace ScrewClub.Geo
{
    /// <summary>How a surface looks. Unity makes one shared material per Key.</summary>
    public sealed class MatDesc
    {
        public string Key;
        public Col Color = Col.White;
        public float Smooth = 0.4f;
        public float Metal;
        public string Texture;          // Resources/Textures/<name>.png, or null
        public Col Emission = new Col(0, 0, 0, 1);
        public bool Unlit;

        public static readonly Dictionary<string, MatDesc> All = new Dictionary<string, MatDesc>();

        public static MatDesc Get(string key, Col color, float smooth)
        {
            return Get(key, color, smooth, 0, null);
        }

        public static MatDesc Get(string key, Col color, float smooth, float metal, string texture)
        {
            MatDesc m;
            if (All.TryGetValue(key, out m)) return m;
            m = new MatDesc { Key = key, Color = color, Smooth = smooth, Metal = metal, Texture = texture };
            All[key] = m;
            return m;
        }

        public static MatDesc Glow(string key, Col color, Col emission)
        {
            MatDesc m;
            if (All.TryGetValue(key, out m)) return m;
            m = new MatDesc { Key = key, Color = color, Smooth = 0.6f, Emission = emission };
            All[key] = m;
            return m;
        }
    }

    public sealed class Part
    {
        public string Name;
        public string MeshKey;           // parts with the same key share one mesh
        public MeshData Mesh;            // null = empty pivot
        public MatDesc Material;
        public V3 Pos;
        public V3 Euler;
        public V3 Scale = V3.One;
        public Part Parent;
        public string Tag;               // "tree", "door", "chimney", "beaver", "window", "upgrade:2" ...
        public bool Tappable;            // gets a collider for taps
        public bool CastShadow = true;

        public Mat Local { get { return Mat.TRS(Pos, Euler, Scale); } }

        public Mat World
        {
            get { return Parent == null ? Local : Parent.World * Local; }
        }
    }

    public sealed class SceneDesc
    {
        public readonly List<Part> Parts = new List<Part>();
        private readonly Dictionary<string, MeshData> _meshes = new Dictionary<string, MeshData>();

        public Part Pivot(string name, Part parent, V3 pos, V3 euler)
        {
            var p = new Part { Name = name, Parent = parent, Pos = pos, Euler = euler };
            Parts.Add(p);
            return p;
        }

        /// <summary>Adds a part; 'make' is only called the first time a mesh key is used.</summary>
        public Part Add(string name, Part parent, string meshKey, System.Func<MeshData> make, MatDesc mat, V3 pos, V3 euler, V3 scale)
        {
            MeshData m;
            if (!_meshes.TryGetValue(meshKey, out m)) { m = make(); _meshes[meshKey] = m; }
            var p = new Part { Name = name, Parent = parent, MeshKey = meshKey, Mesh = m, Material = mat, Pos = pos, Euler = euler, Scale = scale };
            Parts.Add(p);
            return p;
        }

        public Part Find(string name)
        {
            foreach (Part p in Parts) if (p.Name == name) return p;
            return null;
        }

        public int TriangleCount
        {
            get
            {
                int n = 0;
                foreach (Part p in Parts) if (p.Mesh != null) n += p.Mesh.TriangleCount;
                return n;
            }
        }
    }

    public static class UV
    {
        /// <summary>Replaces texture coordinates with a flat projection: u along 'au', v along 'av', 0..1 over the given size.</summary>
        public static void Planar(MeshData m, V3 au, V3 av, float u0, float v0, float uSize, float vSize)
        {
            for (int i = 0; i < m.P.Count; i++)
            {
                V3 p = m.P[i];
                m.UV[i] = new V2((V3.Dot(p, au) - u0) / uSize, (V3.Dot(p, av) - v0) / vSize);
            }
        }
    }
}
