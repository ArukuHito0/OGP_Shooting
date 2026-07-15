using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class BulletScript : MonoBehaviour {
    int m_playerId;
    //
    public float moveSpeed = 4.0f;

    private Rigidbody2D rb2D;
    private CapsuleCollider2D capsuleCollider;

    private void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        capsuleCollider = GetComponent<CapsuleCollider2D>();

        rb2D.freezeRotation = true;
        rb2D.gravityScale = 0;
        capsuleCollider.isTrigger = true;
    }

    // Use this for initialization
    void Start()
	{
        rb2D.velocity = moveSpeed * Vector3.up;
	}

	public void SetPlayerId(int id)
	{
        m_playerId = id;
	}

	public int GetPlayerId()
	{
        return m_playerId;
	}

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.TryGetComponent(out Enemy enemy))
        {
            enemy.TakeDamage(m_playerId);
            Destroy(this.gameObject);
        }

        if (collision.gameObject.TryGetComponent(out Boss boss))
        {
            boss.TakeDamage(m_playerId);
            Destroy(this.gameObject);
        }
    }

    private void OnBecameInvisible()
    {
        Destroy(this.gameObject);
    }
}
