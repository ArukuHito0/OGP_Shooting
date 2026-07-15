using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class PlayerScript : MonoBehaviour
{
    public static List<PlayerScript> players { get; private set; } = new List<PlayerScript>();

    [Header("Shooting Settings")]
    [SerializeField] private float shotCoolTime = 0.1f; // 射撃のクールタイム
    [SerializeField] private GameObject m_bulletPrefab; // 発射できるボール

    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;       // 最大HP
    [SerializeField] private int currentHealth;         // 現在のHP
    [SerializeField] private int reviveCost = 1000;  // 復活時に消費するスコア
    [SerializeField] private int healCost = 300;   // 回復時に消費するスコア
    [SerializeField] private float healPer = 0.5f;        // 回復する量
    [SerializeField] private float healCoolTime = 5;

    [Header("Barrier Settings")]
    [SerializeField] private GameObject barrierObj;
    [SerializeField] private float barrierTime;
    private bool isBarrier = false;

    [Header("Move Settings")]
    public float defaultMoveSpeed = 3.0f;
    public float slowMoveSpeed = 1.5f;
    public Vector3 minMovablePos = new Vector2(-6f, -4.3f);
    public Vector3 maxMovablePos = new Vector2(6f, 4.3f);

    private bool CanHeal => ScoreUtil.GetScore() > healCost 
        && currentHealth < maxHealth 
        && Time.time - lastHealTime > healCoolTime;

    private float lastHealTime;

    float lastShotTime;           //最後に発射した時間.
    int m_id = 0;               //サーバー/クライアントの判定用.

    Vector3 inputVector = Vector3.zero;
    private float moveSpeed;

    private Rigidbody2D rb2D;
    private CircleCollider2D circleCollider;
    private PlayerInfo m_playerInfo;
    private InputManager m_inputManager;

    [Header("UI")]
    [SerializeField] private Image healthBar;
    [SerializeField] private Image healthBackBar;
    [SerializeField] private float delayTime;
    [SerializeField] private float followSpeed;

    private Coroutine activeCoroutine = null;
    private Coroutine activeBarrier = null;

    private void OnEnable()
    {
        players.Add(this);
        barrierObj.SetActive(false);
    }

    private void OnDisable()
    {
        players.Remove(this);
    }

    private void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        circleCollider = GetComponent<CircleCollider2D>();

        rb2D.freezeRotation = true;
        rb2D.gravityScale = 0;
    }

    // Use this for initialization
    void Start()
    {
        m_playerInfo = PlayerInfo.GetInstance();
        m_inputManager = GameObject.Find("InputManager").GetComponent<InputManager>();
        lastShotTime = Time.time - shotCoolTime;
        lastHealTime = Time.time - healCoolTime;
        currentHealth = maxHealth;
        healthBar.fillAmount = 1;
        healthBackBar.fillAmount = 1;
        barrierObj.SetActive(false);
    }

    private void Update()
    {
        MouseData data = m_inputManager.GetMouseData(m_id);

        // 上キー入力
        if (data.upKeyPressed)
            inputVector.y = 1;

        // 下キー入力
        if (data.downKeyPressed)
            inputVector.y = -1;

        // 左キー入力
        if (data.leftKeyPressed)
            inputVector.x = -1;

        // 右キー入力
        if (data.rightKeyPressed)
            inputVector.x = 1;

        // 上、下キー入力がどちらも無い場合、yのベクトルを0
        if (!data.upKeyPressed && !data.downKeyPressed)
        {
            inputVector.y = 0;
        }
        // 左、右キー入力がどちらも無い場合、xのベクトルを0
        if (!data.leftKeyPressed && !data.rightKeyPressed)
        {
            inputVector.x = 0;
        }

        if (data.mouseButtonLeft)
        {
            ShotBullet();
        }

        if (data.mouseButtonRight)
        {
            if (CanHeal)
            {
                ScoreUtil.RemoveScore(healCost);
                Heal(Mathf.CeilToInt(maxHealth * healPer));
                lastHealTime = Time.time;
            }
        }

        moveSpeed = data.leftShiftKeyPerformed ? slowMoveSpeed : defaultMoveSpeed;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Move();
    }

    /// <summary>
    /// 移動
    /// </summary>
    private void Move()
    {
        // 移動させる.
        Vector3 pos = transform.position;

        pos += inputVector * moveSpeed * Time.fixedDeltaTime;

        pos.x = Mathf.Clamp(pos.x, minMovablePos.x, maxMovablePos.x);
        pos.y = Mathf.Clamp(pos.y, minMovablePos.y, maxMovablePos.y);

        // 移動後の位置を再設定する.
        transform.position = pos;
    }

    private void ShotBullet()
    {
        if (Time.time - lastShotTime > shotCoolTime)
        {
            GameObject ball = Instantiate(m_bulletPrefab, transform.position + transform.up * 0.8f, transform.rotation) as GameObject;
            ball.GetComponent<BulletScript>().SetPlayerId(m_id);
            lastShotTime = Time.time;
        }
    }

    public void TakeDamage(int damage)
    {
        if (isBarrier) return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        healthBar.fillAmount = (float)currentHealth / (float)maxHealth;

        StartFillCoroutine(healthBackBar, healthBar);

        if (currentHealth <= 0)
        {
            if (ScoreUtil.GetScore() >= reviveCost)
            {
                ScoreUtil.RemoveScore(reviveCost);
                StartUpBarrier();
                Heal(maxHealth);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        healthBackBar.fillAmount = (float)currentHealth / (float)maxHealth;

        StartFillCoroutine(healthBar, healthBackBar);
    }

    private void StartFillCoroutine(Image targetBar, Image followBar)
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        activeCoroutine = StartCoroutine(HealthBarFill(targetBar, followBar));
    }

    private IEnumerator HealthBarFill(Image targetBar, Image followBar)
    {
        float timer = 0;

        while (!Mathf.Approximately(targetBar.fillAmount, followBar.fillAmount))
        {
            timer += Time.deltaTime;

            if (timer >= delayTime)
            {
                targetBar.fillAmount = Mathf.Lerp(
                    targetBar.fillAmount,
                    followBar.fillAmount,
                    followSpeed * Time.deltaTime
                    );
            }

            yield return null;
        }

        activeCoroutine = null;
    }

    private void StartUpBarrier()
    {
        if (activeBarrier != null)
        {
            StopCoroutine(activeBarrier);
            activeBarrier = null;
        }

        activeBarrier = StartCoroutine(UsingBarrier());
    }

    private IEnumerator UsingBarrier()
    {
        float startTime = Time.time;

        while (Time.time - startTime < barrierTime)
        {
            barrierObj.SetActive(true);
            isBarrier = true;

            yield return null;
        }

        isBarrier = false;
        activeBarrier = null;
        barrierObj.SetActive(false);
    }

    public int GetBarId()
    {
        return m_id;
    }
    public void SetBarId(int id)
    {
        m_id = id;
    }
}
