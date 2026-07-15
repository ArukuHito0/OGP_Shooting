using UnityEngine;

public enum MoveType
{
    Straight,
    Targetting,
    Homing,
}

[RequireComponent(typeof(CircleCollider2D))]
public class EnemyBullet : MonoBehaviour
{
    [Header("Move Setting")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private float moveSpeed = 5.0f;

    [Header("Damage Setting")]
    [SerializeField] private int damage = 10;

    private CircleCollider2D circleCollider;

    private Vector3 moveVector = Vector2.down;
    private Transform target = null;

    private float timer = 0;

    public void SetMoveVector(Vector3 vector)
    {
        moveVector = vector;
    }

    public void SetTarget(Transform target)
    {
        this.target = target;

        if (moveType == MoveType.Targetting)
        {
            moveVector = (target.position - transform.position).normalized;
        }
    }

    private void Awake()
    {
        circleCollider = GetComponent<CircleCollider2D>();

        circleCollider.isTrigger = true;
    }

    private void Update()
    {
        if (moveType == MoveType.Homing)
        {
            timer += Time.deltaTime;

            if (timer > 3f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void Move()
    {
        if (moveType == MoveType.Homing)
        {
            moveVector = (target.position - transform.position).normalized;
        }

        transform.position += moveVector * moveSpeed * Time.fixedDeltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.TryGetComponent(out PlayerScript player))
        {
            player.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    private void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}