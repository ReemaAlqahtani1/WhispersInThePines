using UnityEngine;

public class EscapeZone : MonoBehaviour
{
    [SerializeField] private GameFlowManager gameFlow;
    [SerializeField] private Transform player;
    [SerializeField] private float radius = 4f;

    private bool done;

    private void Start()
    {
        if (gameFlow == null) gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (gameFlow == null) Debug.LogError("EscapeZone: GameFlowManager not found.");
        if (player == null) Debug.LogError("EscapeZone: Player not found (assign it or tag the Detective as Player).");
    }

    private void Update()
    {
        if (done || gameFlow == null || player == null) return;

        Vector3 a = player.position;
        Vector3 b = transform.position;
        a.y = 0f;
        b.y = 0f;

        if (Vector3.Distance(a, b) <= radius && gameFlow.TryCompleteAtCar())
        {
            done = true;
            Debug.Log("EscapeZone: Player reached Nora's car - ending.");
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0.4f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}