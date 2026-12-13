using ManagedBass;
using ManagedBass.Fx;
using UnityEngine;

public class MusicAnalyzer : MonoBehaviour
{
    public float AnalyzeSong(string audioFilePath) {

        // get song without playing it 
        int handle = Bass.CreateStream(audioFilePath, Flags: BassFlags.Decode);
        if (handle == 0){
            Debug.Log(Bass.LastError);
            return -1f;
        }

        bool bpmAnalysisStart = false;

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


            Debug.Log("BPM: " + bpm);
            return bpm;

        } finally {

            // release stream and analysis
            if (bpmAnalysisStart) BassFx.BPMFree(handle);

            Bass.StreamFree(handle);

        }

    }
}
