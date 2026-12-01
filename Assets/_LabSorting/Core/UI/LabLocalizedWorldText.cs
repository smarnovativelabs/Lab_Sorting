using ArabicSupport;
using LabSorting.Services;
using LabSorting.Sorting;
using UnityEngine;
namespace LabSorting.UI
{
    [RequireComponent(typeof(TextMesh))]
    public sealed class LabLocalizedWorldText : MonoBehaviour
    {
        TextMesh label;Font original;float characterSize;Material material;Font materialFont;
        void Awake(){label=GetComponent<TextMesh>();original=label.font;characterSize=label.characterSize;Font.textureRebuilt+=FontRebuilt;}
        public static void Apply(TextMesh text,string source)
        {
            if(!Application.isPlaying){text.text=LabLocalization.Text(source);return;}
            var owner=text.GetComponent<LabLocalizedWorldText>()??text.gameObject.AddComponent<LabLocalizedWorldText>();owner.Render(source);
        }
        void Render(string source)
        {
            label.font=LabLocalization.FontFor(LabLocalization.Code,original);label.characterSize=characterSize;
            var logical=LabLocalization.Text(source);
            label.text=LabLocalization.IsArabic?LabArabic.Shape(logical):logical;
            var renderer=GetComponent<MeshRenderer>();
            if(materialFont!=label.font||!material)
            {
                if(material)Destroy(material);materialFont=label.font;material=new Material(label.font.material);material.name="Localized rack label";renderer.sharedMaterial=material;RackLabelDepth.Apply(label);
            }
            material.mainTexture=label.font.material.mainTexture;
            if(LabLocalization.Code!="en")
            {
                float width=renderer.localBounds.size.x*Mathf.Abs(transform.localScale.x);
                if(width>1.2f)label.characterSize=characterSize*(1.2f/width);
            }
        }
        void FontRebuilt(Font font){if(font==materialFont&&material)material.mainTexture=font.material.mainTexture;}
        void OnDestroy(){Font.textureRebuilt-=FontRebuilt;if(material)Destroy(material);}
    }
}
