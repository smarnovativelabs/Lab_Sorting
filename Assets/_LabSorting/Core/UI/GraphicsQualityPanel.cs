using UnityEngine;
using UnityEngine.UI;
using LabSorting.Player;

namespace LabSorting.UI
{
    // Four direct choices in Settings; selecting quality never opens another panel.
    public sealed class GraphicsQualityPanel : MonoBehaviour
    {
        readonly Button[] choices=new Button[4];
        LabQuality shown=(LabQuality)(-1);
        static readonly Color Gold=new Color(1,.77f,.2f),Navy=new Color(.025f,.07f,.22f);
        public static void Install(SettingsTutorialPanel settings)
        {
            if(!settings.settingsContent||settings.settingsContent.GetComponent<GraphicsQualityPanel>())return;
            settings.settingsContent.AddComponent<GraphicsQualityPanel>().Build(settings);
        }
        void Build(SettingsTutorialPanel settings)
        {
            var font=settings.sensitivityLabel.font;
            // Retain the artwork's row spacing, with help above compact footer links.
            Move("LanguageLabel",-134);Move("Language",-134);Move("LanguageSoon",-134);
            Move("HowToPlay",-203);Move("PrivacyChoices",-203);Move("PlayAgain",-203);
            Move("PrivacyPolicy",-247);Move("RestorePurchases",-247);
            var version=transform.Find("Version") as RectTransform;
            if(version)version.anchoredPosition=new Vector2(0,-247);
            var heading=Label(transform,font,"GRAPHICS",new Vector2(-255,-65),new Vector2(170,42),20);
            heading.alignment=TextAnchor.MiddleLeft;heading.gameObject.AddComponent<LabLocalizedLabel>();
            for(int i=0;i<choices.Length;i++)
            {
                var choice=(LabQuality)i;
                var rect=(RectTransform)new GameObject("Quality_"+choice,typeof(RectTransform),typeof(Image),typeof(Button)).transform;
                rect.SetParent(transform,false);rect.gameObject.layer=gameObject.layer;
                rect.anchoredPosition=new Vector2(-104+i*128,-65);rect.sizeDelta=new Vector2(118,44);
                var button=rect.GetComponent<Button>();button.targetGraphic=rect.GetComponent<Image>();
                button.image.sprite=LabLanguagePanel.Rounded();button.image.type=Image.Type.Sliced;
                var outline=rect.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=Gold;outline.effectDistance=new Vector2(1,-1);
                var text=Label(rect,font,choice.ToString().ToUpperInvariant(),Vector2.zero,new Vector2(106,36),18);
                text.gameObject.AddComponent<LabLocalizedLabel>();
                button.onClick.AddListener(()=>{LabDeviceQuality.Select(choice);Refresh();});choices[i]=button;
            }
            Refresh();
        }
        void Move(string name,float y,float height=0)
        {
            var rect=transform.Find(name) as RectTransform;if(!rect)return;
            rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,y);
            if(height>0)rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
        }
        void Refresh()
        {
            if(!choices[0])return;
            LabDeviceQuality.Initialize();shown=LabDeviceQuality.Choice;
            for(int i=0;i<choices.Length;i++)
            {
                bool selected=i==(int)shown;
                choices[i].image.color=selected?Gold:Navy;
                choices[i].GetComponentInChildren<Text>().color=selected?Navy:Color.white;
                choices[i].GetComponent<UnityEngine.UI.Outline>().effectColor=selected?Color.white:Gold;
            }
        }
        void OnEnable(){Refresh();}
        void Update(){if(shown!=LabDeviceQuality.Choice)Refresh();}
        static Text Label(Transform parent,Font font,string value,Vector2 position,Vector2 size,int points)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;
            var label=go.GetComponent<Text>();label.font=font;label.text=value;label.color=Color.white;
            label.alignment=TextAnchor.MiddleCenter;label.alignByGeometry=true;label.fontSize=points;label.resizeTextForBestFit=true;
            label.resizeTextMaxSize=points;label.resizeTextMinSize=14;label.raycastTarget=false;
            label.rectTransform.anchoredPosition=position;label.rectTransform.sizeDelta=size;return label;
        }
    }
}
