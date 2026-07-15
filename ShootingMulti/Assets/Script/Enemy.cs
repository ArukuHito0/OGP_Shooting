using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;

/* 敵*/
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [Serializable]
    public class ShotData
    {
        public EnemyBullet bullet;
        public int bulletCnt = 1;
        public float shotRate = 1f;
        public float nextAttackInterbal = 1f;
    }

    public int m_life = 2;  // [0:2]の範囲.
    public int m_score = 0; // 撃破時に獲得できるスコア

    public float moveSpeed = 5.0f;

    [Header("Combat Settings")]
    [SerializeField] private List<ShotData> attackDatas;
    private int attackStep = 0;
    private int lastAttackStep = 0;
    private float lastAttackTime;

    [SerializeField]
    private GameObject explosionVFX;

    private Rigidbody2D rb2D;

    private float damageTimer = 0f;

    private void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();

        rb2D.freezeRotation = true;
        rb2D.gravityScale = 0;
        rb2D.freezeRotation = true;

        lastAttackStep = 0;

        if (attackDatas != null || attackDatas.Count != 0)
        {
            lastAttackTime = Time.time - attackDatas[0].nextAttackInterbal;
        }
    }

    private void Start()
    {
        StartCoroutine(Attack());
    }

    private void Update()
    {
        transform.position += Vector3.down * moveSpeed * Time.deltaTime;

        if (transform.position.y < -7)
        {
            Destroy(gameObject);
        }
    }

    private IEnumerator Attack()
    {
        while (true)
        {
            if (attackDatas == null || attackDatas.Count == 0) yield return null;

            if (Time.time - lastAttackTime > attackDatas[lastAttackStep].nextAttackInterbal)
            {
                yield return Shooting();

                lastAttackTime = Time.time;
                lastAttackStep = attackStep;
                attackStep = (attackStep + 1) % attackDatas.Count;
            }

            yield return null;
        }
    }

    private IEnumerator Shooting()
    {
        for (int i = 0; i < attackDatas[attackStep].bulletCnt; i++)
        {
            var bullet = Instantiate(attackDatas[attackStep].bullet, transform.position, Quaternion.identity);
            var target = GetNearestPlayer();
            if (target != null)
            {
                bullet.SetTarget(target);
            }

            yield return new WaitForSeconds(attackDatas[attackStep].shotRate);
        }
    }

    public void TakeDamage(int bulletId)
    {
        m_life--;

        Debug.Log($"ダメージを受けた：残りHP【{m_life}】");

        if (m_life <= 0)
        {
            ScoreManager.Instance.AddScore(m_score);

            Dead();
        }
    }

    private void Dead()
    {
        if (explosionVFX != null)
        {
            Instantiate(explosionVFX, transform.position, Quaternion.identity);
        }

        // 自分自身を削除.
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
