using LabSorting.Services;
using UnityEngine;
using UnityEngine.UI;

namespace LabSorting.Sorting
{
    public sealed class RackSignFace : MonoBehaviour
    {
        [SerializeField] Image edge, plate, icon;
        [SerializeField] Text title, count;
        [SerializeField] Sprite ratIcon;
        static Material sharedMaterial;
        static int users;
        static readonly Color32 Neutral = new Color32(65,89,99,255);
        static readonly Color32 Green = new Color32(99,255,123,255);

        public bool Highlighted => edge.color == (Color)Green;

        void Awake()
        {
            // Render the sign after the rack rim, while still respecting world depth.
            if (!sharedMaterial) sharedMaterial = new Material(Graphic.defaultGraphicMaterial) { renderQueue = 3900 };
            users++;
            foreach (var graphic in GetComponentsInChildren<Graphic>(true)) graphic.material = sharedMaterial;
        }

        public void SetHighlighted(bool value) => edge.color = value ? Green : Neutral;

        public void Refresh(SortRack rack)
        {
            string name = rack.ratsOnly ? "RATS" : rack.Type ? rack.Type.displayName : "EMPTY / NEW ITEM";
            string quantity = rack.Capacity > 0 ? rack.Count + "/" + rack.Capacity : "";
            if (rack.AvailabilityHint.Length > 0) quantity += "\n" + LabLocalization.Text(rack.AvailabilityHint);
            var font = rack.label.font;
            title.font = count.font = font;
            string localized = LabLocalization.Text(name);
            title.text = LabLocalization.IsArabic ? LabArabic.Shape(localized) : localized;
            count.text = LabLocalization.IsArabic ? LabArabic.Shape(quantity) : quantity;
            icon.sprite = rack.Type && rack.Type.icon ? rack.Type.icon : rack.ratsOnly ? ratIcon : null;
            plate.enabled = icon.enabled = icon.sprite;
        }

        void OnDestroy()
        {
            if (--users == 0 && sharedMaterial) Destroy(sharedMaterial);
        }
    }
}
