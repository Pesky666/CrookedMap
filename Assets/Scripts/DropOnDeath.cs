using UnityEngine;

[RequireComponent(typeof(EnemyBehaviour))]
public sealed class DropOnDeath : MonoBehaviour
{
    [Tooltip("Authored scene objects to reveal when this enemy dies. Keep them outside this enemy's hierarchy.")]
    [SerializeField] private GameObject[] drops;
    [SerializeField] private Vector2 dropOffset;

    private EnemyBehaviour enemy;

    private void Awake()
    {
        enemy = GetComponent<EnemyBehaviour>();
        foreach (var drop in drops)
            if (drop != null) drop.SetActive(false);
    }

    private void OnEnable()
    {
        if (enemy == null) enemy = GetComponent<EnemyBehaviour>();
        if (enemy != null) enemy.Died += RevealDrops;
    }

    private void OnDisable()
    {
        if (enemy != null) enemy.Died -= RevealDrops;
    }

    private void RevealDrops(EnemyBehaviour deadEnemy)
    {
        foreach (var drop in drops)
        {
            if (drop == null) continue;
            drop.transform.position = deadEnemy.transform.position + (Vector3)dropOffset;
            drop.SetActive(true);
        }
    }
}
