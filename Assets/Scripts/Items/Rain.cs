using System.Collections;
using UnityEngine;

public class Rain : MonoBehaviour
{
    private Transform playerTransform;
    
    void Start()
    {
        StartCoroutine(FindPlayerCoroutine());
    }

    IEnumerator FindPlayerCoroutine()
    {
        while (playerTransform == null)
        {
            var players = FindObjectsByType<ThirdPersonShooterController>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            if (players != null)
            {
                foreach (var shooter in players)
                {
                    if (shooter.npo != null && shooter.npo.IsOwner)
                    {
                        playerTransform = shooter.transform;
                        transform.SetParent(shooter.transform, false);
                        transform.position = new Vector3(shooter.transform.position.x, shooter.transform.position.y + 20f, shooter.transform.position.z);
                        
                        yield return null;
                    }
                }
            }
            Debug.Log("FindPlayerCoroutine continues");
            yield return new WaitForSeconds(0.5f);
        }
    }
}
