using TMPro;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Crisp world-space floating damage/heal number that pops upward and fades out.
    /// </summary>
    public class FloatingNumber : MonoBehaviour
    {
        private const float Duration = 0.65f;
        private const float RiseSpeed = 1.15f;

        private TextMeshPro tmp;
        private float elapsed;
        private Color startColor;
        private Vector3 velocity;
        private Vector3 baseScale;

        public static void Spawn(Vector3 worldPosition, string text, Color color, float fontSize = 2.6f)
        {
            var go = new GameObject("FloatingNumber");
            go.transform.position = worldPosition + new Vector3(Random.Range(-0.22f, 0.22f), 0.35f, 0f);

            var num = go.AddComponent<FloatingNumber>();
            num.tmp = go.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null) num.tmp.font = TMP_Settings.defaultFontAsset;
            num.tmp.text = text;
            num.tmp.fontSize = fontSize;
            num.tmp.fontStyle = FontStyles.Bold;
            num.tmp.alignment = TextAlignmentOptions.Center;
            num.tmp.color = color;
            num.tmp.sortingOrder = 60;
            num.tmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.6f);

            num.startColor = color;
            num.velocity = new Vector3(Random.Range(-0.35f, 0.35f), RiseSpeed, 0f);
            num.baseScale = Vector3.one;
            go.transform.localScale = Vector3.one * 0.6f;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = elapsed / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Decelerate upward drift
            transform.position += velocity * (1f - t * 0.65f) * Time.deltaTime;

            // Snappy pop-in scale
            float pop = t < 0.18f ? Mathf.Lerp(0.6f, 1.18f, t / 0.18f) : Mathf.Lerp(1.18f, 0.95f, (t - 0.18f) / 0.82f);
            transform.localScale = baseScale * pop;

            // Fade out in second half
            if (tmp != null)
            {
                Color c = startColor;
                c.a = t < 0.45f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.45f) / 0.55f);
                tmp.color = c;
            }
        }
    }
}
