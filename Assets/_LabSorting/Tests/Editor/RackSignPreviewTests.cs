using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public class RackSignPreviewTests
{
    const string ScenePath = "Assets/_LabSorting/Prototype/Scenes/RackSign_Preview.unity";
    const string Output = "Logs/RackSignPreview";
    const string Prior = "RackSignPreviewTests.PreviousStartScene";

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureMatchingSigns()
    {
        Directory.CreateDirectory(Output);
        SessionState.SetString(Prior, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Assert.That(EditorSceneManager.playModeStartScene, Is.Not.Null);
        yield return new EnterPlayMode();
        var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        gameView.Focus();
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("LabSorting.Prototype.RackSignPreview")).First(t => t != null);
        var preview = (MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(type);
        Assert.AreEqual(ScenePath, preview.gameObject.scene.path);
        float timeout = Time.realtimeSinceStartup + 75;
        while (!(bool)type.GetProperty("Ready").GetValue(preview) && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.IsTrue((bool)type.GetProperty("Ready").GetValue(preview), "Both populated racks and the held items must be ready");
        yield return CaptureViews(type.GetProperty("Review").GetValue(preview),Output);
        yield return new ExitPlayMode();
    }

    public static IEnumerator CaptureViews(object review,string output)
    {
        Directory.CreateDirectory(output);
        var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        gameView.Focus();
        float timeout;
        foreach (bool low in new[] {false,true})
        foreach (bool far in new[] {true,false})
        {
            review.GetType().GetMethod("SetView").Invoke(review,new object[]{low,far});
            yield return new WaitForSecondsRealtime(.7f);
            timeout = Time.realtimeSinceStartup + 7;
            while (!(bool)review.GetType().GetMethod("CorrectBorder").Invoke(review,new object[]{low}) && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.IsTrue((bool)review.GetType().GetMethod("CorrectBorder").Invoke(review,new object[]{low}), "Only the matching rack should have a green edge");
            gameView.Repaint();
            yield return null;
            string path = output + "/" + (low ? "low" : "open") + "-" + (far ? "far" : "near") + ".png";
            Capture(gameView,path);
        }
    }

    static void Capture(EditorWindow gameView,string path)
    {
        var field = gameView.GetType().GetField("m_RenderTexture",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var frame = (RenderTexture)field.GetValue(gameView);
        Assert.IsTrue(frame && frame.IsCreated(),"Expected the running Game View");
        var copy = RenderTexture.GetTemporary(frame.width,frame.height,0,RenderTextureFormat.ARGB32);
        var tex = new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            bool flip = SystemInfo.graphicsUVStartsAtTop;
            Graphics.Blit(frame,copy,flip ? new Vector2(1,-1) : Vector2.one,flip ? Vector2.up : Vector2.zero);
            RenderTexture.active = copy;
            tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
            File.WriteAllBytes(path,tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(copy);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    [UnityTearDown]
    public IEnumerator RestoreEditor()
    {
        if (EditorApplication.isPlaying) yield return new ExitPlayMode();
        var prior = SessionState.GetString(Prior,"");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(prior) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(prior);
        SessionState.EraseString(Prior);
    }
}
