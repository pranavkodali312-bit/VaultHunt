using UnityEngine;
using UnityEngine.UI;

// Shows whether the Image Target is currently tracked: green = found, red = lost.
// OnFound / OnLost are hooked to the ImageTarget's Default Observer Event Handler.
public class TargetStatus : MonoBehaviour
{
    public Image statusLight;

    void Start()
    {
        OnLost();
    }

    public void OnFound()
    {
        statusLight.color = Color.green;
    }

    public void OnLost()
    {
        statusLight.color = Color.red;
    }
}
