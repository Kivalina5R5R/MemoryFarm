using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // A faint picture of the answer on each floor answer card, between the sign and the word, so a player who cannot read
    // the word still knows the answer (บาส 2026-11-10). The pictures live in ART/Answers as Icon_<Name>.png and are listed in
    // ART/Resources/MemoryFarm/AnswerArt. A card whose answer has no picture (a count) shows only the word.
    public sealed class MemoryFarmAnswerPictures
    {
        const string CatalogPath = "MemoryFarm/AnswerArt";
        const string PictureName = "Choice picture";

        readonly ArtCatalog catalog;

        public MemoryFarmAnswerPictures()
        {
            catalog = Resources.Load<ArtCatalog>(CatalogPath);
        }

        // Shows the named icon behind the card's word, multiplied by tint (its alpha is how faint the picture is), or hides
        // the picture when iconName has no drawing.
        public void Show(RawImage card, string iconName, Color tint)
        {
            if (card == null) return;
            var picture = PictureOn(card);
            var art = catalog != null && iconName != null ? catalog.Find("Icon_" + iconName) : null;
            picture.enabled = art != null;
            if (art == null) return;
            picture.texture = art;
            picture.color = tint;
        }

        // The card's picture, made on first use just above its sign (the card's first child) and under its word.
        static RawImage PictureOn(RawImage card)
        {
            var rect = UiThemeKit.Child(card.rectTransform, PictureName);
            if (rect.TryGetComponent(out RawImage picture)) return picture;

            picture = rect.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            rect.SetSiblingIndex(Mathf.Min(1, card.rectTransform.childCount - 1));
            UiThemeKit.Stretch(rect, 0);
            // A square drawing, as wide as the card fits, in its middle.
            var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;
            rect.localScale = Vector3.one * .82f;
            return picture;
        }
    }
}
