using UnityEngine;
using UnityEngine.UI;
using LabSorting.Player;

namespace LabSorting.UI
{
    // Owned by the existing settings page; no scene migration or extra canvas is needed.
    public sealed class GraphicsQualityPanel : MonoBehaviour
    {
        GameObject sheet;
        Text status;
        readonly Button[] choices = new Button[4];
        public static void Install(SettingsTutorialPanel settings)
        {
            if (!settings.settingsContent || settings.settingsContent.GetComponent<GraphicsQualityPanel>()) return;
            settings.settingsContent.AddComponent<GraphicsQualityPanel>().Build(settings.sensitivityLabel.font);
        }
        void Build(Font font)
        {
            var open = MakeButton(transform,font,"GRAPHICS",new Vector2(-270,215),new Vector2(150,38));
            open.onClick.AddListener(()=>{sheet.SetActive(true);sheet.transform.SetAsLastSibling();Refresh();});
            sheet=new GameObject("Graphics Quality",typeof(RectTransform),typeof(Image));sheet.transform.SetParent(transform,false);
            ((RectTransform)sheet.transform).sizeDelta=new Vector2(720,400);
            sheet.GetComponent<Image>().color=new Color(.055f,.10f,.14f,1);
            Label(sheet.transform,font,"GRAPHICS QUALITY",new Vector2(0,150),new Vector2(640,44),26);
            status=Label(sheet.transform,font,"",new Vector2(0,92),new Vector2(640,52),19);
            for(int i=0;i<4;i++)
            {
                var choice=(LabQuality)i;
                choices[i]=MakeButton(sheet.transform,font,choice.ToString().ToUpperInvariant(),new Vector2(-240+i*160,20),new Vector2(145,52));
                choices[i].onClick.AddListener(()=>{LabDeviceQuality.Select(choice);Refresh();});
            }
            Label(sheet.transform,font,"LOW: 30 FPS target, no realtime shadows\nMEDIUM / HIGH: 60 FPS target\nAuto chooses a starting quality for your device.",new Vector2(0,-65),new Vector2(650,90),18);
            MakeButton(sheet.transform,font,"BACK",new Vector2(0,-150),new Vector2(200,46)).onClick.AddListener(()=>sheet.SetActive(false));
            sheet.SetActive(false);
        }
        void Refresh()
        {
            LabDeviceQuality.Initialize();status.text="Recommended: "+LabDeviceQuality.Recommended+"   |   Active: "+LabDeviceQuality.Active;
            for(int i=0;i<choices.Length;i++)choices[i].image.color=(int)LabDeviceQuality.Choice==i?new Color(.12f,.48f,.40f):new Color(.16f,.23f,.29f);
        }
        void OnDisable(){if(sheet)sheet.SetActive(false);}
        static Text Label(Transform parent,Font font,string text,Vector2 position,Vector2 size,int fontSize)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var label=go.GetComponent<Text>();label.font=font;label.text=text;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;
            label.fontSize=fontSize;label.raycastTarget=false;label.rectTransform.anchoredPosition=position;label.rectTransform.sizeDelta=size;go.AddComponent<LabLocalizedLabel>();return label;
        }
        static Button MakeButton(Transform parent,Font font,string text,Vector2 position,Vector2 size)
        {
            var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchoredPosition=position;rect.sizeDelta=size;
            var button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();button.image.color=new Color(.16f,.23f,.29f);
            Label(go.transform,font,text,Vector2.zero,size-Vector2.one*8,18);return button;
        }
    }
}
