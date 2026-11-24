
using UnityEngine;
using System.Collections;

public class MoveObjectController : MonoBehaviour
{
    public float reachRange = 3.5f;

    public AudioClip openDoorSound;
    public AudioClip closeDoorSound;

    private Animator anim;
    private Camera fpsCam;
    private GameObject player;
    private AudioSource audioSource;

    private const string animBoolName = "isOpen_Obj_";

    private bool playerEntered;
    private bool showInteractMsg;
    private GUIStyle guiStyle;
    private string msg;

    private int rayLayerMask;

    void Start()
    {
        // Find the player
        player = GameObject.FindGameObjectWithTag("Player");

        // Get the main camera
        fpsCam = Camera.main;

        if (fpsCam == null)
        {
            Debug.LogError("A camera tagged 'MainCamera' is missing.");
        }

        // Get Animator
        anim = GetComponent<Animator>();

        if (anim != null)
        {
            anim.enabled = false;
        }
        else
        {
            Debug.LogError("Animator component is missing!");
        }

        // Get Audio Source
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            // Older cabin prefabs may not contain an audio source.
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 12f;
        }

        // Layer used for interactable objects
        int iRayLayer = LayerMask.NameToLayer("InteractRaycast");

        if (iRayLayer != -1)
        {
            rayLayerMask = 1 << iRayLayer;
        }
        else
        {
            Debug.LogError("InteractRaycast layer does not exist!");
        }

        // Setup GUI
        setupGui();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == player)
        {
            playerEntered = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.gameObject == player)
        {
            playerEntered = false;
            showInteractMsg = false;
        }
    }

    void Update()
    {
        if (!playerEntered || fpsCam == null || anim == null)
            return;

        // Center of the camera viewport
        Vector3 rayOrigin = fpsCam.ViewportToWorldPoint(
            new Vector3(0.5f, 0.5f, 0f)
        );

        RaycastHit hit;

        if (Physics.Raycast(
            rayOrigin,
            fpsCam.transform.forward,
            out hit,
            reachRange,
            rayLayerMask))
        {
            MoveableObject moveableObject = null;

            if (!isEqualToParent(hit.collider, out moveableObject))
            {
                showInteractMsg = false;
                return;
            }

            if (moveableObject != null)
            {
                showInteractMsg = true;

                string animBoolNameNum =
                    animBoolName + moveableObject.objectNumber.ToString();

                bool isOpen = anim.GetBool(animBoolNameNum);

                msg = getGuiMsg(isOpen);

                if (Input.GetKeyUp(KeyCode.E) ||
                    Input.GetButtonDown("Fire1"))
                {
                    anim.enabled = true;

                    anim.SetBool(animBoolNameNum, !isOpen);

                    msg = getGuiMsg(!isOpen);

                    // Play the correct door sound
                    if (audioSource != null)
                    {
                        AudioClip selectedSound =
                            isOpen ? closeDoorSound : openDoorSound;

                        if (selectedSound != null)
                        {
                            audioSource.PlayOneShot(selectedSound);
                        }
                    }
                }
            }
        }
        else
        {
            showInteractMsg = false;
        }
    }

    private bool isEqualToParent(
        Collider other,
        out MoveableObject draw)
    {
        draw = null;
        bool rtnVal = false;

        try
        {
            int maxWalk = 6;

            draw = other.GetComponent<MoveableObject>();

            GameObject currentGO = other.gameObject;

            for (int i = 0; i < maxWalk; i++)
            {
                if (currentGO.Equals(this.gameObject))
                {
                    rtnVal = true;

                    if (draw == null)
                    {
                        draw = currentGO.GetComponentInParent<MoveableObject>();
                    }

                    break;
                }

                if (currentGO.transform.parent != null)
                {
                    currentGO = currentGO.transform.parent.gameObject;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.Log(e.Message);
        }

        return rtnVal;
    }

    // GUI Configuration
    private void setupGui()
    {
        guiStyle = new GUIStyle();

        guiStyle.fontSize = 16;
        guiStyle.fontStyle = FontStyle.Bold;
        guiStyle.normal.textColor = Color.white;

        msg = "Press E/Fire1 to Open";
    }

    private string getGuiMsg(bool isOpen)
    {
        if (isOpen)
        {
            return "Press E/Fire1 to Close";
        }
        else
        {
            return "Press E/Fire1 to Open";
        }
    }

    void OnGUI()
    {
        if (showInteractMsg)
        {
            GUI.Label(
                new Rect(50, Screen.height - 50, 200, 50),
                msg,
                guiStyle
            );
        }
    }
}
