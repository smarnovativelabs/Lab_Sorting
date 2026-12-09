using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine.SceneManagement;
using LabSorting.Sorting;
using LabSorting.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LabSorting.Editor
{
    public static class SlotShineCapture
    {
        const string Folder = "Logs/MainSlotShine";
        const int Rate = 24;
        static EditorWindow view;
        static FieldInfo textureField;
        static Texture2D image;
        static RenderTexture scaled;
        static void Check(bool ok, string message)
        {
            File.AppendAllText(Folder+"/checks.txt",(ok?"PASS ":"FAIL ")+message+"\n");
            if (!ok) throw new InvalidOperationException(message);
        }
        public static IEnumerator Run()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder+"/checks.txt","");
            float deadline = Time.realtimeSinceStartup+100;
            SortingSession session;
            do {
                yield return null;
                session=Object.FindFirstObjectByType<SortingSession>();
            } while ((!session || !session.StartupReady || session.player.blocked) && Time.realtimeSinceStartup<deadline);
            Check(session && session.StartupReady && !session.player.blocked,"Main gameplay ready");
            Check(session.gameObject.scene.path=="Assets/Scenes/Lab_Sorting.unity" && !SceneManager.GetSceneByName("RackArrow_Preview").isLoaded,"Main gameplay scene without preview bootstrap");
            Check(LabSorting.Player.LabDeviceQuality.Active==LabSorting.Player.LabQuality.Low,"Low graphics profile active");
            var spool=session.items.First(s=>s.definition.displayName=="Spool Bandage" && s.location==ItemLocation.Loose && !s.Moving);
            Check(session.TryPick(spool),"Pick a spool bandage through gameplay");
            spool.CompleteMotion();
            while(!LabRackRoutes.For(session).Ready && Time.realtimeSinceStartup<deadline) yield return null;
            var effect=session.GetComponent<SortingFeedback>();
            var ghost=session.GetComponent<RackPlacementPreview>();
            var guide=Object.FindFirstObjectByType<MatchingRackGuide>();
            var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            view=EditorWindow.GetWindow(type); view.Focus();
            textureField=type.GetField("m_RenderTexture",BindingFlags.Instance|BindingFlags.NonPublic);
            var previous=Time.captureDeltaTime;
            Time.captureFramerate=Rate;
            try
            {
                var open=session.racks.First(r=>r.name=="Rack 6");
                var low=session.racks.First(r=>r.name=="Rack 27");
                yield return AimShot(session,ghost,guide,open,"open");
                yield return AimShot(session,ghost,guide,low,"low");
                var definition=session.Active.definition;
                int capacity=low.CapacityFor(definition);
                while (low.Count < capacity-1)
                {
                    var item=session.Active;
                    Check(item && session.TryPlace(low),"Stage item "+(low.Count)+" of "+capacity);
                    item.CompleteMotion();
                    var next=session.items.FirstOrDefault(s=>s.definition==definition && s.location==ItemLocation.Loose && !s.Moving);
                    Check(next && session.TryPick(next),"Pick next matching item");
                    next.CompleteMotion();
                }
                Check(session.Active && session.TargetRack==low && low.Count==capacity-1,"Final item in hand at low rack");
                var final=session.Active;
                var pose=low.SlotPoseFor(final.definition,low.NextSlot(final.definition));
                // Keep the full rack in frame, with extra space for the final, lower shelf.
                session.player.look.SnapToDirection(Vector3.Lerp(low.transform.position+Vector3.up*.95f,pose.position,.27f)-session.player.view.transform.position);
                for (int i=0;i<10;i++) yield return null;
                int wave=effect.WaveCount, burst=effect.BurstCount;
                int peakDraws=0, participants=0;
                for (int i=0;i<68;i++)
                {
                    if(i==12) Check(session.TargetRack==low && session.TryPlace(session.TargetRack),"Place last item through gameplay");
                    view.Repaint(); yield return null;
                    peakDraws=Mathf.Max(peakDraws,effect.WaveDraws);
                    if(effect.Waving) participants=Mathf.Max(participants,low.contents.Count(s=>s && s.CompletionFloating));
                    Save("complete",i);
                }
                Check(low.IsFull && !final.Moving && !effect.Waving && effect.WaveCount==wave+1 && effect.BurstCount==burst+1,
                    "One localized gold burst and one completed item wave on "+low.Count+" items");
                Check(peakDraws>1 && (!SystemInfo.supportsInstancing || peakDraws==2),"Peak draw submissions for nine spools with the completion shine = "+peakDraws);
                Check(effect.WaveDraws==0,"Wave draw submissions return to zero");
                Check(participants==capacity,"All "+participants+" items joined the wave, including the previously hovered spool");
                Check(low.contents.All(s=>s && s.visual.enabled),"All rack item visuals restored");
            }
            finally
            {
                Time.captureDeltaTime=previous;
                if(image) Object.DestroyImmediate(image);
                if(scaled) RenderTexture.ReleaseTemporary(scaled);
                scaled=null; image=null;
            }
        }

        static IEnumerator AimShot(SortingSession session,RackPlacementPreview ghost,MatchingRackGuide guide,SortRack rack,string shot)
        {
            var tr=rack.transform;
            session.player.character.Motor.SetPosition(tr.position-tr.forward*2.28f+Vector3.up*.03f);
            session.player.look.SnapToDirection(-tr.forward);
            for(int i=0;i<10;i++) yield return null;
            int pulses=0;
            void CountPulse(SortRack observed)
            {
                File.AppendAllText(Folder+"/checks.txt",shot+" acquired "+observed.name+" at "+Time.time.ToString("F2")+"\n");
                if(observed==rack) pulses++;
            }
            ghost.Pulsed+=CountPulse;
            float peak=0;
            for(int i=0;i<43;i++)
            {
                if(i==0) session.player.look.SnapToDirection(tr.position+Vector3.up*1.35f-session.player.view.transform.position);
                view.Repaint(); yield return null;
                peak=Mathf.Max(peak,ghost.Strength);
                Save(shot,i);
            }
            ghost.Pulsed-=CountPulse;
            Check(session.TargetRack==rack && ghost.Visible && pulses==1 && peak>.8f && ghost.Strength==0,
                rack.name+" held aim, pulses="+pulses+", peak="+peak+", ending strength="+ghost.Strength+", target="+session.TargetRack);
            Check(guide.MarkerRack==rack && guide.MarkerVisible && guide.MarkerIsPin,rack.name+" guide pin visible");
        }

        static void Save(string shot,int index)
        {
            var frame=textureField.GetValue(view) as RenderTexture;
            if(!frame || !frame.IsCreated()) throw new InvalidOperationException("Game View texture unavailable");
            if(!scaled)
            {
                int width=Mathf.Min(frame.width,1280),height=Mathf.RoundToInt(width*(float)frame.height/frame.width/2)*2;
                scaled=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                image=new Texture2D(width,height,TextureFormat.RGB24,false);
            }
            var old=RenderTexture.active;
            try
            {
                bool flip=SystemInfo.graphicsUVStartsAtTop;
                Graphics.Blit(frame,scaled,flip?new Vector2(1,-1):Vector2.one,flip?Vector2.up:Vector2.zero);
                RenderTexture.active=scaled;
                image.ReadPixels(new Rect(0,0,scaled.width,scaled.height),0,0,false);
                File.WriteAllBytes(Path.Combine(Folder,shot+"-"+index.ToString("D3")+".jpg"),image.EncodeToJPG(94));
            }
            finally { RenderTexture.active=old; }
        }
    }
}
