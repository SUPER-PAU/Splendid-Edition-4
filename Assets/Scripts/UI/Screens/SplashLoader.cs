// SplashLoader.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.UI;
using System.Collections;

public class SplashLoader : MonoBehaviour
{
    public float delay = 2f;
    

    private void Start()
    {
        StartCoroutine(ProceedAfterIntro());
    }


    private IEnumerator ProceedAfterIntro()
    {
        // introImage.gameObject.SetActive(false);
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene("MainMenu");
    }
}