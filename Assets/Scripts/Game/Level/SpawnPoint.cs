using System.Collections;
using UnityEngine;

public class EnemySpawnPoint : MonoBehaviour
{
    public float activationRadius = 50f; // игрок должен быть рядом
    public bool used = false;

    public void Activate()
    {
        used = true;
        StartCoroutine(SpawnTimeOutRoutine());
    }

    private IEnumerator SpawnTimeOutRoutine()
    {
        yield return new WaitForSeconds(30f);
        used = false;
    }
}