using System.Collections.Generic;
using UnityEngine;

public class MeshBuilder
{
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();

    public bool IsEmpty { get { return verts.Count == 0; } }

    public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float uvScale)
    {
        int i = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
        Vector3 normal = Vector3.Cross(p1 - p0, p3 - p0).normalized;
        normals.Add(normal); normals.Add(normal); normals.Add(normal); normals.Add(normal);

        float w = Vector3.Distance(p0, p1) * uvScale;
        float h = Vector3.Distance(p0, p3) * uvScale;
        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(w, 0f));
        uvs.Add(new Vector2(w, h));
        uvs.Add(new Vector2(0f, h));

        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
    }

    public void Box(Vector3 center, Vector3 size, float uvScale = 0.5f)
    {
        Vector3 h = size * 0.5f;
        Vector3 c000 = center + new Vector3(-h.x, -h.y, -h.z);
        Vector3 c100 = center + new Vector3(h.x, -h.y, -h.z);
        Vector3 c110 = center + new Vector3(h.x, h.y, -h.z);
        Vector3 c010 = center + new Vector3(-h.x, h.y, -h.z);
        Vector3 c001 = center + new Vector3(-h.x, -h.y, h.z);
        Vector3 c101 = center + new Vector3(h.x, -h.y, h.z);
        Vector3 c111 = center + new Vector3(h.x, h.y, h.z);
        Vector3 c011 = center + new Vector3(-h.x, h.y, h.z);

        Quad(c001, c101, c111, c011, uvScale); // +Z
        Quad(c100, c000, c010, c110, uvScale); // -Z
        Quad(c000, c001, c011, c010, uvScale); // -X
        Quad(c100, c110, c111, c101, uvScale); // +X
        Quad(c010, c011, c111, c110, uvScale); // +Y
        Quad(c000, c100, c101, c001, uvScale); // -Y
    }

    public Mesh Build(string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    public GameObject BuildObject(string name, Material material, Transform parent, bool collider = true)
    {
        if (IsEmpty) return null;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = Build(name);
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
        if (collider)
        {
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = filter.sharedMesh;
        }
        return go;
    }
}
