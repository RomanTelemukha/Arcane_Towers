using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Gently drifts decorative elements (clouds, floating duck) and wraps horizontally.</summary>
    public class DriftLoop : MonoBehaviour
    {
        [SerializeField] private float speedX = 0.25f;
        [SerializeField] private float minX = -22f;
        [SerializeField] private float maxX = 22f;
        [SerializeField] private float bobAmplitude;
        [SerializeField] private float bobSpeed = 2f;

        private float baseY;
        private float phase;

        private void Start()
        {
            baseY = transform.position.y;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            Vector3 p = transform.position;
            p.x += speedX * Time.deltaTime;
            if (speedX > 0f && p.x > maxX) p.x = minX;
            else if (speedX < 0f && p.x < minX) p.x = maxX;

            if (bobAmplitude > 0f)
                p.y = baseY + Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude;

            transform.position = p;
        }
    }
}
