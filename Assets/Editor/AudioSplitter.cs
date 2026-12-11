using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Splits long voiceover audio files into individual clips for each dialogue line.
    /// Uses silence detection or manual timestamps to determine split points.
    /// </summary>
    public static class AudioSplitter
    {
        private const string VoiceOverPath = "Assets/Resources/VoiceOver/";
        private const string SplitOutputPath = "Assets/Resources/VoiceOver/Split/";

        [MenuItem("Tools/Orasyon/Split Voiceover Audio (Silence Detection)")]
        public static void SplitByAutomaticDetection()
        {
            if (!EditorUtility.DisplayDialog("Split Voiceover Audio",
                "This will analyze the voiceover files and split them based on silence detection.\n\n" +
                "Make sure the audio files have clear pauses between lines.\n\n" +
                "Split files will be saved to: " + SplitOutputPath,
                "Continue", "Cancel"))
            {
                return;
            }

            Directory.CreateDirectory(SplitOutputPath.TrimEnd('/'));
            
            var clips = new[]
            {
                ("Narrator", AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceOverPath + "Narrator.mp3")),
                ("lola", AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceOverPath + "lola.mp3")),
                ("Apo", AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceOverPath + "Apo.mp3"))
            };

            foreach (var (name, clip) in clips)
            {
                if (clip == null)
                {
                    Debug.LogWarning($"[AudioSplitter] Could not find {name}.mp3");
                    continue;
                }

                Debug.Log($"[AudioSplitter] Processing {name}.mp3 ({clip.length:F1}s, {clip.samples} samples)");
                SplitClipBySilence(name, clip);
            }

            AssetDatabase.Refresh();
            Debug.Log("[AudioSplitter] Audio splitting complete! Check " + SplitOutputPath);
        }

        [MenuItem("Tools/Orasyon/Split Voiceover Audio (Manual Timestamps)")]
        public static void SplitByManualTimestamps()
        {
            EditorUtility.DisplayDialog("Manual Timestamps",
                "To use manual timestamps, edit the timestamps in AudioSplitter.cs\n\n" +
                "Format:\n" +
                "\"Narrator\" -> new[] { 0f, 3.5f, 7.2f }\n" +
                "\"lola\" -> new[] { 0f, 5.1f, 12.3f, ... }\n\n" +
                "Each timestamp is the START of a new segment.",
                "OK");
        }

        private static void SplitClipBySilence(string name, AudioClip clip)
        {
            // Load audio data
            float[] data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
            {
                Debug.LogError($"[AudioSplitter] Failed to read data from {name}");
                return;
            }

            // Detect silence points (segments where audio is very quiet)
            const float silenceThreshold = 0.02f; // Amplitude below this is considered silence
            const float minSilenceDuration = 0.5f; // Minimum silence duration in seconds
            const float minSegmentDuration = 1.0f; // Minimum segment duration in seconds
            
            int minSilenceSamples = Mathf.RoundToInt(minSilenceDuration * clip.frequency);
            int minSegmentSamples = Mathf.RoundToInt(minSegmentDuration * clip.frequency);

            List<int> splitPoints = new List<int> { 0 }; // Start with beginning
            
            int silenceStart = -1;
            int lastSplitPoint = 0;

            for (int i = 0; i < data.Length; i += clip.channels)
            {
                // Calculate RMS (root mean square) for this sample across all channels
                float rms = 0;
                for (int ch = 0; ch < clip.channels; ch++)
                {
                    rms += data[i + ch] * data[i + ch];
                }
                rms = Mathf.Sqrt(rms / clip.channels);

                bool isSilent = rms < silenceThreshold;

                if (isSilent && silenceStart == -1)
                {
                    // Start of silence
                    silenceStart = i / clip.channels;
                }
                else if (!isSilent && silenceStart != -1)
                {
                    // End of silence
                    int silenceEnd = i / clip.channels;
                    int silenceDuration = silenceEnd - silenceStart;
                    int segmentDuration = silenceStart - lastSplitPoint;

                    // If silence is long enough and segment is long enough, mark as split point
                    if (silenceDuration >= minSilenceSamples && segmentDuration >= minSegmentSamples)
                    {
                        int splitPoint = silenceStart + silenceDuration / 2; // Middle of silence
                        splitPoints.Add(splitPoint);
                        lastSplitPoint = splitPoint;
                        Debug.Log($"  Found split at {splitPoint / (float)clip.frequency:F2}s (silence: {silenceDuration / (float)clip.frequency:F2}s)");
                    }

                    silenceStart = -1;
                }
            }

            splitPoints.Add(clip.samples); // Add end

            Debug.Log($"[AudioSplitter] Found {splitPoints.Count - 1} segments in {name}");

            // Create split clips
            for (int i = 0; i < splitPoints.Count - 1; i++)
            {
                int start = splitPoints[i];
                int end = splitPoints[i + 1];
                int length = end - start;

                // Extract segment data
                float[] segmentData = new float[length * clip.channels];
                System.Array.Copy(data, start * clip.channels, segmentData, 0, segmentData.Length);

                // Create new AudioClip
                string segmentName = $"{name}_{i + 1:D2}";
                AudioClip segmentClip = AudioClip.Create(segmentName, length, clip.channels, clip.frequency, false);
                segmentClip.SetData(segmentData, 0);

                // Save as WAV (Unity doesn't support saving MP3 directly)
                string outputPath = SplitOutputPath + segmentName + ".wav";
                SaveWav(outputPath, segmentClip);

                float duration = length / (float)clip.frequency;
                Debug.Log($"  Saved {segmentName}.wav ({duration:F2}s)");
            }
        }

        /// <summary>
        /// Saves an AudioClip as a WAV file.
        /// Based on Unity Wiki: http://wiki.unity3d.com/index.php/Save_AudioClip_to_WAV
        /// </summary>
        public static void SaveWav(string filepath, AudioClip clip)
        {
            // Get sample data
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);

            // Convert float samples to 16-bit PCM
            short[] intData = new short[samples.Length];
            byte[] bytesData = new byte[samples.Length * 2];

            int rescaleFactor = 32767; // Max value for 16-bit signed int

            for (int i = 0; i < samples.Length; i++)
            {
                intData[i] = (short)(samples[i] * rescaleFactor);
                byte[] byteArr = System.BitConverter.GetBytes(intData[i]);
                byteArr.CopyTo(bytesData, i * 2);
            }

            // Write WAV file
            using (FileStream stream = new FileStream(filepath, FileMode.Create))
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                int hz = clip.frequency;
                int channels = clip.channels;
                int samples_total = clip.samples;

                // RIFF header
                writer.Write("RIFF".ToCharArray());
                writer.Write(36 + bytesData.Length);
                writer.Write("WAVE".ToCharArray());

                // fmt chunk
                writer.Write("fmt ".ToCharArray());
                writer.Write(16); // chunk size
                writer.Write((ushort)1); // audio format (PCM)
                writer.Write((ushort)channels);
                writer.Write(hz);
                writer.Write(hz * channels * 2); // byte rate
                writer.Write((ushort)(channels * 2)); // block align
                writer.Write((ushort)16); // bits per sample

                // data chunk
                writer.Write("data".ToCharArray());
                writer.Write(bytesData.Length);
                writer.Write(bytesData);
            }
        }

        /// <summary>
        /// For manual splitting with specific timestamps (in seconds).
        /// </summary>
        [MenuItem("Tools/Orasyon/Split Voiceover Audio (Use Custom Timestamps)")]
        public static void SplitByCustomTimestamps()
        {
            Directory.CreateDirectory(SplitOutputPath.TrimEnd('/'));

            // Define your timestamps here - each array element is the START of a new segment
            var timestamps = new Dictionary<string, float[]>
            {
                // Example for Narrator (9.4s total) - adjust these based on your actual audio
                ["Narrator"] = new[] { 0f },
                
                // Example for lola (154s total) - adjust these based on your actual audio
                // These are just placeholders - you need to listen and find the actual split points
                ["lola"] = new[] { 0f, 10f, 20f, 30f, 40f, 50f, 60f, 70f, 80f, 90f, 100f, 110f, 120f, 130f, 140f },
                
                // Example for Apo (96s total)
                ["Apo"] = new[] { 0f, 10f, 20f, 30f, 40f, 50f, 60f, 70f, 80f, 90f }
            };

            foreach (var kvp in timestamps)
            {
                string name = kvp.Key;
                float[] times = kvp.Value;

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceOverPath + name + ".mp3");
                if (clip == null)
                {
                    Debug.LogWarning($"[AudioSplitter] Could not find {name}.mp3");
                    continue;
                }

                // Convert timestamps to sample indices
                List<int> samplePoints = times.Select(t => Mathf.RoundToInt(t * clip.frequency)).ToList();
                samplePoints.Add(clip.samples); // Add end

                // Load audio data
                float[] data = new float[clip.samples * clip.channels];
                clip.GetData(data, 0);

                Debug.Log($"[AudioSplitter] Splitting {name} into {samplePoints.Count - 1} segments");

                // Create segments
                for (int i = 0; i < samplePoints.Count - 1; i++)
                {
                    int start = samplePoints[i];
                    int end = samplePoints[i + 1];
                    int length = end - start;

                    float[] segmentData = new float[length * clip.channels];
                    System.Array.Copy(data, start * clip.channels, segmentData, 0, segmentData.Length);

                    string segmentName = $"{name}_{i + 1:D2}";
                    AudioClip segmentClip = AudioClip.Create(segmentName, length, clip.channels, clip.frequency, false);
                    segmentClip.SetData(segmentData, 0);

                    string outputPath = SplitOutputPath + segmentName + ".wav";
                    SaveWav(outputPath, segmentClip);

                    float duration = length / (float)clip.frequency;
                    Debug.Log($"  Saved {segmentName}.wav ({duration:F2}s, {times[i]:F1}s - {(i < times.Length - 1 ? times[i + 1] : clip.length):F1}s)");
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("[AudioSplitter] Custom timestamp splitting complete! Check " + SplitOutputPath);
        }
    }
}
