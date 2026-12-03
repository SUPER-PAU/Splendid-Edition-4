using System.Collections.Generic;
using UnityEngine;

public class Door : MonoBehaviour
{
    Animator animator;
    
    public List<Collider> colliders;
    
    public string animationName;
    
    AudioSource audioSource;
    [SerializeField] AudioClip doorSound;
    

    void Start()
    {
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (animator.GetBool(animationName).Equals(false))
            PlaySound();
        animator.SetBool(animationName, true);
        if (!colliders.Contains(other))
        {
            colliders.Add(other);
        }
        
    }

    void OnTriggerExit(Collider other)
    {
        if (colliders.Contains(other))
        {
            colliders.Remove(other);
        }
        if (colliders.Count == 0)
        {
            animator.SetBool(animationName, false);
            PlaySound();
        }
    }

    void PlaySound()
    {
        audioSource.PlayOneShot(doorSound);
    }
}
