using UnityEngine;

namespace Deepspace
{
    // A hand-drawn farmer already holding an animal, on a flat card with its feet at the origin. It is the Farmer prefab in
    // Prefabs/MemoryFarm/Parade: size and walk are set there, and the card one unit tall shows the Male_Cat drawing as a preview.
    // The art lives in ART/Farmers as {Male|Female}_{Animal}.png plus _ShirtMask.png; ART/Resources/MemoryFarm/FarmerArt lists
    // the pictures and points to the prefab.
    public sealed class MemoryFarmFarmerSprite : MonoBehaviour
    {
        const string CatalogPath = "MemoryFarm/FarmerArt";

        [Tooltip("The card that shows the drawing, one unit tall with its bottom edge at this object's origin.")]
        [SerializeField] private MeshRenderer card;
        [Tooltip("The whole body's height as a fraction of the wall's height, with the legs below the wall (Food Isekai customers average 1.18).")]
        [SerializeField, Min(.02f)] private float heightOnWall = 1f;
        [Tooltip("How far each step lifts the farmer, as a fraction of the wall's height.")]
        [SerializeField, Min(0f)] private float bobOnWall = .0276f;
        [Tooltip("Walking steps per second, for a farmer who crosses in Normal Walk Seconds.")]
        [SerializeField, Min(.1f)] private float stepsPerSecond = 2.2f;
        // 2026-11-27 "ตัวที่วิ่งไวให้ขึ้นลงถี่ขึ้น": a fast farmer covers the same path in fewer seconds, so at one fixed step
        // rate it looked like sliding. The step rate now follows the pace: stepsPerSecond at this walk time, more for a faster walk.
        [Tooltip("The walk time (seconds across) that steps at Steps Per Second; a faster walk steps more often, a slower one less.")]
        [SerializeField, Min(.2f)] private float normalWalkSeconds = 3f;
        [Tooltip("How closely the step rate follows the pace: 1 = steps stay the same length (rate doubles at double speed), 0 = one rate for everyone.")]
        [SerializeField, Range(0f, 1f)] private float paceFollow = .75f;
        [Tooltip("Seconds over which the first step eases in from standing.")]
        [SerializeField, Min(0f)] private float firstStepSeconds = .2f;

        Material material;

        public float HeightOnWall => heightOnWall;

        // Returns null when this animal has no drawing or the prefab is missing, and the parade then shows nobody for it.
        public static MemoryFarmFarmerSprite TryCreate(string animalName, bool female, Color shirtColor, Transform parent)
        {
            var catalog = Resources.Load<ArtCatalog>(CatalogPath);
            var prefab = catalog != null ? catalog.FarmerPrefab : null;
            if (prefab == null) return null;
            string key = (female ? "Female_" : "Male_") + animalName;
            var art = catalog.Find(key);
            var shirtMask = catalog.Find(key + "_ShirtMask");
            if (art == null || shirtMask == null) return null;

            var sprite = Instantiate(prefab, parent, false);
            sprite.name = "Farmer Sprite " + animalName;
            sprite.Dress(art, shirtMask, shirtColor);
            sprite.Animate(0f, 1f);
            return sprite;
        }

        void Dress(Texture2D art, Texture2D shirtMask, Color shirtColor)
        {
            material = card.material;
            material.SetTexture("_MainTex", art);
            material.SetTexture("_ShirtMask", shirtMask);
            material.SetColor("_ShirtColor", shirtColor);
            card.transform.localScale = new Vector3((float)art.width / art.height, 1f, 1f);
        }

        // A drawing has no legs to swing, so the walk is a smooth lift and drop. The steps count back from the end of the walk,
        // so the farmer lands on a step at the far side whatever the pace, and the first step eases in from standing.
        public void Animate(float progress, float walkSeconds)
        {
            float walked = progress * walkSeconds;
            float phase = (walked - walkSeconds) * StepsPerSecond(walkSeconds) * Mathf.PI * 2f;
            float lift = (.5f - .5f * Mathf.Cos(phase)) * bobOnWall / heightOnWall;
            float easeIn = firstStepSeconds > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(walked / firstStepSeconds)) : 1f;
            transform.localPosition = Vector3.up * lift * easeIn;
        }

        // Steps per second for a walk that takes walkSeconds to cross.
        float StepsPerSecond(float walkSeconds)
        {
            float pace = normalWalkSeconds / Mathf.Max(.05f, walkSeconds);
            return stepsPerSecond * Mathf.Pow(pace, paceFollow);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
