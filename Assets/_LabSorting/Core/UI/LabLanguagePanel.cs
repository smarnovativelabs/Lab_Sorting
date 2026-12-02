using System;
using LabSorting.Services;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace LabSorting.UI
{
    public sealed class LabLanguagePanel : MonoBehaviour
    {
        public GameObject Root {get;private set;}
        public RectTransform Card {get;private set;}
        public Button CloseButton {get;private set;}
        public Button ApplyButton {get;private set;}
        public Button[] Options {get;private set;}
        public bool IsOpen=>Root&&Root.activeSelf;
        public bool IsStartupFlow {get;private set;}
        bool applying;
        SettingsTutorialPanel settings;Font font;int pending;int revision=-1;Text heading,hint,applyText;
        static readonly Color Navy=new Color(.025f,.07f,.22f), Gold=new Color(1,.77f,.2f);
        public static void Install(SettingsTutorialPanel settings)
        {
            if(settings.GetComponent<LabLanguagePanel>())return;
            settings.gameObject.AddComponent<LabLanguagePanel>().Build(settings);
        }
        void Build(SettingsTutorialPanel owner)
        {
            settings=owner;font=owner.sensitivityLabel.font;
            var how=owner.settingsContent.transform.Find("HowToPlay");
            if(how)
            {
                var art=how.GetComponent<Image>();
                if(art&&art.sprite&&art.type==Image.Type.Sliced)
                    art.pixelsPerUnitMultiplier=art.sprite.rect.height/(art.rectTransform.rect.height*art.pixelsPerUnit);
            }
            // Keep a generous square hit target around the original settings close icon.
            var close=(RectTransform)owner.closeButton.transform;close.sizeDelta=Vector2.one*72;
            if(owner.closeButton.image){owner.closeButton.image.preserveAspect=true;owner.closeButton.image.raycastTarget=true;}
            var open=ButtonAt(owner.settingsContent.transform,"AllLanguages",new Vector2(-44,-134),new Vector2(224,44),"CHOOSE LANGUAGE");
            // Place the language-grid shortcut in the former MORE SOON slot.
            var soon=owner.settingsContent.transform.Find("LanguageSoon");
            if(soon)soon.gameObject.SetActive(false);
            var languageLabel=owner.settingsContent.transform.Find("LanguageLabel") as RectTransform;
            if(languageLabel)
            {
                var shortcut=(RectTransform)open.transform;
                float left=languageLabel.anchoredPosition.x-languageLabel.rect.width*.5f;
                float right=shortcut.anchoredPosition.x-shortcut.rect.width*.5f-16;
                languageLabel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,right-left);
                languageLabel.anchoredPosition=new Vector2((left+right)*.5f,languageLabel.anchoredPosition.y);
            }
            open.GetComponentInChildren<Text>().fontSize=18;open.GetComponentInChildren<Text>().resizeTextMaxSize=18;open.GetComponentInChildren<Text>().gameObject.AddComponent<LabLocalizedLabel>().translationKey="ui.language.choose";
            open.onClick.AddListener(Show);
            Root=Rect("LanguagePanel",owner.root.transform,Vector2.zero,Vector2.zero).gameObject;
            var full=(RectTransform)Root.transform;full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.offsetMin=full.offsetMax=Vector2.zero;
            Root.AddComponent<Image>().color=new Color(0,0,0,.78f);
            Card=Rect("Card",full,Vector2.zero,new Vector2(840,560));
            var frame=Card.gameObject.AddComponent<Image>();
            var reference=owner.title.transform.parent.GetComponent<Image>();
            if(reference&&reference.sprite){frame.sprite=reference.sprite;frame.preserveAspect=true;frame.useSpriteMesh=reference.useSpriteMesh;Card.sizeDelta=new Vector2(840,840*reference.sprite.rect.height/reference.sprite.rect.width);}
            else frame.color=Navy;
            heading=Label(Card,"Title","LANGUAGE",new Vector2(0,240),new Vector2(610,48),28,true);
            hint=Label(Card,"Hint","Choose your language",new Vector2(0,164),new Vector2(680,32),18,true);
            heading.GetComponent<LabLocalizedLabel>().translationKey="ui.language.title";
            hint.GetComponent<LabLocalizedLabel>().translationKey="ui.language.hint";
            CloseButton=ButtonAt(Card,"Close",new Vector2(365,214),Vector2.one*72,"×");CloseButton.image.sprite=owner.closeButton.image.sprite;CloseButton.image.color=Color.white;CloseButton.image.type=Image.Type.Simple;CloseButton.image.preserveAspect=true;CloseButton.GetComponentInChildren<Text>().text="";CloseButton.GetComponent<UnityEngine.UI.Outline>().enabled=false;CloseButton.onClick.AddListener(Cancel);
            Options=new Button[LabLocalization.Codes.Length];
            for(int i=0;i<Options.Length;i++)
            {
                int index=i;var b=ButtonAt(Card,"Language_"+LabLocalization.Codes[i],new Vector2((i%3-1)*250,110-(i/3)*64),new Vector2(234,54),LabLocalization.NativeNames[i]);
                var text=b.GetComponentInChildren<Text>();text.gameObject.AddComponent<LanguageOptionLabel>();text.font=LabLocalization.FontFor(LabLocalization.Codes[i],font);
                if(LabLocalization.Codes[i]=="ar")text.text=ArabicSupport.ArabicFixer.Fix(text.text,true,false);
                b.onClick.AddListener(()=>{pending=index;Refresh();});Options[i]=b;
            }
            ApplyButton=ButtonAt(Card,"Apply",new Vector2(0,-224),new Vector2(320,56),"APPLY");ApplyButton.image.color=Gold;
            applyText=ApplyButton.GetComponentInChildren<Text>();applyText.color=Navy;
            applyText.gameObject.AddComponent<LabLocalizedLabel>().translationKey="ui.language.apply";ApplyButton.onClick.AddListener(Apply);
            Root.SetActive(false);
        }
        public void Show()
        {
            if(IsStartupFlow||!settings.IsOpen||settings.ShowingTutorial||!LabLocalization.Ready)return;
            pending=Mathf.Max(0,Array.IndexOf(LabLocalization.Codes,LabLocalization.Code));Root.SetActive(true);Root.transform.SetAsLastSibling();Refresh();Fit();
        }
        public void ShowStartup()
        {
            if(IsStartupFlow||!LabLocalization.Ready)return;
            IsStartupFlow=true;
            // A sibling overlay shows only languages; the full Settings window stays closed.
            Root.transform.SetParent(settings.root.transform.parent,false);
            CloseButton.gameObject.SetActive(false);
            pending=Mathf.Max(0,Array.IndexOf(LabLocalization.Codes,LabLocalization.Code));
            Root.SetActive(true);Root.transform.SetAsLastSibling();Refresh();Fit();
        }
        public void Cancel(){if(!IsStartupFlow&&Root)Root.SetActive(false);}
        public void Apply()
        {
            if(applying)return;
            string code=LabLocalization.Codes[pending];
            if(!LabLocalization.Select(code))return;
            if(IsStartupFlow)StartCoroutine(FinishStartup(code));else Cancel();
        }
        System.Collections.IEnumerator FinishStartup(string code)
        {
            applying=true;ApplyButton.interactable=false;foreach(var option in Options)option.interactable=false;
            // Selection preloads asynchronously; release the tour/tutorial only after
            // the selected table is active and its labels have had a frame to refresh.
            yield return null;
            while(LabLocalization.IsLoading)yield return null;
            if(LabLocalization.Ready&&LabLocalization.Code==code)
            {
                yield return null;
                if(LabLocalization.ConfirmLanguageSelection(code))
                {
                    Root.SetActive(false);Root.transform.SetParent(settings.root.transform,false);
                    CloseButton.gameObject.SetActive(true);IsStartupFlow=false;
                }
            }
            applying=false;ApplyButton.interactable=true;foreach(var option in Options)option.interactable=true;
        }
        public void SelectOption(int index){if(index>=0&&index<Options.Length){pending=index;Refresh();}}
        void Refresh()
        {
            revision=LabLocalization.Revision;
            for(int i=0;i<Options.Length;i++)
            {
                bool selected=i==pending;Options[i].image.color=selected?Gold:new Color(.08f,.19f,.38f);
                Options[i].GetComponentInChildren<Text>().color=selected?Navy:Color.white;
                var outline=Options[i].GetComponent<UnityEngine.UI.Outline>();outline.effectColor=selected?Color.white:Gold;
            }
        }
        void Update()
        {
            if(!IsOpen)return;
            if(!IsStartupFlow&&(!settings.IsOpen||settings.ShowingTutorial)){Cancel();return;}
            if(!IsStartupFlow&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Cancel();
            if(revision!=LabLocalization.Revision)Refresh();Fit();
        }
        void Fit()
        {
            var available=((RectTransform)Root.transform).rect.size;
            float scale=Mathf.Min(1,Mathf.Min((available.x-32)/Card.sizeDelta.x,(available.y-24)/Card.sizeDelta.y));
            Card.localScale=Vector3.one*Mathf.Max(.1f,scale);
        }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);r.gameObject.layer=parent.gameObject.layer;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;return r;
        }
        Text Label(Transform parent,string name,string value,Vector2 pos,Vector2 size,int points,bool localized)
        {
            var r=Rect(name,parent,pos,size);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.fontSize=points;t.resizeTextForBestFit=true;t.resizeTextMaxSize=points;t.resizeTextMinSize=16;t.raycastTarget=false;
            if(localized)t.gameObject.AddComponent<LabLocalizedLabel>();return t;
        }
        static Sprite rounded;
        internal static Sprite Rounded()
        {
            if(rounded)return rounded;
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);texture.name="Language button corners";texture.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dx=Mathf.Max(8-x,0,x-23),dy=Mathf.Max(8-y,0,y-23);float alpha=Mathf.Clamp01(8.5f-Mathf.Sqrt(dx*dx+dy*dy));texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();rounded=Sprite.Create(texture,new Rect(0,0,32,32),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10));return rounded;
        }
        Button ButtonAt(Transform parent,string name,Vector2 pos,Vector2 size,string value)
        {
            var r=Rect(name,parent,pos,size);var im=r.gameObject.AddComponent<Image>();im.sprite=Rounded();im.type=Image.Type.Sliced;im.color=Navy;
            var outline=r.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=Gold;outline.effectDistance=new Vector2(1,-1);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;
            var colors=b.colors;colors.highlightedColor=new Color(1,1,.85f);colors.pressedColor=new Color(.75f,.8f,.9f);b.colors=colors;
            Label(r,"Label",value,Vector2.zero,size-new Vector2(20,8),22,false);return b;
        }
    }
}
