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

            // Manual mapping based on the Prologue dialogue order
            // Line index -> Audio clip assignment
            var mapping = new Dictionary<int, AudioClip>();

            // Track which clip index we're using for each speaker
            int narratorIndex = 0;
            int lolaIndex = 0;
            int apoIndex = 0;

            for (int i = 0; i < prologue.lines.Length; i++)
            {
                var line = prologue.lines[i];
                
                switch (line.speaker)
                {
                    case Speaker.Narrator:
                        if (narratorIndex < narratorClips.Count)
                        {
                            mapping[i] = narratorClips[narratorIndex];
                            narratorIndex++;
                        }
                        else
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
            var so = new SerializedObject(prologue);
            var linesProperty = so.FindProperty("lines");

            int assignedCount = 0;
            int skippedCount = 0;

            for (int i = 0; i < prologue.lines.Length; i++)
            {
                if (mapping.TryGetValue(i, out AudioClip clip))
                {
                    if (clip != null)
                    {
                        var lineProperty = linesProperty.GetArrayElementAtIndex(i);
                        lineProperty.FindPropertyRelative("voiceover").objectReferenceValue = clip;
                        assignedCount++;
                        
                        string speaker = prologue.lines[i].speaker.ToString();
                        string text = prologue.lines[i].text.Substring(0, Mathf.Min(50, prologue.lines[i].text.Length));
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
            EditorUtility.SetDirty(prologue);
            AssetDatabase.SaveAssets();

            Debug.Log($"[VoiceoverAssigner] Complete! Assigned {assignedCount} voiceovers, skipped {skippedCount}");
            
            if (skippedCount > 0)
            {
                Debug.LogWarning("[VoiceoverAssigner] Some lines don't have voiceovers. You may need to:\n" +
                    "1. Add more audio files to the VoiceOver folders, or\n" +
                    "2. Record additional voice clips for missing lines");
            }
        }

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
    }
}
