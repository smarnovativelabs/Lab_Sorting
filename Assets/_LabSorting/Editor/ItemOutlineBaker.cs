#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IAmJanitor.Rendering.Highlighting;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace LabSorting.EditorTools
{
    public static class ItemOutlineBaker
    {
        const string Root="Assets/_LabSorting/Designer/Meshes";
        const string Folder=Root+"/Outlines";
        [MenuItem("Lab Sorting/Build Smooth Item Outlines")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            var entries=new List<PreparedOutlineMeshes.Entry>();
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                if(path.StartsWith(Folder+"/")||path.StartsWith(Root+"/Lod/"))continue;
                var source=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!source)continue;
                // Editor API can read GPU-only source assets; Read/Write stays disabled in builds.
                using var data=MeshUtility.AcquireReadOnlyMeshData(source);
                var input=data[0];
                using var vertices=new NativeArray<Vector3>(input.vertexCount,Allocator.Temp);
                using var normals=new NativeArray<Vector3>(input.vertexCount,Allocator.Temp);
                input.GetVertices(vertices);input.GetNormals(normals);
                var sums=new Dictionary<Vector3Int,Vector3>();
                float step=Mathf.Max(0.000001f,source.bounds.size.magnitude*.00001f);
                Vector3Int Key(Vector3 v)=>new Vector3Int(Mathf.RoundToInt(v.x/step),Mathf.RoundToInt(v.y/step),Mathf.RoundToInt(v.z/step));
                for(int i=0;i<vertices.Length;i++){var key=Key(vertices[i]);sums.TryGetValue(key,out var sum);sums[key]=sum+normals[i];}
                var smooth=new Vector3[vertices.Length];
                for(int i=0;i<smooth.Length;i++){var n=sums[Key(vertices[i])];smooth[i]=n.sqrMagnitude>1e-10f?n.normalized:normals[i];}
                var indices=new List<int>();
                for(int sub=0;sub<input.subMeshCount;sub++)
                {
                    if(input.GetSubMesh(sub).topology!=MeshTopology.Triangles)throw new System.Exception("Non-triangle item mesh: "+path);
                    using var buffer=new NativeArray<int>(input.GetSubMesh(sub).indexCount,Allocator.Temp);
                    input.GetIndices(buffer,sub);indices.AddRange(buffer.ToArray());
                }
                var mesh=new Mesh{name=source.name+"-outline",indexFormat=source.indexFormat};
                mesh.vertices=vertices.ToArray();mesh.normals=smooth;mesh.SetTriangles(indices,0);mesh.bounds=source.bounds;
                string output=Folder+"/"+source.name+"-"+guid.Substring(0,8)+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(output);
                if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
                else AssetDatabase.CreateAsset(mesh,output);
                var serialized=new SerializedObject(mesh);serialized.FindProperty("m_IsReadable").boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();
                entries.Add(new PreparedOutlineMeshes.Entry{source=source,outline=mesh});
            }
            const string Map="Assets/Resources/PreparedOutlineMeshes.asset";
            var map=AssetDatabase.LoadAssetAtPath<PreparedOutlineMeshes>(Map);
            if(!map){map=ScriptableObject.CreateInstance<PreparedOutlineMeshes>();AssetDatabase.CreateAsset(map,Map);}
            map.entries=entries.OrderBy(e=>e.source.name).ToArray();EditorUtility.SetDirty(map);AssetDatabase.SaveAssets();
            Debug.Log("Prepared smooth item outlines: "+entries.Count);
        }
    }
}
#endif
