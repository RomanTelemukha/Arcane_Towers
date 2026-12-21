using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Starts a looping environment Animator at a random frame so trees, bushes, and waves don't move in unison.</summary>
    [RequireComponent(typeof(Animator))]
    public class RandomAnimOffset : MonoBehaviour
    {
        private void Start()
        {
            if (TryGetComponent(out Animator anim))
            {
                anim.Play(0, 0, Random.value);
            }
        }
    }
}
