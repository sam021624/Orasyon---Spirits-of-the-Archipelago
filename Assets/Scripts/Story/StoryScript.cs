using System;
using UnityEngine;

namespace Orasyon.Story
{
    public enum Speaker
    {
        Narrator,
        Albularyo,
        Lola
    }

    /// <summary>How Lola animates on a line. Auto = she talks while her line types, otherwise she idles.</summary>
    public enum LolaPose
    {
        Auto,
        Give,
        Laugh,
        Heal
    }

    [Serializable]
    public sealed class StoryLine
    {
        public Speaker speaker;
        [TextArea(2, 4)] public string text;

        [Tooltip("Flash the screen white before this line (e.g. the book's magic).")]
        public bool flash;
        [Tooltip("Optional: switch to this background during the flash (e.g. being pulled into the book).")]
        public Texture2D changeBackground;
        [Tooltip("Lola is standing in the scene. Off = she speaks through the book.")]
        public bool lolaOnStage = true;
        [Tooltip("Auto = Lola talks while the line types. Give / Laugh / Heal play that animation once instead.")]
        public LolaPose lolaPose;
        [Tooltip("Optional voiceover audio clip that plays when this dialogue line starts.")]
        public AudioClip voiceover;
    }

    /// <summary>
    /// One dialogue scene (prologue, chapter interlude, ...). Edit the lines in the Inspector.
    /// Played by StoryPlayer in the Story scene; afterwards <see cref="nextScene"/> is loaded.
    /// </summary>
    [CreateAssetMenu(menuName = "Orasyon/Story Script", fileName = "NewStory")]
    public sealed class StoryScript : ScriptableObject
    {
        [Header("Title Card")]
        public string title;
        public string subtitle;

        [Header("Scene")]
        public Texture2D   background;
        public StoryLine[] lines;

        [Tooltip("Scene to load when the dialogue ends (must be in Build Settings).")]
        public string nextScene = "Level1";

        [Header("Credits (optional)")]
        [Tooltip("If filled in, these credits scroll up after the last line. Use TextMeshPro tags such as <size=60%> and <b>. Edit freely.")]
        [TextArea(8, 24)] public string creditsText;
    }
}
