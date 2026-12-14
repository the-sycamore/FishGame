using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using ManagedBass;

public class MiniGameManager : MonoBehaviour
{
    public float outerCircleDeviance;
    public float innerCircleDiameter;
    public float outerCircleDiameter;

    public GameObject outerCircle;
    public GameObject innerCircle;

    bool isGameStart = false;

    GameObject outerCircleObject;
    GameObject innerCircleObject;

    InputAction interactAction;

    public Vector3 circleShrinkSpeed = new Vector3(1,1,0);

    Dictionary<float, string> sexyDict = new Dictionary<float, string>
    {
        {0.1f, "perfect"},
        {0.4f, "good"},
        {0.6f, "close!"},
        {1000.0f, "try again next time!"}
    };

    // for the music part of the game
    List<float> beatTimestamps;
    int songStreamHandle;
    int nextBeatIndex;
    bool circleSpawn;
    float activeBeatTime;
    double songTimeSeconds;
    public float lateWindowSeconds = 0.2f;
    public int beatsPerCircle = 4;

    [SerializeField] private GameObject rewardPopup;


    void StartGame()
    {

        outerCircleObject = Instantiate(outerCircle, Vector3.zero, Quaternion.identity);
        innerCircleObject = Instantiate(innerCircle, Vector3.zero, Quaternion.identity);
        innerCircleObject.transform.localScale *= innerCircleDiameter;
        outerCircleObject.transform.localScale = innerCircleObject.transform.localScale + circleShrinkSpeed * 1f;
        isGameStart = true;


    }

    public void CircleScheduler(List<float> timestamps, int streamHandle) {
        
        beatTimestamps = timestamps;
        songStreamHandle = streamHandle;
        nextBeatIndex = 0;
        circleSpawn = false;

    }



    void EndGame()
    {

        isGameStart = false;

        Destroy(outerCircleObject);
        Destroy(innerCircleObject);

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        interactAction = InputSystem.actions.FindAction("Interact");
        
    }

    public void CloseReward()
    {
        rewardPopup.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {

        if (songStreamHandle != 0)
        {
            // checks if song stopped
            if (Bass.ChannelIsActive(songStreamHandle) == PlaybackState.Stopped)
            {
                if (isGameStart)
                    EndGame(); // remove any circle still on screen

                songStreamHandle = 0; // prevents this block running every frame
                Debug.Log("Song ended");

                rewardPopup.SetActive(true);

                return;
            }

            long positionBytes = Bass.ChannelGetPosition(songStreamHandle);

            if (positionBytes >= 0)
            {
                songTimeSeconds = Bass.ChannelBytes2Seconds(songStreamHandle, positionBytes);

                if (beatTimestamps != null && nextBeatIndex < beatTimestamps.Count)
                {
                    float beatTime = beatTimestamps[nextBeatIndex];

                    if (!circleSpawn && !isGameStart && songTimeSeconds >= beatTime - 1f && songTimeSeconds < beatTime)
                    {
                        activeBeatTime = beatTime;
                        StartGame();
                        circleSpawn = true;
                    }

                    if (songTimeSeconds >= beatTime)
                    {
                        nextBeatIndex += Mathf.Max(1, beatsPerCircle);
                        circleSpawn = false;
                    }
                }
            }
        }

        bool ifInteract = interactAction.WasPressedThisFrame();

        if (isGameStart)
        {
            outerCircleObject.transform.localScale = innerCircleObject.transform.localScale + circleShrinkSpeed * (float)(activeBeatTime - songTimeSeconds);
            if (songTimeSeconds > activeBeatTime + lateWindowSeconds)
            {
                print("try again next time!");
                EndGame();
            } else if (ifInteract){
                float distance = Mathf.Abs(outerCircleObject.transform.localScale.x - innerCircleObject.transform.localScale.x);
                foreach(float key in sexyDict.Keys)
                {
                    if (distance < key){
                        print(sexyDict[key]);
                        EndGame();
                        break; 
                    }
                }
            }
        }
    }
}
