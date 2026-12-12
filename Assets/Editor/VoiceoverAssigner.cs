using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Orasyon.Story;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Assigns split voiceover clips to story dialogue lines.
    /// Loads from Assets/Resources/VoiceOver/narrator/, lola/, and apo/ folders.
    /// </summary>
    public static class VoiceoverAssigner
    {
        [MenuItem("Tools/Orasyon/Assign Voiceovers to Prologue")]
        public static void AssignPrologueVoiceovers()
        {
            var prologue = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/Data/Story/Prologue.asset");
            if (prologue == null)
            {
                Debug.LogError("[VoiceoverAssigner] Could not find Prologue.asset");
                return;
            }

            // Load all voiceover clips from Resources/VoiceOver folders
            var narratorClips = LoadNarratorClips();
            var lolaClips = LoadLolaClips();
            var apoClips = LoadApoClips();

            Debug.Log($"[VoiceoverAssigner] Found {narratorClips.Count} Narrator, {lolaClips.Count} Lola, {apoClips.Count} Apo clips");
            Debug.Log($"[VoiceoverAssigner] Prologue has {prologue.lines.Length} lines");

            AssignVoiceovers(prologue, narratorClips, lolaClips, apoClips, "Prologue");
        }

        [MenuItem("Tools/Orasyon/Assign Voiceovers to Chapter 1 Interlude")]
        public static void AssignChapter1Voiceovers()
        {
            var chapter1 = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/Data/Story/Interlude_Chapter1.asset");
            if (chapter1 == null)
            {
                Debug.LogError("[VoiceoverAssigner] Could not find Interlude_Chapter1.asset");
                return;
            }

            // Load Chapter 1 voiceover clips from ch1 subfolders
            var narratorClips = new List<AudioClip>(); // No narrator for ch1
            var lolaClips = LoadLolaClips_Ch1();
            var apoClips = LoadApoClips_Ch1();

            Debug.Log($"[VoiceoverAssigner] Found {lolaClips.Count} Lola (ch1), {apoClips.Count} Apo (ch1) clips");
            Debug.Log($"[VoiceoverAssigner] Chapter 1 Interlude has {chapter1.lines.Length} lines");

            AssignVoiceovers(chapter1, narratorClips, lolaClips, apoClips, "Chapter 1 Interlude");
        }

        [MenuItem("Tools/Orasyon/Assign Voiceovers to Chapter 2 Interlude")]
        public static void AssignChapter2Voiceovers()
        {
            var chapter2 = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/Data/Story/Interlude_Chapter2.asset");
            if (chapter2 == null)
            {
                Debug.LogError("[VoiceoverAssigner] Could not find Interlude_Chapter2.asset");
                return;
            }

            // Load Chapter 2 voiceover clips from ch2 subfolders
            var narratorClips = new List<AudioClip>(); // No narrator for ch2
            var lolaClips = LoadLolaClips_Ch2();
            var apoClips = LoadApoClips_Ch2();

            Debug.Log($"[VoiceoverAssigner] Found {lolaClips.Count} Lola (ch2), {apoClips.Count} Apo (ch2) clips");
            Debug.Log($"[VoiceoverAssigner] Chapter 2 Interlude has {chapter2.lines.Length} lines");

            AssignVoiceovers(chapter2, narratorClips, lolaClips, apoClips, "Chapter 2 Interlude");
        }

        [MenuItem("Tools/Orasyon/Assign Voiceovers to Chapter 3 Interlude")]
        public static void AssignChapter3Voiceovers()
        {
            var chapter3 = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/Data/Story/Interlude_Chapter3.asset");
            if (chapter3 == null)
            {
                Debug.LogError("[VoiceoverAssigner] Could not find Interlude_Chapter3.asset");
                return;
            }

            // Load Chapter 3 voiceover clips from ch3 subfolders
            var narratorClips = new List<AudioClip>(); // No narrator for ch3
            var lolaClips = LoadLolaClips_Ch3();
            var apoClips = LoadApoClips_Ch3();

            Debug.Log($"[VoiceoverAssigner] Found {lolaClips.Count} Lola (ch3), {apoClips.Count} Apo (ch3) clips");
            Debug.Log($"[VoiceoverAssigner] Chapter 3 Interlude has {chapter3.lines.Length} lines");

            AssignVoiceovers(chapter3, narratorClips, lolaClips, apoClips, "Chapter 3 Interlude");
        }

        /// <summary>Common voiceover assignment logic</summary>
        private static void AssignVoiceovers(StoryScript story, List<AudioClip> narratorClips, List<AudioClip> lolaClips, List<AudioClip> apoClips, string storyName)
        {
            // Manual mapping based on the dialogue order
            // Line index -> Audio clip assignment
            var mapping = new Dictionary<int, AudioClip>();

            // Track which clip index we're using for each speaker
            int narratorIndex = 0;
            int lolaIndex = 0;
            int apoIndex = 0;

            for (int i = 0; i < story.lines.Length; i++)
            {
                var line = story.lines[i];
                
                switch (line.speaker)
                {
                    case Speaker.Narrator:
                        if (narratorIndex < narratorClips.Count)
                        {
                            mapping[i] = narratorClips[narratorIndex];
                            narratorIndex++;
                        }
                        else if (narratorClips.Count > 0)
                        {
                            Debug.LogWarning($"[VoiceoverAssigner] Line {i}: Narrator has no more clips (need {narratorIndex + 1}, have {narratorClips.Count})");
                        }
                        break;

                    case Speaker.Lola:
                        if (lolaIndex < lolaClips.Count)
                        {
                            mapping[i] = lolaClips[lolaIndex];
                            lolaIndex++;
                        }
                        else
                        {
                            Debug.LogWarning($"[VoiceoverAssigner] Line {i}: Lola has no more clips (need {lolaIndex + 1}, have {lolaClips.Count})");
                        }
                        break;

                    case Speaker.Albularyo:
                        if (apoIndex < apoClips.Count)
                        {
                            mapping[i] = apoClips[apoIndex];
                            apoIndex++;
                        }
                        else
                        {
                            Debug.LogWarning($"[VoiceoverAssigner] Line {i}: Apo has no more clips (need {apoIndex + 1}, have {apoClips.Count})");
                        }
                        break;
                }
            }

            // Apply the mapping
            var so = new SerializedObject(story);
            var linesProperty = so.FindProperty("lines");

            int assignedCount = 0;
            int skippedCount = 0;

            for (int i = 0; i < story.lines.Length; i++)
            {
                if (mapping.TryGetValue(i, out AudioClip clip))
                {
                    if (clip != null)
                    {
                        var lineProperty = linesProperty.GetArrayElementAtIndex(i);
                        lineProperty.FindPropertyRelative("voiceover").objectReferenceValue = clip;
                        assignedCount++;
                        
                        string speaker = story.lines[i].speaker.ToString();
                        string text = story.lines[i].text.Substring(0, Mathf.Min(50, story.lines[i].text.Length));
                        Debug.Log($"  Line {i} ({speaker}): \"{text}...\" -> {clip.name} ({clip.length:F1}s)");
                    }
                    else
                    {
                        Debug.LogWarning($"  Line {i}: No clip assigned (mapping returned null)");
                        skippedCount++;
                    }
                }
                else
                {
                    Debug.LogWarning($"  Line {i}: Not in mapping");
                    skippedCount++;
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(story);
            AssetDatabase.SaveAssets();

            Debug.Log($"[VoiceoverAssigner] {storyName} Complete! Assigned {assignedCount} voiceovers, skipped {skippedCount}");
            
            if (skippedCount > 0)
            {
                Debug.LogWarning("[VoiceoverAssigner] Some lines don't have voiceovers. You may need to:\n" +
                    "1. Add more audio files to the VoiceOver folders, or\n" +
                    "2. Record additional voice clips for missing lines");
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // Prologue Clips (root level)
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Load narrator clips from Resources/VoiceOver/narrator/</summary>
        private static List<AudioClip> LoadNarratorClips()
        {
            var clips = new List<AudioClip>();
            
            // Try loading Narrator.mp3
            var clip = Resources.Load<AudioClip>("VoiceOver/narrator/Narrator");
            if (clip != null)
            {
                clips.Add(clip);
            }
            else
            {
                Debug.LogWarning("[VoiceoverAssigner] Could not find VoiceOver/narrator/Narrator");
            }
            
            return clips;
        }

        /// <summary>Load lola clips from Resources/VoiceOver/lola/ (lola-1.mp3 through lola-7.mp3)</summary>
        private static List<AudioClip> LoadLolaClips()
        {
            var clips = new List<AudioClip>();
            
            for (int i = 1; i <= 10; i++) // Try up to 10 in case there are more
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/lola/lola-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else
                {
                    break; // Stop when we hit the first missing file
                }
            }
            
            return clips;
        }

        /// <summary>Load apo clips from Resources/VoiceOver/apo/ (apo-1.mp3 through apo-4.mp3)</summary>
        private static List<AudioClip> LoadApoClips()
        {
            var clips = new List<AudioClip>();
            
            for (int i = 1; i <= 10; i++) // Try up to 10 in case there are more
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/apo/apo-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else
                {
                    break; // Stop when we hit the first missing file
                }
            }
            
            return clips;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // Chapter 1 Clips (ch1 subfolder)
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Load lola clips from Resources/VoiceOver/lola/ch1/ (lola-8.mp3 through lola-11.mp3)</summary>
        private static List<AudioClip> LoadLolaClips_Ch1()
        {
            var clips = new List<AudioClip>();
            
            // Based on the files you have: lola-8, lola-9, lola-10, lola-11
            for (int i = 8; i <= 15; i++) // Try a range that includes your files
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/lola/ch1/lola-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else if (i > 11) // Only break after trying past your known range
                {
                    break;
                }
            }
            
            return clips;
        }

        /// <summary>Load apo clips from Resources/VoiceOver/apo/ch1/ (apo-5.mp3 through apo-8.mp3)</summary>
        private static List<AudioClip> LoadApoClips_Ch1()
        {
            var clips = new List<AudioClip>();
            
            // Based on the files you have: apo-5, apo-6, apo-7, apo-8
            for (int i = 5; i <= 12; i++) // Try a range that includes your files
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/apo/ch1/apo-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else if (i > 8) // Only break after trying past your known range
                {
                    break;
                }
            }
            
            return clips;
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // Chapter 2 Clips (ch2 subfolder)
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Load lola clips from Resources/VoiceOver/lola/ch2/ (lola-12.mp3 through lola-14.mp3)</summary>
        private static List<AudioClip> LoadLolaClips_Ch2()
        {
            var clips = new List<AudioClip>();
            
            // Based on the files you have: lola-12, lola-13, lola-14
            for (int i = 12; i <= 20; i++) // Try a range that includes your files
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/lola/ch2/lola-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else if (i > 14) // Only break after trying past your known range
                {
                    break;
                }
            }
            
            return clips;
        }

        /// <summary>Load apo clips from Resources/VoiceOver/apo/ch2/ (apo-9.mp3 through apo-11.mp3)</summary>
        private static List<AudioClip> LoadApoClips_Ch2()
        {
            var clips = new List<AudioClip>();
            
            // Based on the files you have: apo-9, apo-10, apo-11
            for (int i = 9; i <= 15; i++) // Try a range that includes your files
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/apo/ch2/apo-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else if (i > 11) // Only break after trying past your known range
                {
                    break;
                }
            }
            
            return clips;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // Chapter 3 Clips (ch3 subfolder)
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Load lola clips from Resources/VoiceOver/lola/ch3/ (lola-15.mp3 through lola-17.mp3)</summary>
        private static List<AudioClip> LoadLolaClips_Ch3()
        {
            var clips = new List<AudioClip>();
            
            // Based on the files you have: lola-15, lola-16, lola-17
            for (int i = 15; i <= 25; i++) // Try a range that includes your files
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/lola/ch3/lola-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
                else if (i > 17) // Only break after trying past your known range
                {
                    break;
                }
            }
            
            return clips;
        }

        /// <summary>Load apo clips from Resources/VoiceOver/apo/ch3/
        /// NOTE: The folder currently has files named lola-12, lola-13, lola-14 - loading them as-is
        /// You may want to rename them to apo-12, apo-13, apo-14 for consistency</summary>
        private static List<AudioClip> LoadApoClips_Ch3()
        {
            var clips = new List<AudioClip>();
            
            // Try loading with both naming conventions
            // First try apo naming (in case you rename them)
            for (int i = 12; i <= 20; i++)
            {
                var clip = Resources.Load<AudioClip>($"VoiceOver/apo/ch3/apo-{i}");
                if (clip != null)
                {
                    clips.Add(clip);
                }
            }
            
            // If no apo files found, try lola naming (current state)
            if (clips.Count == 0)
            {
                for (int i = 12; i <= 20; i++)
                {
                    var clip = Resources.Load<AudioClip>($"VoiceOver/apo/ch3/lola-{i}");
                    if (clip != null)
                    {
                        clips.Add(clip);
                    }
                    else if (i > 14)
                    {
                        break;
                    }
                }
                
                if (clips.Count > 0)
                {
                    Debug.LogWarning("[VoiceoverAssigner] Loading apo ch3 clips with 'lola' naming. Consider renaming them to 'apo' for consistency.");
                }
            }
            
            return clips;
        }
    }
}
