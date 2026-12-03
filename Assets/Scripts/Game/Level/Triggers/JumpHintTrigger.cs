using UnityEngine;

public class JumpHintTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        var shooter = other.GetComponent<ThirdPersonShooterController>();
        if  (shooter != null && shooter.npo.IsOwner)
            HintManager.Instance.ShowHint(HintManager.HintType.Jump);
    }
}
