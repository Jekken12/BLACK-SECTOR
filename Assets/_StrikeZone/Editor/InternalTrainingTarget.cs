using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace StrikeZone.Editor
{
    internal static class InternalTrainingTarget
    {
        internal static GameObject Build(string folder)
        {
            var path = folder + "/TrainingTarget.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var target = new GameObject("Blanco de acero");
                SceneManager.MoveGameObjectToScene(target, stage);
                var filter = target.AddComponent<MeshFilter>();
                var renderer = target.AddComponent<MeshRenderer>();
                var plate = target.AddComponent<BoxCollider>();
                plate.center = new Vector3(0,.79f,0);
                plate.size = new Vector3(.61f,.86f,.075f);
                filter.sharedMesh = LoadOrCreate(folder + "/TargetPlate.asset", CreatePlate);
                renderer.sharedMaterials = new[] {
                    LoadOrCreate(folder + "/TargetPaint.mat", CreatePaint),
                    LoadOrCreate(folder + "/TargetFrame.mat", () => ArenaLayout.MaterialFor(new Color(.18f,.21f,.25f), .7f))
                };
                return PrefabUtility.SaveAsPrefabAsset(target, path);
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }

            Material CreatePaint()
            {
                var texture = LoadOrCreate(folder + "/TargetFace.asset", () =>
                {
                    const int size = 256;
                    var face = new Texture2D(size,size,TextureFormat.RGBA32,true);
                    var pixels = new Color[size * size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var point = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                        float radius = point.magnitude;
                        var color = new Color(.11f,.16f,.19f);
                        if (radius < .28f) color = new Color(.23f,.3f,.34f);
                        if (Mathf.Abs(radius - .28f) < .008f || Mathf.Abs(radius - .17f) < .008f)
                            color = new Color(.85f,.87f,.8f);
                        if (radius < .085f) color = new Color(.95f,.41f,.12f);
                        if (Mathf.Abs(point.y + .38f) < .026f) color = (x / 14 + y / 14) % 2 == 0
                            ? new Color(.95f,.41f,.12f) : new Color(.04f,.04f,.04f);
                        pixels[y * size + x] = color;
                    }
                    face.SetPixels(pixels);
                    face.Apply(true);
                    return face;
                });
                var material = ArenaLayout.MaterialFor(Color.white,.4f);
                material.SetTexture("_BaseMap",texture);
                return material;
            }
        }

        static T LoadOrCreate<T>(string path, Func<T> create) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Mesh CreatePlate()
        {
            var outline = new[] {
                new Vector2(-.31f,.37f), new Vector2(-.31f,.96f), new Vector2(-.225f,1.05f),
                new Vector2(-.14f,1.05f), new Vector2(-.14f,1.22f), new Vector2(.14f,1.22f),
                new Vector2(.14f,1.05f), new Vector2(.225f,1.05f), new Vector2(.31f,.96f), new Vector2(.31f,.37f)
            };
            var points = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var front = new System.Collections.Generic.List<int>();
            var frame = new System.Collections.Generic.List<int>();
            for (int face = 0; face < 2; face++)
            {
                float depth = face == 0 ? .035f : -.035f;
                int center = points.Count;
                Add(new Vector3(0,.8f,depth));
                foreach (var point in outline) Add(new Vector3(point.x,point.y,depth));
                for (int i = 0; i < outline.Length; i++)
                {
                    int next = (i + 1) % outline.Length;
                    front.Add(center);
                    front.Add(center + 1 + (face == 0 ? next : i));
                    front.Add(center + 1 + (face == 0 ? i : next));
                    if (face != 0) continue;
                    int side = points.Count;
                    Add(new Vector3(outline[i].x,outline[i].y,-depth));
                    Add(new Vector3(outline[next].x,outline[next].y,-depth));
                    Add(new Vector3(outline[next].x,outline[next].y,depth));
                    Add(new Vector3(outline[i].x,outline[i].y,depth));
                    frame.AddRange(new[] { side,side+1,side+2,side,side+2,side+3 });
                }
            }
            int start = points.Count;
            Add(new Vector3(-.037f,0,0)); Add(new Vector3(.037f,0,0));
            Add(new Vector3(.037f,.39f,0)); Add(new Vector3(-.037f,.39f,0));
            frame.AddRange(new[] { start,start+1,start+2,start,start+2,start+3,start+2,start+1,start,start+3,start+2,start });
            var mesh = new Mesh { name = "Placa con silueta", subMeshCount = 2 };
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(front,0);
            mesh.SetTriangles(frame,1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            void Add(Vector3 point)
            {
                points.Add(point);
                uv.Add(new Vector2(.5f + point.x / .67f, (point.y - .35f) / .9f));
            }
        }
    }
}
