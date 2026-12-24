using System.Collections.Generic;
using GodotArray = Godot.Collections.Array;

namespace DuchyOfThorns;

/// <summary>
/// Merges the parts of a <see cref="CharacterLook"/> into one mesh, weapons included, so a character is
/// drawn in one go however much it wears. The colours of the skin and hair are filled in here; only
/// the team colour is left to the shader. Merged meshes are kept; there is one for every troop in the pools at most, each about 100 KB.
/// Vertex alpha tells what a colour is for, as described in ArtSource/build_characters.py.
/// </summary>
public sealed class CharacterMeshes
{
    private const string FaceName = "Face";
    private const string RightGrip = "Grip.R";
    private const string LeftGrip = "Grip.L";
    private const string BowString = "String";
    private const int BonesPerVertex = 4;
    /// <summary>The head keeps its size when the body is broader or slimmer, from this height in metres.</summary>
    private const float NeckHeight = 1.48f;

    private const float HairAlpha = 0.5f;
    private const float SkinAlpha = 0.25f;
    private const float StringAlpha = 0.75f;
    private const float MetalAlpha = 0.9f;

    private sealed record Part(Vector3[] Vertices, Vector3[] Normals, Color[] Colors, int[] Bones, float[] Weights, int[] Indices);

    private readonly Dictionary<string, Part> parts = [];
    private readonly Dictionary<CharacterLook, ArrayMesh> meshes = [];
    private readonly Skin skin;

    /// <param name="skin">The skin all parts share.</param>
    /// <param name="scenes">The scenes with the parts. They are only read while the constructor runs.</param>
    public CharacterMeshes(Skin skin, params PackedScene[] scenes)
    {
        this.skin = skin;
        foreach (PackedScene scene in scenes)
        {
            Node root = scene.Instantiate();
            foreach (MeshInstance3D source in root.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>())
            {
                parts[source.Name] = Read(source.Mesh);
            }
            root.Free();
        }
    }

    /// <summary>True when <see cref="Get"/> costs nothing.</summary>
    public bool IsMade(CharacterLook look) => meshes.ContainsKey(look);

    public ArrayMesh Get(CharacterLook look)
    {
        if (!meshes.TryGetValue(look, out ArrayMesh? mesh))
        {
            mesh = Merge(look);
            meshes.Add(look, mesh);
        }
        return mesh;
    }

    /// <summary>For an outfit that nobody will wear again. If somebody still does, it is made once more when they are drawn anew.</summary>
    public void Forget(CharacterLook look) => meshes.Remove(look);

    private static Part Read(Mesh mesh)
    {
        GodotArray arrays = mesh.SurfaceGetArrays(0);
        return new Part(
            arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(),
            arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(),
            arrays[(int)Mesh.ArrayType.Color].AsColorArray(),
            arrays[(int)Mesh.ArrayType.Bones].AsInt32Array(),
            arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array(),
            arrays[(int)Mesh.ArrayType.Index].AsInt32Array());
    }

    private ArrayMesh Merge(CharacterLook look)
    {
        (string Name, string? Grip)[] wanted =
        [
            (FaceName, null), (look.Head.Length > 0 ? look.Head : look.Hair, null), (look.Beard, null), (look.Shoulders, null), (look.Chest, null), (look.Coat, null),
            (look.Gloves, null), (look.Legs, null), (look.Boots, null), (look.RightHand, RightGrip), (look.LeftHand, LeftGrip),
        ];
        List<(Part Part, string? Grip)> worn = [];
        foreach ((string name, string? grip) in wanted)
        {
            if (parts.TryGetValue(name, out Part? part))
            {
                worn.Add((part, grip));
            }
            else if (name.Length > 0)
            {
                GD.PushError($"There is no character part or weapon called {name}.");
            }
        }

        // Plain arrays of the right size: this can run in the middle of a battle, so it has to be quick.
        int vertexCount = worn.Sum(entry => entry.Part.Vertices.Length);
        Vector3[] vertices = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        Color[] colors = new Color[vertexCount];
        int[] bones = new int[vertexCount * BonesPerVertex];
        float[] weights = new float[vertexCount * BonesPerVertex];
        int[] indices = new int[worn.Sum(entry => entry.Part.Indices.Length)];
        int first = 0;
        int firstIndex = 0;
        foreach ((Part part, string? grip) in worn)
        {
            for (int i = 0; i < part.Indices.Length; i++)
            {
                indices[firstIndex + i] = part.Indices[i] + first;
            }
            for (int i = 0; i < part.Colors.Length; i++)
            {
                colors[first + i] = Paint(part.Colors[i], look);
            }
            if (grip is null)
            {
                Vector3 build = new(look.Width, 1, look.Width);
                for (int i = 0; i < part.Vertices.Length; i++)
                {
                    vertices[first + i] = part.Vertices[i].Y > NeckHeight ? part.Vertices[i] : part.Vertices[i] * build;
                }
                part.Normals.CopyTo(normals, first);
                part.Bones.CopyTo(bones, first * BonesPerVertex);
                part.Weights.CopyTo(weights, first * BonesPerVertex);
            }
            else
            {
                // A held thing follows one bone, so it needs no bone attachment of its own.
                int bone = FindBind(grip);
                int stringBone = FindBind(BowString);
                Transform3D place = skin.GetBindPose(bone).AffineInverse();
                for (int i = 0; i < part.Vertices.Length; i++)
                {
                    vertices[first + i] = place * part.Vertices[i];
                    normals[first + i] = (place.Basis * part.Normals[i]).Normalized();
                    bones[(first + i) * BonesPerVertex] = IsAlpha(part.Colors[i], StringAlpha) ? stringBone : bone;
                    weights[(first + i) * BonesPerVertex] = 1;
                }
            }
            first += part.Vertices.Length;
            firstIndex += part.Indices.Length;
        }

        GodotArray arrays = [];
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Bones] = bones;
        arrays[(int)Mesh.ArrayType.Weights] = weights;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        ArrayMesh mesh = new();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>The final colour. Its alpha is 0 for cloth, which the shader gives the team colour, that of metal for what shines, and 1 for the rest.</summary>
    private static Color Paint(Color color, CharacterLook look)
    {
        if (IsAlpha(color, 0) || Mathf.Abs(color.A - MetalAlpha) < 0.05f)
        {
            return color;
        }
        Color tint = IsAlpha(color, HairAlpha) ? look.HairColor : IsAlpha(color, SkinAlpha) ? look.SkinColor : Colors.White;
        return new Color(color.R * tint.R, color.G * tint.G, color.B * tint.B);
    }

    private static bool IsAlpha(Color color, float alpha) => Mathf.Abs(color.A - alpha) < 0.1f;

    private int FindBind(string bone)
    {
        for (int i = 0; i < skin.GetBindCount(); i++)
        {
            if (skin.GetBindName(i) == bone)
            {
                return i;
            }
        }
        throw new InvalidOperationException($"The character skeleton has no bone called {bone}.");
    }
}
