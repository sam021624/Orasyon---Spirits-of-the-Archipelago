using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Orasyon.Battle
{
    /// <summary>
    /// A comic-book style speech bubble that appears above an enemy's head.
    /// Text types out letter-by-letter, then fades after a few seconds.
    /// </summary>
    public sealed class SpeechBubble : MonoBehaviour
    {
        [SerializeField] private RectTransform    root;
        [SerializeField] private Image            background;
        [SerializeField] private TextMeshProUGUI  label;
        [SerializeField] private float            typeSpeed = 0.04f;
        [SerializeField] private float            holdTime = 2.5f;

        private Coroutine routine;

        public void Show(string text, Vector2 worldPos)
        {
            if (routine != null) StopCoroutine(routine);
            gameObject.SetActive(true);  // Ensure the component's GameObject is active before starting coroutine
            routine = StartCoroutine(ShowRoutine(text, worldPos));
        }

        public void Hide()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            root.gameObject.SetActive(false);
        }

        private IEnumerator ShowRoutine(string text, Vector2 anchoredPos)
        {
            root.gameObject.SetActive(true);
            root.anchoredPosition = anchoredPos;
            label.text = "";
            var c = background.color;
            c.a = 1f;
            background.color = c;
            label.color = new Color(0.1f, 0.08f, 0.05f, 1f);

            // Type out
            for (int i = 0; i <= text.Length; i++)
            {
                label.text = text.Substring(0, i);
                yield return new WaitForSeconds(typeSpeed);
            }

            yield return new WaitForSeconds(holdTime);

            // Fade out
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                c.a = 1f - t;
                background.color = c;
                label.color = new Color(0.1f, 0.08f, 0.05f, 1f - t);
                yield return null;
            }
            root.gameObject.SetActive(false);
            routine = null;
        }
    }
}
