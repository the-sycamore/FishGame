using ManagedBass;
using ManagedBass.Fx;
using System.Collections.Generic;
using UnityEngine;

public class MusicAnalyzer : MonoBehaviour
{
    public float AnalyzeSong(string audioFilePath, out List<float> timestamps) {

        // beat times list
        List<float> detectedTimestamps = new List<float>();
        timestamps = detectedTimestamps;

        // get song without playing it 
        int handle = Bass.CreateStream(audioFilePath, Flags: BassFlags.Decode);
        if (handle == 0){
            Debug.Log(Bass.LastError);
            return -1f;
        }

        bool bpmAnalysisStart = false;
        bool beatAnalysisStart = false;

        // caluclate length of song
        try
        {
            long lengthBytes = Bass.ChannelGetLength(handle);
            if (lengthBytes < 0) return -1f;
            double lengthSeconds = Bass.ChannelBytes2Seconds(handle, lengthBytes);
            if (lengthSeconds <= 0) return -1f;

            // calculate bpm of song
            bpmAnalysisStart = true;
            float bpm = BassFx.BPMDecodeGet(handle, 0, lengthSeconds, 0, BassFlags.Default, null);
            if (bpm <= 0) return -1f;

            // get beats
            beatAnalysisStart = true;
            bool beatsFound = BassFx.BPMBeatDecodeGet(handle, 0, lengthSeconds, BassFlags.Default, (channel, beatPosition, user) => { detectedTimestamps.Add((float)beatPosition); });

            if (!beatsFound) {
                Debug.Log(Bass.LastError);
                return -1f;
            }

            Debug.Log("Detected beats: " + timestamps.Count);

            Debug.Log("BPM: " + bpm);
            return bpm;

        } finally {

            // release stream and analysis
            if (bpmAnalysisStart) BassFx.BPMFree(handle);
            if (beatAnalysisStart) BassFx.BPMBeatFree(handle);
            Bass.StreamFree(handle);

        }

    }
}
