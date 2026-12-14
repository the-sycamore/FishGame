using System;
using System.Collections.Generic;

[Serializable]
public class SongData
{
    public string title;
    public string fileName;
    public float bpm;
    public List<float> timestamps; 
}
