using System.Collections.Generic;
using UnityEngine;

namespace Deepspace
{
    // 2026-12-03: the question card grows and shrinks very slightly and slowly for as long as it shows, so it is not still but
    // stays easy to read. The card, its text, its timer bar and the answer row are separate pieces, so each is scaled around the
    // card's middle and they move as one. It sits on the question panel and starts again each time the panel opens.
    public sealed class QuestionCardBreath : MonoBehaviour
    {
        // How much the card grows at the top of a breath, and how long one breath (grow and back) takes.
        private const float Amount = .018f;
        private const float Seconds = 3.2f;

        private readonly List<RectTransform> pieces = new();
        private float age;

        // The pieces must already be in place. None may be inside another, or it would be scaled twice.
        public static void Attach(RectTransform panel, RectTransform card, params RectTransform[] others)
        {
            if (panel == null || card == null) return;
            if (!panel.TryGetComponent(out QuestionCardBreath breath)) breath = panel.gameObject.AddComponent<QuestionCardBreath>();
            breath.Follow(card, others);
        }

        private void Follow(RectTransform card, RectTransform[] others)
        {
            SetScale(1f);
            pieces.Clear();
            Vector3 middle = card.TransformPoint(card.rect.center);
            Add(card, middle);
            foreach (var piece in others) Add(piece, middle);
        }

        private void Add(RectTransform piece, Vector3 middle)
        {
            if (piece == null) return;
            MovePivot(piece, middle);
            pieces.Add(piece);
        }

        // Puts the pivot on a point of the wall without moving the piece.
        private static void MovePivot(RectTransform piece, Vector3 point)
        {
            Rect rect = piece.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            Vector2 local = piece.InverseTransformPoint(point);
            Vector2 offsetMin = piece.offsetMin, offsetMax = piece.offsetMax;
            piece.pivot = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
            piece.offsetMin = offsetMin;
            piece.offsetMax = offsetMax;
        }

        private void OnEnable()
        {
            age = 0f;
            SetScale(1f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            SetScale(1f + Amount * (.5f - .5f * Mathf.Cos(age / Seconds * Mathf.PI * 2f)));
        }

        private void SetScale(float scale)
        {
            foreach (var piece in pieces) piece.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
