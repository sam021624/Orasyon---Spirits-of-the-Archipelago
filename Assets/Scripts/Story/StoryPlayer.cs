using System.Collections;
using Orasyon.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Orasyon.Story
{
    /// <summary>
    /// Plays a StoryScript: title card, then lines of dialogue with a typewriter effect.
    /// Click / Space / Enter advances (first click finishes the current line). Skip jumps to the next scene.
    /// </summary>
    public sealed class StoryPlayer : MonoBehaviour
    {
        [Tooltip("Played when the Story scene is opened directly (e.g. from the editor).")]
        [SerializeField] private StoryScript defaultScript;

        [Header("Stage")]
        [SerializeField] private RawImage            background;
        [SerializeField] private UIFrameAnimator     albularyo;
        [SerializeField] private CharacterDefinition albularyoDefinition;
        [SerializeField] private CanvasGroup         lolaGroup;
        [Tooltip("Lola's animator. Leave the clips empty to use the glowing placeholder.")]
        [SerializeField] private UIFrameAnimator     lolaAnimator;
        [SerializeField] private FrameClip           lolaIdle  = new FrameClip();
        [SerializeField] private FrameClip           lolaTalk  = new FrameClip();
        [SerializeField] private FrameClip           lolaLaugh = new FrameClip();
        [SerializeField] private FrameClip           lolaGive  = new FrameClip();
        [SerializeField] private FrameClip           lolaHeal  = new FrameClip();
        [SerializeField] private GameObject          lolaPlaceholder;

        [Header("Dialogue")]
        [SerializeField] private CanvasGroup     dialogueGroup;
        [SerializeField] private GameObject      namePlate;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI continueHint;
        [SerializeField] private Button          advanceButton;
        [SerializeField] private Button          skipButton;

        [Header("Title Card")]
        [SerializeField] private CanvasGroup     titleGroup;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;

        [Header("Credits")]
        [SerializeField] private CanvasGroup     creditsGroup;
        [SerializeField] private RectTransform   creditsContent;
        [SerializeField] private TextMeshProUGUI creditsLabel;
        [SerializeField] private float           creditsSpeed = 70f;

        [Header("Effects")]
        [SerializeField] private CanvasGroup flashGroup;
        [SerializeField] private CanvasGroup fadeGroup;

        [Header("Settings")]
        [SerializeField] private string albularyoName  = "Albularyo";
        [SerializeField] private string lolaName       = "Lola Isidra";
        [SerializeField] private float  charsPerSecond = 45f;

        [Header("Audio")]
        [SerializeField] private AudioSource voiceoverSource;

        private static readonly Color AlbularyoColor = new Color(0.60f, 0.93f, 0.62f);
        private static readonly Color LolaColor      = new Color(1.00f, 0.80f, 0.45f);

        private StoryScript script;
        private bool        advanceRequested;
        private bool        leaving;
        private Coroutine   lolaFade;

        private void Start()
        {
            script = StoryRouter.Consume() ?? defaultScript;

            if (albularyo != null && albularyoDefinition != null)
            {
                albularyo.FramesPerSecond = albularyoDefinition.framesPerSecond;
                albularyo.SetIdle(albularyoDefinition.idle);
            }

            bool hasArt = lolaAnimator != null && lolaIdle != null && !lolaIdle.IsEmpty;
            if (hasArt) lolaAnimator.SetIdle(lolaIdle);
            if (lolaPlaceholder != null) lolaPlaceholder.SetActive(!hasArt);

            if (background != null && script != null) background.texture = script.background;
            advanceButton.onClick.AddListener(() => advanceRequested = true);
            skipButton.onClick.AddListener(Finish);

            // Setup audio components
            if (voiceoverSource == null)
            {
                voiceoverSource = gameObject.AddComponent<AudioSource>();
                voiceoverSource.playOnAwake = false;
                voiceoverSource.loop = false;
            }

            // Ensure AudioListener exists in the scene
            if (FindObjectOfType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
                Debug.Log("[StoryPlayer] Added AudioListener to StoryPlayer");
            }

            StartCoroutine(Run());
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                advanceRequested = true;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Finish();

            if (continueHint != null && continueHint.gameObject.activeSelf)
            {
                var c = continueHint.color;
                c.a = 0.45f + 0.45f * Mathf.Sin(Time.time * 4f);
                continueHint.color = c;
            }
        }

        private IEnumerator Run()
        {
            dialogueGroup.alpha = 0f;
            titleGroup.alpha = 0f;
            continueHint.gameObject.SetActive(false);
            SetLolaVisible(script != null && script.lines != null && script.lines.Length > 0 && script.lines[0].lolaOnStage, instant: true);

            fadeGroup.alpha = 1f;
            yield return Fade(fadeGroup, 0f, 0.6f);

            if (script == null) { Finish(); yield break; }

            // Title card (click to skip)
            if (!string.IsNullOrEmpty(script.title))
            {
                titleText.text = script.title;
                subtitleText.text = script.subtitle;
                yield return Fade(titleGroup, 1f, 0.5f);
                advanceRequested = false;
                for (float t = 0f; t < 2.4f && !advanceRequested; t += Time.deltaTime) yield return null;
                yield return Fade(titleGroup, 0f, 0.4f);
            }

            yield return Fade(dialogueGroup, 1f, 0.3f);

            foreach (var line in script.lines)
            {
                if (line.flash || line.changeBackground != null)
                    yield return FlashRoutine(line.changeBackground);

                ShowSpeaker(line);
                yield return TypeLine(line);
                if (line.lolaPose == LolaPose.Auto && lolaAnimator != null) lolaAnimator.ReturnToIdle();   // stop talking once the line is complete

                advanceRequested = false;
                continueHint.gameObject.SetActive(true);
                while (!advanceRequested) yield return null;
                continueHint.gameObject.SetActive(false);

                // Stop voiceover when advancing to next line
                if (voiceoverSource != null && voiceoverSource.isPlaying)
                {
                    voiceoverSource.Stop();
                }
            }

            if (!string.IsNullOrWhiteSpace(script.creditsText) && creditsGroup != null)
                yield return CreditsRoutine();

            Finish();
        }

        /// <summary>Hides the dialogue and scrolls the credits text up the screen. Click / Space speeds it up, Skip leaves.</summary>
        private IEnumerator CreditsRoutine()
        {
            yield return Fade(dialogueGroup, 0f, 0.4f);
            if (lolaGroup != null) StartCoroutine(Fade(lolaGroup, 0f, 0.6f));
            if (albularyo != null) StartCoroutine(albularyo.FadeTo(0f, 0.6f));

            creditsLabel.text = script.creditsText;
            creditsLabel.ForceMeshUpdate();
            float viewHeight = ((RectTransform)creditsGroup.transform).rect.height;
            float textHeight = creditsLabel.preferredHeight;
            creditsContent.sizeDelta = new Vector2(creditsContent.sizeDelta.x, textHeight);

            yield return Fade(creditsGroup, 1f, 0.6f);

            // The content hangs from its top edge, anchored to the bottom of the screen:
            // y = 0 keeps it just below the view, and it is done once the last line has left the top.
            float y = 0f;
            float end = viewHeight + textHeight;
            advanceRequested = false;
            while (y < end)
            {
                float speed = advanceRequested || (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed)
                    ? creditsSpeed * 4f : creditsSpeed;
                y += speed * Time.deltaTime;
                creditsContent.anchoredPosition = new Vector2(0f, y);
                advanceRequested = false;
                yield return null;
            }
            yield return Fade(creditsGroup, 0f, 0.6f);
        }

        private void ShowSpeaker(StoryLine line)
        {
            switch (line.speaker)
            {
                case Speaker.Albularyo:
                    namePlate.SetActive(true);
                    nameLabel.text = albularyoName;
                    nameLabel.color = AlbularyoColor;
                    break;
                case Speaker.Lola:
                    namePlate.SetActive(true);
                    nameLabel.text = line.lolaOnStage ? lolaName : lolaName + "  <size=70%><i>(through the book)</i></size>";
                    nameLabel.color = LolaColor;
                    break;
                default:
                    namePlate.SetActive(false);
                    break;
            }
            bodyText.fontStyle = line.speaker == Speaker.Narrator ? FontStyles.Italic : FontStyles.Normal;

            // The speaker stands out; the listener dims a little
            if (albularyo != null)
            {
                var img = albularyo.GetComponent<RawImage>();
                img.color = line.speaker == Speaker.Lola ? new Color(0.6f, 0.6f, 0.68f, 1f) : Color.white;
            }
            SetLolaVisible(line.lolaOnStage, instant: false, dim: line.speaker != Speaker.Lola);
            AnimateLola(line);
        }

        /// <summary>Lola talks while she speaks, or plays the pose the line asks for.</summary>
        private void AnimateLola(StoryLine line)
        {
            if (lolaAnimator == null || lolaIdle == null || lolaIdle.IsEmpty) return;

            if (!line.lolaOnStage) { lolaAnimator.ReturnToIdle(); return; }

            switch (line.lolaPose)
            {
                case LolaPose.Give:  lolaAnimator.PlayOnce(lolaGive);  return;
                case LolaPose.Laugh: lolaAnimator.PlayOnce(lolaLaugh); return;
                case LolaPose.Heal:  lolaAnimator.PlayOnce(lolaHeal);  return;
            }

            if (line.speaker == Speaker.Lola && lolaTalk != null && !lolaTalk.IsEmpty) lolaAnimator.PlayLoop(lolaTalk);
            else lolaAnimator.ReturnToIdle();
        }

        private IEnumerator TypeLine(StoryLine line)
        {
            string text = line.text;
            bodyText.text = text;
            bodyText.ForceMeshUpdate();
            int total = bodyText.textInfo.characterCount;
            bodyText.maxVisibleCharacters = 0;
            advanceRequested = false;

            // Play voiceover when line starts typing
            if (line.voiceover != null && voiceoverSource != null)
            {
                voiceoverSource.PlayOneShot(line.voiceover);
            }

            float shown = 0f;
            while (shown < total)
            {
                if (advanceRequested) break;   // first click completes the line
                shown += charsPerSecond * Time.deltaTime;
                bodyText.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            bodyText.maxVisibleCharacters = total;
            advanceRequested = false;
        }

        private IEnumerator FlashRoutine(Texture2D newBackground)
        {
            yield return Fade(flashGroup, 1f, 0.25f);
            if (newBackground != null && background != null) background.texture = newBackground;
            yield return new WaitForSeconds(0.2f);
            yield return Fade(flashGroup, 0f, 0.7f);
        }

        private void SetLolaVisible(bool onStage, bool instant, bool dim = false)
        {
            if (lolaGroup == null) return;
            float target = onStage ? (dim ? 0.7f : 1f) : 0f;
            if (instant) { lolaGroup.alpha = target; return; }
            if (lolaFade != null) StopCoroutine(lolaFade);
            lolaFade = StartCoroutine(Fade(lolaGroup, target, 0.35f));
        }

        private void Finish()
        {
            if (leaving) return;
            leaving = true;
            StopAllCoroutines();
            StartCoroutine(LeaveRoutine());
        }

        private IEnumerator LeaveRoutine()
        {
            yield return Fade(fadeGroup, 1f, 0.6f);
            string next = script != null && !string.IsNullOrEmpty(script.nextScene) ? script.nextScene : "MainMenu";
            SceneManager.LoadScene(next);
        }

        private static IEnumerator Fade(CanvasGroup group, float to, float duration)
        {
            float from = group.alpha;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
