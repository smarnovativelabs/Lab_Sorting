using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ArabicSupport;
using LabSorting.Services;
using UnityEngine;
using UnityEngine.UI;
namespace LabSorting.UI
{
    [DefaultExecutionOrder(10000),RequireComponent(typeof(Text))]
    public sealed class LabLocalizedLabel : MonoBehaviour
    {
        public bool ignoreTranslation;
        public string translationKey;
        Text label; Font originalFont; string source,last; int revision=-1;
        bool originalBestFit; int originalSize,min,max; HorizontalWrapMode wrap; VerticalWrapMode vertical; TextAnchor alignment; Vector2 size;
        void Awake()
        {
            label=GetComponent<Text>();source=label.text;originalFont=label.font;originalBestFit=label.resizeTextForBestFit;
            originalSize=label.fontSize;min=label.resizeTextMinSize;max=label.resizeTextMaxSize;wrap=label.horizontalOverflow;vertical=label.verticalOverflow;alignment=label.alignment;
        }
        public void SetSource(string text){source=text;last=null;label.text=text;revision=-1;}
        void LateUpdate()
        {
            if(ignoreTranslation)return;
            if(label.text!=last)source=label.text;
            var rect=label.rectTransform.rect.size;
            if(label.text==last&&revision==LabLocalization.Revision&&size==rect)return;
            revision=LabLocalization.Revision;size=rect;
            string logical=string.IsNullOrEmpty(translationKey)?LabLocalization.Text(source):LabLocalization.Key(translationKey,source);
            label.font=LabLocalization.FontFor(LabLocalization.Code,originalFont);
            label.alignment=alignment;label.horizontalOverflow=wrap;label.verticalOverflow=vertical;
            label.resizeTextForBestFit=originalBestFit;label.fontSize=originalSize;label.resizeTextMinSize=min;label.resizeTextMaxSize=max;
            if(LabLocalization.Code!="en")
            {
                label.resizeTextForBestFit=true;label.resizeTextMaxSize=originalBestFit?max:originalSize;
                label.resizeTextMinSize=Mathf.Min(label.resizeTextMaxSize,Mathf.Max(12,Mathf.RoundToInt(label.resizeTextMaxSize*.65f)));
            }
            if(LabLocalization.IsArabic)
            {
                // Wrap logical words before shaping each line; wrapping already reversed text breaks Arabic reading order.
                logical=Regex.Replace(logical,"<[^>]+>","");
                int hi=label.resizeTextForBestFit?label.resizeTextMaxSize:label.fontSize;
                int lo=label.resizeTextForBestFit?label.resizeTextMinSize:hi;
                label.resizeTextForBestFit=false;label.horizontalOverflow=HorizontalWrapMode.Overflow;
                // Arabic font ascent/descent includes space beyond its visible ink. Unity's
                // truncation can discard a whole line even after the logical text has fitted.
                label.verticalOverflow=VerticalWrapMode.Overflow;
                if(alignment==TextAnchor.MiddleLeft)label.alignment=TextAnchor.MiddleRight;
                if(alignment==TextAnchor.UpperLeft)label.alignment=TextAnchor.UpperRight;
                for(int fontSize=hi;fontSize>=lo;fontSize--)
                {
                    label.fontSize=fontSize;
                    string fitted=ShapeWrapped(label,logical,wrap==HorizontalWrapMode.Wrap?rect.x:float.MaxValue,fontSize);
                    var settings=label.GetGenerationSettings(new Vector2(rect.x,10000));settings.verticalOverflow=VerticalWrapMode.Overflow;
                    float height=label.cachedTextGeneratorForLayout.GetPreferredHeight(fitted,settings)/label.pixelsPerUnit;
                    if((height<=rect.y+.5f&&TextFit.Width(label,fitted,fontSize)<=rect.x+.5f)||fontSize==lo){logical=fitted;break;}
                }
            }
            last=logical;label.text=last;
        }
        public static string ShapeWrapped(Text text,string logical,float width,int fontSize)
        {
            var output=new List<string>();
            foreach(var paragraph in logical.Split('\n'))
            {
                string line="";
                foreach(var word in paragraph.Split(' '))
                {
                    string candidate=line.Length==0?word:line+" "+word;
                    if(line.Length>0&&TextFit.Width(text,LabArabic.Shape(candidate),fontSize)>width)
                    {output.Add(LabArabic.Shape(line));line=word;}else line=candidate;
                }
                output.Add(LabArabic.Shape(line));
            }
            return string.Join("\n",output);
        }
    }
}
