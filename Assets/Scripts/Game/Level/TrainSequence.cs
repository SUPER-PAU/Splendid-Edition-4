using UnityEngine;

public class TrainSequence : MonoBehaviour
{
    [SerializeField] ContiniousEnemySpawnZone spawnZone;
    [SerializeField] StoryLocationTrigger locationTrigger;

    public void EnableSpawn()
    {
        spawnZone.StartSpawning();
        
        MusicManager.Instance.PlayPhase(MusicManager.Phase.Boss);
        
    }

    public void DisableSpawn()
    {
        spawnZone.StopSpawning();
    }
    
    public void StopMusic()
    {
        MusicManager.Instance.StopBossMusic();
        locationTrigger.StartStoryEvent();
    }
}
