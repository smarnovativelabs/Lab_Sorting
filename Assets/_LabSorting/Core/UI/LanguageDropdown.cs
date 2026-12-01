using System;
using System.Collections.Generic;
using LabSorting.Services;
using UnityEngine;
using UnityEngine.UI;
namespace LabSorting.UI
{
    public sealed class LanguageDropdown : MonoBehaviour
    {
        public Dropdown dropdown;
        public GameObject comingSoon;
        int revision=-1;
        public bool Locked=>!LabLocalization.Ready;
        void Awake()
        {
            if(!dropdown)dropdown=GetComponent<Dropdown>();
            if(!dropdown)return;dropdown.onValueChanged.AddListener(Choose);
            if(dropdown.captionText)Protect(dropdown.captionText);
            BuildTemplate();
        }
        void BuildTemplate()
        {
            if(dropdown.template){dropdown.template.gameObject.SetActive(false);Destroy(dropdown.template.gameObject);}
            // Six complete rows keep Arabic visible when opening the list from English.
            var template=Rect("LanguageList",transform,new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,1),Vector2.zero,new Vector2(0,320));
            var background=template.gameObject.AddComponent<Image>();background.color=new Color(.035f,.085f,.2f,1);
            var viewport=Rect("Viewport",template,Vector2.zero,Vector2.one,new Vector2(.5f,1),Vector2.zero,Vector2.zero);
            viewport.offsetMin=new Vector2(4,4);viewport.offsetMax=new Vector2(-18,-4);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one,new Vector2(.5f,1),Vector2.zero,new Vector2(0,52));
            var item=Rect("Item",content,new Vector2(0,.5f),new Vector2(1,.5f),Vector2.one*.5f,Vector2.zero,new Vector2(0,52));
            var image=item.gameObject.AddComponent<Image>();image.color=new Color(.09f,.18f,.34f);
            var toggle=item.gameObject.AddComponent<Toggle>();toggle.targetGraphic=image;
            var mark=Rect("Check",item,new Vector2(0,.5f),new Vector2(0,.5f),Vector2.one*.5f,new Vector2(17,0),new Vector2(9,9));
            var check=mark.gameObject.AddComponent<Image>();check.color=new Color(1,.78f,.2f);check.raycastTarget=false;toggle.graphic=check;
            var labelRect=Rect("Label",item,Vector2.zero,Vector2.one,Vector2.one*.5f,Vector2.zero,Vector2.zero);labelRect.offsetMin=new Vector2(34,3);labelRect.offsetMax=new Vector2(-10,-3);
            var label=labelRect.gameObject.AddComponent<Text>();label.font=dropdown.captionText.font;label.fontSize=20;label.resizeTextForBestFit=true;label.resizeTextMaxSize=20;label.resizeTextMinSize=16;label.color=Color.white;label.alignment=TextAnchor.MiddleLeft;label.raycastTarget=false;Protect(label);
            var scroll=template.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
            var bar=Rect("Scrollbar",template,new Vector2(1,0),Vector2.one,new Vector2(1,.5f),new Vector2(-4,0),new Vector2(10,0));bar.offsetMin=new Vector2(-14,6);bar.offsetMax=new Vector2(-4,-6);
            bar.gameObject.AddComponent<Image>().color=new Color(.015f,.04f,.10f);
            var handle=Rect("Handle",bar,Vector2.zero,Vector2.one,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            var handleImage=handle.gameObject.AddComponent<Image>();handleImage.color=new Color(1,.77f,.2f);
            var scrollbar=bar.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle;scrollbar.targetGraphic=handleImage;scrollbar.direction=Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar=scrollbar;
            dropdown.template=template;dropdown.itemText=label;template.gameObject.SetActive(false);
        }
        static RectTransform Rect(string name,Transform parent,Vector2 amin,Vector2 amax,Vector2 pivot,Vector2 pos,Vector2 size)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rect.SetParent(parent,false);rect.gameObject.layer=parent.gameObject.layer;rect.anchorMin=amin;rect.anchorMax=amax;rect.pivot=pivot;rect.anchoredPosition=pos;rect.sizeDelta=size;return rect;
        }
        static void Protect(Text label)
        {
            var loc=label.GetComponent<LabLocalizedLabel>();if(loc)loc.ignoreTranslation=true;
            if(!label.GetComponent<LanguageOptionLabel>())label.gameObject.AddComponent<LanguageOptionLabel>();
        }
        void OnEnable(){Refresh();}
        void LateUpdate(){if(revision!=LabLocalization.Revision)Refresh();}
        public void Refresh()
        {
            if(!dropdown)return;revision=LabLocalization.Revision;
            if(comingSoon)comingSoon.SetActive(false);
            dropdown.ClearOptions();dropdown.AddOptions(new List<string>(LabLocalization.NativeNames));
            dropdown.SetValueWithoutNotify(Mathf.Max(0,Array.IndexOf(LabLocalization.Codes,LabLocalization.Code)));
            dropdown.RefreshShownValue();dropdown.interactable=!Locked;
        }
        void Choose(int index){if(Locked||index<0||index>=LabLocalization.Codes.Length)return;LabLocalization.Select(LabLocalization.Codes[index]);}
        void OnDestroy(){if(dropdown)dropdown.onValueChanged.RemoveListener(Choose);}
    }
    public sealed class LanguageOptionLabel : MonoBehaviour
    {
        Text label;Font original;string last;
        void Awake(){label=GetComponent<Text>();original=label.font;}
        void LateUpdate()
        {
            if(!label||label.text==last)return;
            int index=Array.IndexOf(LabLocalization.NativeNames,label.text);
            if(index<0&&label.text==ArabicSupport.ArabicFixer.Fix(LabLocalization.NativeNames[5],true,false))index=5;
            if(index>=0)
            {
                string code=LabLocalization.Codes[index];label.font=LabLocalization.FontFor(code,original);
                label.alignByGeometry=true;
                // Arabic metrics are taller than its visible ink; truncation can hide the row.
                label.verticalOverflow=VerticalWrapMode.Overflow;
                label.horizontalOverflow=HorizontalWrapMode.Overflow;
                if(code=="ar")label.text=ArabicSupport.ArabicFixer.Fix(LabLocalization.NativeNames[index],true,false);
            }
            last=label.text;
        }
    }
}
