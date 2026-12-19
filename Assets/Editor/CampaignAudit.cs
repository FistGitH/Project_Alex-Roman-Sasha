using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Read-only validation. Preview scenes have their own hierarchy and never replace the edited scene.
public static class CampaignAudit
{
    [MenuItem("Tools/Campaign/Audit scenes and imported assets")]
    public static void Scan()
    {
        var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)).OrderBy(p=>p).ToArray();
        using var output = new StreamWriter("Library/CampaignAudit.tsv");
        foreach (var path in paths)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            output.WriteLine($"Asset\t{path}\t{AssetDatabase.GetMainAssetTypeAtPath(path)}");
            if (ext == ".unity")
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try { foreach (var root in scene.GetRootGameObjects()) Inspect(output, path, root); }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            else if (ext == ".prefab" || ext == ".fbx" || ext == ".obj")
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model) Inspect(output, path, model);
                else output.WriteLine("Missing model\t" + path);
                foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                    output.WriteLine($"Clip\t{path}\t{clip.name}\t{clip.length:F2}");
            }
            else if (ext == ".mat")
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (Invalid(mat)) output.WriteLine("Shader issue\t" + path);
                else
                {
                    output.WriteLine($"Material\t{path}\t{mat.shader.name}");
                    var textures = new SerializedObject(mat).FindProperty("m_SavedProperties.m_TexEnvs");
                    for(int i=0; textures != null && i<textures.arraySize; i++)
                    {
                        var slot = textures.GetArrayElementAtIndex(i);
                        var map = slot.FindPropertyRelative("second.m_Texture");
                        if(map != null && !map.objectReferenceValue && map.objectReferenceInstanceIDValue != 0)
                            output.WriteLine($"Missing texture\t{path}\t{slot.FindPropertyRelative("first").stringValue}");
                    }
                }
            }
            else if (AssetImporter.GetAtPath(path) is TextureImporter tex)
                output.WriteLine($"Texture\t{path}\t{tex.maxTextureSize}\t{tex.textureType}\t{tex.mipmapEnabled}\t{tex.sRGBTexture}");
            else if (AssetImporter.GetAtPath(path) is AudioImporter audio)
                output.WriteLine($"Audio\t{path}\t{audio.defaultSampleSettings.loadType}\t{audio.forceToMono}");
        }
        Debug.Log($"Campaign audit completed. {paths.Length} files in Library/CampaignAudit.tsv");
    }

    static bool Invalid(Material m) => !m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("ErrorShader");

    static void Inspect(StreamWriter log, string path, GameObject root)
    {
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            var obj = t.gameObject;
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj) != 0)
                log.WriteLine($"Missing script\t{path}\t{obj.name}");
            foreach(var script in obj.GetComponents<MonoBehaviour>())
            {
                if (!script) continue;
                var field = new SerializedObject(script).GetIterator();
                while(field.NextVisible(true))
                    if(field.propertyType == SerializedPropertyType.ObjectReference &&
                        !field.objectReferenceValue && field.objectReferenceInstanceIDValue != 0)
                        log.WriteLine($"Missing reference\t{path}\t{obj.name}\t{field.propertyPath}");
            }
            if (t.TryGetComponent(out Renderer r))
            {
                if (r.sharedMaterials.Any(Invalid))
                    log.WriteLine($"Renderer issue\t{path}\t{obj.name}\t{r.GetType().Name}");
                if(r is MeshRenderer || r is SkinnedMeshRenderer)
                    log.WriteLine($"Mesh\t{path}\t{t.name}\t{r.bounds}\t{string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))}");
            }
            if(t.TryGetComponent(out Light l))
                log.WriteLine($"Light\t{path}\t{t.name}\t{l.type}\t{l.shadows}\t{l.intensity}\t{t.position}");
            if(t.TryGetComponent(out MeshCollider c) && !c.convex && c.attachedRigidbody && !c.attachedRigidbody.isKinematic)
                log.WriteLine($"Dynamic concave\t{path}\t{t.name}");
        }
    }
}
