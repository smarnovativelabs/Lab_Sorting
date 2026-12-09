#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using LabSorting.Sorting;

namespace LabSorting.Prototype
{
    // Measure the actual gameplay sign before, during and after occlusion by an opaque wall.
    public static class RackLabelDepthChecks
    {
        static void Check(bool ok,string text){Debug.Log("LABELDEPTH "+(ok?"PASS ":"FAIL ")+text);if(!ok)throw new Exception("LABELDEPTH: "+text);}
        // White pixels in the middle of the frame: the label text is white on a black background.
        static int WhitePixels(Camera cam,RenderTexture rt,Texture2D tex)
        {
            cam.targetTexture=rt;cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=previous;cam.targetTexture=null;
            int count=0;
            for(int y=rt.height*3/8;y<rt.height*5/8;y++)for(int x=rt.width*3/8;x<rt.width*5/8;x++){var c=tex.GetPixel(x,y);if(c.r>.85f&&c.g>.85f&&c.b>.85f)count++;}
            return count;
        }
        public static IEnumerator Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Label depth checks require Play Mode");
            var s=UnityEngine.Object.FindFirstObjectByType<SortingSession>();while(!s.Initialized)yield return null;
            var sign=s.racks.First(r=>r.name=="Rack 6").GetComponentInChildren<RackSignFace>();
            Check(sign,"Main gameplay sign exists");
            // Isolate this sign and the wall so unrelated white rack and item pixels cannot mask a failure.
            var parts=sign.GetComponentsInChildren<Transform>(true);
            var originalLayers=parts.Select(part=>part.gameObject.layer).ToArray();
            const int testLayer=30;
            foreach(var part in parts)part.gameObject.layer=testLayer;
            var go=new GameObject("Label depth camera");var cam=go.AddComponent<Camera>();cam.CopyFrom(s.player.view);
            cam.fieldOfView=35;cam.nearClipPlane=.05f;cam.cullingMask=1<<testLayer;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.allowMSAA=false;
            var rt=new RenderTexture(256,256,24);var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            var blackShader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");
            var blackMaterial=new Material(blackShader);blackMaterial.color=Color.black;if(blackMaterial.HasProperty("_BaseColor"))blackMaterial.SetColor("_BaseColor",Color.black);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Label depth wall";wall.layer=testLayer;wall.GetComponent<MeshRenderer>().sharedMaterial=blackMaterial;
            UnityEngine.Object.Destroy(wall.GetComponent<Collider>());wall.SetActive(false);
            try
            {
                cam.transform.position=sign.transform.position-sign.transform.forward*1.1f;
                cam.transform.LookAt(sign.transform.position);
                yield return null;
                int baseline=WhitePixels(cam,rt,tex);
                Check(baseline>=20,"Gameplay sign text visible without a wall ("+baseline+" white pixels)");
                wall.transform.position=Vector3.Lerp(cam.transform.position,sign.transform.position,.5f);
                wall.transform.rotation=cam.transform.rotation;
                wall.transform.localScale=new Vector3(6,6,.05f);
                wall.SetActive(true);
                yield return null;
                int hidden=WhitePixels(cam,rt,tex);
                Check(hidden==0,"Gameplay sign is hidden behind the wall ("+hidden+" white pixels)");
                wall.SetActive(false);yield return null;
                int visible=WhitePixels(cam,rt,tex);
                Check(visible>=baseline*.8f,"Label is visible again once the wall is gone ("+visible+" of "+baseline+")");
            }
            finally
            {
                for(int i=0;i<parts.Length;i++)parts[i].gameObject.layer=originalLayers[i];
                UnityEngine.Object.Destroy(go);UnityEngine.Object.Destroy(wall);UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(blackMaterial);
            }
        }
    }
}
#endif
