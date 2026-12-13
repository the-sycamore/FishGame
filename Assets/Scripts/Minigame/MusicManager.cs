using ManagedBass;
using SimpleFileBrowser;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public class MusicManager : MonoBehaviour
{
    List<SongData> songs = new List<SongData>();
    string libraryPath;
    int streamHandle = 0;
    [SerializeField] MusicAnalyzer musicAnalyzer;

    void Awake()
    {
        // write persistent library json path
        libraryPath = Path.Combine(Application.persistentDataPath, "song-library.json");

        // load existing songs
        if (File.Exists(libraryPath))
        {
            string json = File.ReadAllText(libraryPath);
            SongLibrary libraryData = JsonUtility.FromJson<SongLibrary>(json);

            if (libraryData?.songs != null)
                songs = libraryData.songs;
        }

        Debug.Log("Songs loaded: " + songs.Count);

        // init audio output library
        bool result = Bass.Init();
        if (!result)
        {
            Debug.Log(Bass.LastError);
        }
    }

    public void ImportMusic() {
        // set file type filters for music file imports
  
        FileBrowser.SetFilters(true, new FileBrowser.Filter("Music", ".mp3", ".wav", ".m4a"));

        // popup for selecting song 
        FileBrowser.ShowLoadDialog((paths) => { Debug.Log("Selected: " + paths[0]); OnFilesSelected(paths); },
        () => { Debug.Log( "Canceled" ); },
        FileBrowser.PickMode.Files, false, null, null, "Select Music", "Select" );

    }

    void OnFilesSelected(string[] filePaths)
    {
        // debug
        for (int i = 0; i < filePaths.Length; i++)
            Debug.Log(filePaths[i]);

        // stores first song's file path
        string filePath = filePaths[0];

        // build path in game's persistent data folder and copies it there
        string destinationPath = Path.Combine(Application.persistentDataPath, FileBrowserHelpers.GetFilename(filePath));
        FileBrowserHelpers.CopyFile(filePath, destinationPath);

        // dupe check only replaces file no new json entry
        string fileName = Path.GetFileName(destinationPath);

        if (songs.Exists(song =>
            string.Equals(song.fileName, fileName, System.StringComparison.OrdinalIgnoreCase)))
        {
            Debug.Log("Replaced existing song file: " + fileName);
            return;
        }

        // make a songdata object and add to the list of songs
        songs.Add(new SongData
        {
            title = Path.GetFileNameWithoutExtension(filePath),
            fileName = Path.GetFileName(destinationPath)
        });

        SaveLibrary();
       
        // debug
        Debug.Log("Added song: " + songs[songs.Count - 1].title);
        Debug.Log("Songs in library: " + songs.Count);

    }

    // when a song is selected to be played
    public void SongSelector() {

        // for now select the first song in a non empty list of songs 
        // create its file path
        // main logic worked on is here
        if(songs.Count > 0) {

            SongData songSelected = songs[0];
            string audioFilePath = Path.Combine(Application.persistentDataPath, songSelected.fileName);
            Debug.Log(audioFilePath);
            Debug.Log(File.Exists(audioFilePath));
            float bpm = musicAnalyzer.AnalyzeSong(audioFilePath, out List<float> timestamps);

            if (bpm > 0)
            {
                songSelected.bpm = bpm;
                songSelected.timestamps = timestamps;
                SaveLibrary();
            }

            SongPlayer(audioFilePath);
            

        } else {
            return;
        }

    }

    // plays the song
    void SongPlayer(string audioFilePath) {

        // close stream if prev song still playing
        if (streamHandle != 0) Bass.StreamFree(streamHandle);

        // open the file
        streamHandle = Bass.CreateStream(audioFilePath);
        if (streamHandle == 0) {
            Debug.Log(Bass.LastError);
            return;
        }

        // play the file
        Bass.ChannelPlay(streamHandle);

        
    }

    // stop the stream and destroy 
    void OnDestroy()
    {
        if (streamHandle != 0)
            Bass.StreamFree(streamHandle);

        Bass.Free();
    }

    void SaveLibrary()
    {
        // attaches song list to lib data
        SongLibrary libraryData = new SongLibrary { songs = songs };

        // save the updated list
        string json = JsonUtility.ToJson(libraryData);
        File.WriteAllText(libraryPath, json);
    }
}
