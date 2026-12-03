using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MissionUIManager : MonoBehaviour
{
    public static MissionUIManager Instance { get; private set; }

    [System.Serializable]
    public class MissionVisual
    {
        public string id;
        public string title;
        public Sprite icon;
        public MissionType type;
    }

    [Header("Mission UI")]
    [SerializeField] private Transform mainMissionsRoot;
    [SerializeField] private Transform additionalMissionsRoot;
    
    [SerializeField] private GameObject mainMissionsTitle;
    [SerializeField] private GameObject additionalMissionsTitle;

    [SerializeField] private MissionUIItem missionPrefab;

    [Header("Visuals")]
    [SerializeField] private List<MissionVisual> missionVisuals;

    private readonly Dictionary<string, MissionUIItem> activeMissions = new();


    void Awake()
    {
        mainMissionsTitle.SetActive(false);
        additionalMissionsTitle.SetActive(false);
    }
    
    public void Initialize()
    {
        Instance = this;
    }

    public void UpdateMission(
        string missionId,
        int currentProgress,
        int requiredProgress)
    {
        MissionVisual visual = missionVisuals.Find(
            x => x.id == missionId
        );

        if (visual == null)
            return;
        
        var curTitle = visual.type == MissionType.Main ? mainMissionsTitle : additionalMissionsTitle;
        Transform parent = visual.type == MissionType.Main ? mainMissionsRoot : additionalMissionsRoot;
        
        if (!activeMissions.TryGetValue(
                missionId,
                out MissionUIItem item))
        {
            item = Instantiate(
                missionPrefab,
                parent
            );

            item.Initialize(
                missionId,
                visual.title,
                visual.icon,
                currentProgress,
                requiredProgress
            );

            activeMissions.Add(
                missionId,
                item
            );

            StartCoroutine(EnableCategoryTitle(curTitle));

            return;
        }
        
        if (currentProgress >= requiredProgress)
        {
            if (parent.childCount <= 1)
            {
                curTitle.SetActive(false);
            }
            if (item != null)
                item.Complete();
            return;
        }

        item.UpdateProgress(
            currentProgress,
            requiredProgress
        );
    }

    private IEnumerator EnableCategoryTitle(GameObject title)
    {
        title.gameObject.SetActive(false);
        yield return null;
        title.gameObject.SetActive(true);
    }
}