using UnityEngine;

namespace Deepspace
{
    // A list of pictures found by file name. Code loads this one asset from Resources, so the pictures themselves can live
    // in ART. A new picture goes into the Pictures list of its catalog.
    [CreateAssetMenu(menuName = "Memory Farm/Art Catalog")]
    public sealed class ArtCatalog : ScriptableObject
    {
        [SerializeField] private Texture2D[] pictures;
        [Tooltip("The prefab these pictures are dressed onto. Only the farmers' catalog has one.")]
        [SerializeField] private MemoryFarmFarmerSprite farmerPrefab;
        [Tooltip("The music on the menu. Only the farmers' catalog has one.")]
        [SerializeField] private AudioClip menuMusic;
        [Tooltip("The music during a session's rounds. Only the farmers' catalog has one.")]
        [SerializeField] private AudioClip gameplayMusic;

        public MemoryFarmFarmerSprite FarmerPrefab => farmerPrefab;
        public AudioClip MenuMusic => menuMusic;
        public AudioClip GameplayMusic => gameplayMusic;

        public Texture2D Find(string pictureName)
        {
            foreach (var picture in pictures)
                if (picture != null && picture.name == pictureName) return picture;
            return null;
        }
    }
}
