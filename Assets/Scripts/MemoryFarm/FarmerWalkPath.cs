using System;
using UnityEngine;

namespace Deepspace
{
    // The farmers' walk across the inside of the barn: in past the left door, straight over the wall and out past the right
    // door, passing behind both. Values are wall fractions and mark where the feet are, with y = 0 at the wall's bottom. The
    // farmer's size is on the Farmer prefab.
    [Serializable]
    public sealed class FarmerWalkPath
    {
        [Tooltip("Where the feet start across the wall: far enough left that the whole farmer is out of sight.")]
        [SerializeField] private float walkInX = -.12f;
        [Tooltip("Where the feet end across the wall: far enough right that the whole farmer is out of sight.")]
        [SerializeField] private float walkOutX = 1.12f;
        [Tooltip("How far up the wall the feet are. Below 0 hides the legs under the wall, as with the Food Isekai customers.")]
        [SerializeField, Range(-1f, .5f)] private float feetHeight = -.2f;

        public Vector2 FootAt(float t) => new(Mathf.Lerp(walkInX, walkOutX, t), feetHeight);
    }
}
