using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using static UnityEngine.GraphicsBuffer;

/* ìG*/
[RequireComponent(typeof(Rigidbody2D))]
public class Boss : MonoBehaviour
{
    [Serializable]
    public class ShotData
    {
        public EnemyBullet bullet;
        public float[] shotAngles;

        public int bulletCnt = 1;
        public float shotRate = 1f;
        public float nextAttackInterbal = 1f;
    }

    public int maxHealth = 5;
    private int currentHealth = 2; 
    public int m_score = 0; // åÇîjéûÇ…älìæÇ≈Ç´ÇÈÉXÉRÉA

    public float moveSpeed = 5.0f;

    [Header("Combat Settings")]
    [SerializeField] private List<ShotData> firstFormAttackFlow;
    [SerializeField] private List<ShotData> secondFormAttackFlow;
    private int attackStep = 0;
    private float lastAttackTime;
    private float attackInterbal;

    [SerializeField]
    private GameObject explosionVFX;

    private Rigidbody2D rb2D;

    private float damageTimer = 0f;

    private List<ShotData> AttackFlow => currentHealth > maxHealth * 0.5f ? firstFormAttackFlow : secondFormAttackFlow;

    public static bool isDefeated = false;

    private void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();

        rb2D.freezeRotation = true;
        rb2D.gravityScale = 0;
        rb2D.freezeRotation = true;

        if (AttackFlow != null || AttackFlow.Count != 0)
        {
            lastAttackTime = Time.time - AttackFlow[0].nextAttackInterbal;
        }

        currentHealth = maxHealth;
    }

    private void Start()
    {
        StartCoroutine(Movement());
        StartCoroutine(Attack());
    }

    private IEnumerator Movement()
    {
        float[] x = new float[4];
        x[0] = 0;
        x[1] = 4;
        x[2] = 0;
        x[3] = -4;

        int idx = 0;

        yield return MoveTowardsY(2.7f);

        while (true)
        {
            yield return MoveTowardsX(x[idx]);

            idx = (idx + 1) % x.Length;

            yield return new WaitForSeconds(5);
        }
    }

    private IEnumerator MoveTowardsX(float targetX)
    {
        while (!Mathf.Approximately(transform.position.x, targetX))
        {
            transform.position = Vector3.MoveTowards(
            transform.position,
            new Vector3(targetX, transform.position.y, transform.position.z),
            moveSpeed * Time.deltaTime
            );

            yield return null;
        }
    }

    private IEnumerator MoveTowardsY(float targetY)
    {
        while (!Mathf.Approximately(transform.position.y, targetY))
        {
            transform.position = Vector3.MoveTowards(
            transform.position,
            new Vector3(transform.position.x, targetY, transform.position.z),
            moveSpeed * Time.deltaTime
            );

            yield return null;
        }
    }

    private IEnumerator Attack()
    {
        while (true)
        {
            if (AttackFlow != null && AttackFlow.Count > 0)
            {
                if (Time.time - lastAttackTime > attackInterbal)
                {
                    yield return Shooting();

                    lastAttackTime = Time.time;
                    attackInterbal = AttackFlow[attackStep].nextAttackInterbal;
                    attackStep = (attackStep + 1) % AttackFlow.Count;
                }

                yield return null;
            }
        }
    }

    private IEnumerator Shooting()
    {
        for (int i = 0; i < AttackFlow[attackStep].bulletCnt; i++)
        {
            var bullet = Instantiate(AttackFlow[attackStep].bullet, transform.position, Quaternion.identity);

            if (AttackFlow[attackStep].shotAngles.Length > 0)
            {
                float rad = (-90 + AttackFlow[attackStep].shotAngles[i]) * Mathf.Deg2Rad;
                Vector3 vec = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0);
                bullet.SetMoveVector(vec);
            }

            var target = GetNearestPlayer();
            if (target != null)
            {
                bullet.SetTarget(target);
            }

            yield return new WaitForSeconds(AttackFlow[attackStep].shotRate);
        }
    }

    public void TakeDamage(int bulletId)
    {
        currentHealth--;

        Debug.Log($"É_ÉÅÅ[ÉWÇéÛÇØÇΩÅFécÇËHPÅy{currentHealth}Åz");

        if (currentHealth <= 0)
        {
            ScoreUtil.AddScore(m_score);

            Dead();
        }
    }

    private void Dead()
    {
        if (explosionVFX != null)
        {
            Instantiate(explosionVFX, transform.position, Quaternion.identity);
        }

        isDefeated = true;

        // é©ï™é©êgÇçÌèú.
        Destroy(gameObject);
    }

    private Transform GetNearestPlayer()
    {
        if (PlayerScript.players.Count == 0)
        {
            return null;
        }

        if (PlayerScript.players.Count == 1)
        {
            return PlayerScript.players[0].transform;
        }

        var player1distance = (PlayerScript.players[0].gameObject.transform.position - transform.position).sqrMagnitude;
        var player2distance = (PlayerScript.players[1].gameObject.transform.position - transform.position).sqrMagnitude;

        return player1distance > player2distance ? PlayerScript.players[1].transform : PlayerScript.players[0].transform;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out PlayerScript player))
        {
            damageTimer += Time.deltaTime;

            if (damageTimer > 1)
            {
                player.TakeDamage(5);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out PlayerScript player))
        {
            damageTimer = 0;
        }
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}
