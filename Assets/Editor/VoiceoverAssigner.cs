using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Orasyon.Story;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Assigns split voiceover clips to story dialogue lines.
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

            // Load all split clips
            var narratorClips = LoadClips("Narrator");
            var lolaClips = LoadClips("lola");
            var apoClips = LoadClips("Apo");

            Debug.Log($"[VoiceoverAssigner] Found {narratorClips.Count} Narrator, {lolaClips.Count} lola, {apoClips.Count} Apo clips");
            Debug.Log($"[VoiceoverAssigner] Prologue has {prologue.lines.Length} lines");

            // Manual mapping based on the Prologue dialogue order
            // This maps: (line index) -> (clip name)
            var mapping = new Dictionary<int, AudioClip>
            {
                // Line 0: Narrator - "At the edge of a quiet village..."
                [0] = narratorClips.FirstOrDefault(),

                // Lines 1-8: Lola and Apo alternating conversation
                // We need to match the split clips to the actual dialogue
                // Since automatic splitting created too many segments, we'll assign sequentially
                // and you can adjust manually if needed
                
                // Line 1: Lola - "There you are, apo..."
                [1] = GetClip(lolaClips, 0),
                
                // Line 2: Apo - "Lola, the neighbors keep saying..."
                [2] = GetClip(apoClips, 0),
                
                // Line 3: Lola - "They are not imagining it..."
                [3] = GetClip(lolaClips, 1),
                
                // Line 4: Lola - "This is the Book of Orasyon..."
                [4] = GetClip(lolaClips, 2),
                
                // Line 5: Apo - "To me? But Lola..."
                [5] = GetClip(apoClips, 1),
                
                // Line 6: Lola - "You know words, apo..."
                [6] = GetClip(lolaClips, 3),
                
                // Line 7: Apo - "The pages... they're glowing!..."
                [7] = GetClip(apoClips, 2),
                
                // Line 8: Lola - "The book has chosen you..."
                [8] = GetClip(lolaClips, 4),
                
                // Line 9: Narrator - "A rush of light and wind..."
                // Narrator only has 1 clip, so we'll skip this or use a placeholder
                [9] = null, // No second narrator clip
                
                // Line 10: Apo - "Where am I?..."
                [10] = GetClip(apoClips, 3),
                
                // Line 11: Lola - "You are inside the stories now..."
                [11] = GetClip(lolaClips, 5),
                
                // Line 12: Lola - "Start with the backyard mound..."
                [12] = GetClip(lolaClips, 6)
            };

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
                        string text = prologue.lines[i].text.Substring(0, Mathf.Min(40, prologue.lines[i].text.Length));
                        Debug.Log($"  Line {i} ({speaker}): {text}... -> {clip.name} ({clip.length:F1}s)");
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
                    "1. Manually split the audio with custom timestamps, or\n" +
                    "2. Record additional voice clips for missing lines");
            }
        }

        private static List<AudioClip> LoadClips(string prefix)
        {
            var clips = new List<AudioClip>();
            int index = 1;
            
            while (true)
            {
                string path = $"Assets/Resources/VoiceOver/Split/{prefix}_{index:D2}.wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                
                if (clip == null) break;
                
                clips.Add(clip);
                index++;
            }
            
            return clips;
        }

        private static AudioClip GetClip(List<AudioClip> clips, int index)
        {
            if (index < 0 || index >= clips.Count)
            {
                Debug.LogWarning($"[VoiceoverAssigner] Clip index {index} out of range (have {clips.Count} clips)");
                return null;
            }
            return clips[index];
        }
    }
}
