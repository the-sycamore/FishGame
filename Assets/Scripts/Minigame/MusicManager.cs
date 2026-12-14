using ManagedBass;
using SimpleFileBrowser;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class MusicManager : MonoBehaviour
{
    List<SongData> songs = new List<SongData>();
    string libraryPath;
    int streamHandle = 0;
    [SerializeField] MusicAnalyzer musicAnalyzer;
    [SerializeField] MiniGameManager miniGameManager;

    [SerializeField] private GameObject songRowPrefab;
    [SerializeField] private Transform songListContent;
    [SerializeField] private ToggleGroup songToggleGroup;
    [SerializeField] private GameObject songSelectPopup;


    SongData selectedSong;

    void Awake()
    {
        // write persistent library json path
        libraryPath = Path.Combine(Application.persistentDataPath, "song-library.json");

        // load existing songs
        if (File.Exists(libraryPath))
        {
            string json = File.ReadAllText(libraryPath);
            SongLibrary libraryData = JsonUtility.FromJson<SongLibrary>(json);

            if (libraryData != null && libraryData.songs != null) {
                songs = libraryData.songs;
            }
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

        // check if entry already exists in library
        SongData song = songs.Find(existingSong =>
        string.Equals(
               existingSong.fileName,
               fileName,
               System.StringComparison.OrdinalIgnoreCase
            ));

        // make a songdata object and add to the list of songs
        if (song == null)
        {
            song = new SongData
            {
                title = Path.GetFileNameWithoutExtension(filePath),
                fileName = Path.GetFileName(destinationPath)
            };

            songs.Add(song);
        }

        // get bpm and beat timestamps
        float bpm = musicAnalyzer.AnalyzeSong(destinationPath, out List<float> timestamps);
        
        if (bpm > 0)
        {
            song.bpm = bpm;
            song.timestamps = timestamps;
            
        } else {
            song.bpm = 0;
            song.timestamps = new List<float>();
        }

        SaveLibrary();

        // debug
        Debug.Log("Added song: " + song.title);
        Debug.Log("Songs in library: " + songs.Count);

    }

    // when a song is selected to be played
    public void SongSelector() {

        // destroy all game obj from last open
        foreach (Transform child in songListContent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }


        if (songs.Count > 0) {

            songSelectPopup.SetActive(true);

            // make a row in the selector UI for each song in lib
            foreach (SongData song in songs)
            {
                GameObject row = Instantiate(songRowPrefab, songListContent);

                row.GetComponentInChildren<Text>().text = song.title;

                Toggle toggle = row.GetComponent<Toggle>();
                toggle.group = songToggleGroup;
                toggle.isOn = selectedSong != null && song.fileName == selectedSong.fileName;

                toggle.onValueChanged.AddListener(isOn =>
                {
                    if (isOn) selectedSong = song;
                });
            }
        }
        else {
            Debug.Log("Import a song before selecting one.");
            return;
        }

    }

    public void CloseSongSelector()
    {
        songSelectPopup.SetActive(false);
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

    // start the music with the game (calls song player)
    public void StartMusic() {
        if (selectedSong == null)
        {
            Debug.Log("Select a song first.");
            return;
        }

        string audioFilePath = Path.Combine(Application.persistentDataPath, selectedSong.fileName);
        Debug.Log(audioFilePath);
        Debug.Log(File.Exists(audioFilePath));

        if (!File.Exists(audioFilePath))
        {
            Debug.Log("Song file is missing: " + audioFilePath);
            return;
        }

        SongPlayer(audioFilePath);
        miniGameManager.CircleScheduler(selectedSong.timestamps, streamHandle);


    }
}
