using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Orasyon.Story;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Intelligently splits voiceover audio based on dialogue text length and estimated speaking rate.
    /// Uses the actual dialogue lines to estimate where splits should occur.
    /// </summary>
    public static class SmartVoiceoverSplitter
    {
        [MenuItem("Tools/Orasyon/Smart Split Voiceovers (Text-Based)")]
        public static void SmartSplit()
        {
            var prologue = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/Data/Story/Prologue.asset");
            if (prologue == null)
            {
                Debug.LogError("[SmartSplitter] Could not find Prologue.asset");
                return;
            }

            // Load audio files
            var narratorClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/VoiceOver/Narrator.mp3");
            var lolaClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/VoiceOver/lola.mp3");
            var apoClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/VoiceOver/Apo.mp3");

            if (narratorClip == null || lolaClip == null || apoClip == null)
            {
                Debug.LogError("[SmartSplitter] Missing voiceover files");
                return;
            }

            Debug.Log($"[SmartSplitter] Audio lengths: Narrator={narratorClip.length:F1}s, lola={lolaClip.length:F1}s, Apo={apoClip.length:F1}s");

            // Extract dialogue lines by speaker
            var narratorLines = new List<(int index, string text)>();
            var lolaLines = new List<(int index, string text)>();
            var apoLines = new List<(int index, string text)>();

            for (int i = 0; i < prologue.lines.Length; i++)
            {
                var line = prologue.lines[i];
                switch (line.speaker)
                {
                    case Speaker.Narrator:
                        narratorLines.Add((i, line.text));
                        break;
                    case Speaker.Lola:
                        lolaLines.Add((i, line.text));
                        break;
                    case Speaker.Albularyo:
                        apoLines.Add((i, line.text));
                        break;
                }
            }

            Debug.Log($"[SmartSplitter] Found {narratorLines.Count} Narrator, {lolaLines.Count} Lola, {apoLines.Count} Apo lines");

            // Calculate timestamps based on text length proportions
            var narratorTimestamps = CalculateTimestamps(narratorLines.Select(l => l.text).ToList(), narratorClip.length);
            var lolaTimestamps = CalculateTimestamps(lolaLines.Select(l => l.text).ToList(), lolaClip.length);
            var apoTimestamps = CalculateTimestamps(apoLines.Select(l => l.text).ToList(), apoClip.length);

            Debug.Log("[SmartSplitter] Estimated timestamps:");
            Debug.Log($"  Narrator: {string.Join(", ", narratorTimestamps.Select(t => t.ToString("F1")))}");
            Debug.Log($"  lola: {string.Join(", ", lolaTimestamps.Select(t => t.ToString("F1")))}");
            Debug.Log($"  Apo: {string.Join(", ", apoTimestamps.Select(t => t.ToString("F1")))}");

            // Split and save clips
            string outputPath = "Assets/Resources/VoiceOver/Smart/";
            System.IO.Directory.CreateDirectory(outputPath.TrimEnd('/'));

            SplitAudioByTimestamps(narratorClip, narratorTimestamps, "Narrator", outputPath);
            SplitAudioByTimestamps(lolaClip, lolaTimestamps, "lola", outputPath);
            SplitAudioByTimestamps(apoClip, apoTimestamps, "Apo", outputPath);

            AssetDatabase.Refresh();

            // Now assign the clips
            AssignSmartClips(prologue, narratorLines, lolaLines, apoLines, outputPath);

            Debug.Log("[SmartSplitter] Complete! Voiceovers assigned to Prologue.");
        }

        private static List<float> CalculateTimestamps(List<string> texts, float totalDuration)
        {
            if (texts.Count == 0) return new List<float> { 0f };

            // Calculate character count for each line (approximate speaking time)
            var charCounts = texts.Select(t => t.Length).ToList();
            int totalChars = charCounts.Sum();

            // Add pause time between lines (0.5 seconds per line break)
            float pauseTime = 0.5f;
            float totalPauseTime = pauseTime * (texts.Count - 1);
            float speakingTime = totalDuration - totalPauseTime;

            // Calculate proportional time for each line based on character count
            var timestamps = new List<float> { 0f };
            float currentTime = 0f;

            for (int i = 0; i < texts.Count - 1; i++)
            {
                // Time for this line = (chars in line / total chars) * total speaking time
                float lineTime = (charCounts[i] / (float)totalChars) * speakingTime;
                currentTime += lineTime + pauseTime;
                timestamps.Add(currentTime);
            }

            return timestamps;
        }

        private static void SplitAudioByTimestamps(AudioClip clip, List<float> timestamps, string name, string outputPath)
        {
            // Load audio data
            float[] data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
            {
                Debug.LogError($"[SmartSplitter] Failed to read data from {name}");
                return;
            }

            // Convert timestamps to sample indices
            var samplePoints = timestamps.Select(t => Mathf.RoundToInt(t * clip.frequency)).ToList();
            samplePoints.Add(clip.samples); // Add end

            // Create segments
            for (int i = 0; i < samplePoints.Count - 1; i++)
            {
                int start = samplePoints[i];
                int end = samplePoints[i + 1];
                int length = end - start;

                // Extract segment data
                float[] segmentData = new float[length * clip.channels];
                System.Array.Copy(data, start * clip.channels, segmentData, 0, segmentData.Length);

                // Create AudioClip
                string segmentName = $"{name}_{i + 1:D2}";
                AudioClip segmentClip = AudioClip.Create(segmentName, length, clip.channels, clip.frequency, false);
                segmentClip.SetData(segmentData, 0);

                // Save as WAV
                string filepath = outputPath + segmentName + ".wav";
                AudioSplitter.SaveWav(filepath, segmentClip);

                float duration = length / (float)clip.frequency;
                Debug.Log($"  Saved {segmentName}.wav ({duration:F2}s)");
            }
        }

        private static void AssignSmartClips(StoryScript prologue, 
            List<(int index, string text)> narratorLines,
            List<(int index, string text)> lolaLines, 
            List<(int index, string text)> apoLines,
            string clipPath)
        {
            var so = new SerializedObject(prologue);
            var linesProperty = so.FindProperty("lines");

            // Assign narrator clips
            for (int i = 0; i < narratorLines.Count; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{clipPath}Narrator_{i + 1:D2}.wav");
                if (clip != null)
                {
                    int lineIndex = narratorLines[i].index;
                    var lineProperty = linesProperty.GetArrayElementAtIndex(lineIndex);
                    lineProperty.FindPropertyRelative("voiceover").objectReferenceValue = clip;
                    Debug.Log($"  Line {lineIndex} (Narrator): {clip.name}");
                }
            }

            // Assign lola clips
            for (int i = 0; i < lolaLines.Count; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{clipPath}lola_{i + 1:D2}.wav");
                if (clip != null)
                {
                    int lineIndex = lolaLines[i].index;
                    var lineProperty = linesProperty.GetArrayElementAtIndex(lineIndex);
                    lineProperty.FindPropertyRelative("voiceover").objectReferenceValue = clip;
                    Debug.Log($"  Line {lineIndex} (Lola): {clip.name}");
                }
            }

            // Assign apo clips
            for (int i = 0; i < apoLines.Count; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{clipPath}Apo_{i + 1:D2}.wav");
                if (clip != null)
                {
                    int lineIndex = apoLines[i].index;
                    var lineProperty = linesProperty.GetArrayElementAtIndex(lineIndex);
                    lineProperty.FindPropertyRelative("voiceover").objectReferenceValue = clip;
                    Debug.Log($"  Line {lineIndex} (Apo): {clip.name}");
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(prologue);
            AssetDatabase.SaveAssets();
        }
    }
}
