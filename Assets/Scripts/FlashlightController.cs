
using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightController : MonoBehaviour
{
    [SerializeField] private Light flashlightBeam;

    private void Start()
    {
        flashlightBeam.enabled = false;
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            flashlightBeam.enabled = !flashlightBeam.enabled;
        }
    }
}
