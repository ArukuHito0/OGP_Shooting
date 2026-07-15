using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    // 敵の出現データ
    [System.Serializable]
    private class EnemySpawnData
    {
        public Enemy spawnEnemy;     // スポーンする敵
        public float spawnInterbal;  // スポーン間隔
        public float minSpawnWidth;  // スポーンするX座標の最小値
        public float maxSpawnWidth;  // スポーンするX座標の最大値

        [HideInInspector]
        public float nextSpawnTime;  // 最後にスポーンした時間
    }

    [SerializeField] private EnemySpawnData[] enemySpawnDatas;   // 出現する敵のデータのリスト
    [SerializeField] private GameObject bossEnemy;

    [SerializeField] private float bossSpawnTime;   // ボスがスポーンする時間

    [SerializeField] private float spawnHeight;  // スポーンするY座標

    private Vector2 spawnPos = Vector2.zero;

    private int spawnSeed = -1;
    private bool sendSeed = false;
    private bool receivedSeed = false;
    private bool isBossSpawned = false;

    private System.Random rnd = new System.Random();

    [SerializeField]
    private TextMeshProUGUI seedText;

    private NetworkController m_networkController;
    private TransportTCP m_transport;

    private void Awake()
    {
        // 最後に出現した時間を初期化
        foreach (EnemySpawnData data in enemySpawnDatas)
        {
            data.nextSpawnTime = data.spawnInterbal;
        }

        spawnPos.y = spawnHeight;
    }

    private void Update()
    {
        if (m_networkController == null) return;

        if (!sendSeed && m_networkController.GetHostType() == NetworkController.HostType.Server)
        {
            SendSeed();
        }

        if (!receivedSeed && m_networkController.GetHostType() == NetworkController.HostType.Client)
        {
            ReceiveSeed();
        }

        if (TimeUtil.IsTimeOver(bossSpawnTime))
        {
            SpawnBoss();
        }
        else
        {
            SpawnCheck();
        }
    }

    private void SpawnCheck()
    {
        // 敵のスポーンチェック
        foreach (EnemySpawnData data in enemySpawnDatas)
        {
            // スポーン間隔分時間が経っていたら対象の敵をスポーン
            if (Time.time >= data.nextSpawnTime)
            {
                SpawnEnemy(data);
                // スポーンした時間をセット
                data.nextSpawnTime += data.spawnInterbal;
            }
        }
    }

    private void SpawnEnemy(EnemySpawnData data)
    {
        // スポーンするX座標を抽選
        spawnPos.x = Mathf.Lerp(data.minSpawnWidth, data.maxSpawnWidth, (float)rnd.NextDouble());

        // スポーン座標に対象を生成
        Instantiate(data.spawnEnemy, spawnPos, Quaternion.identity);
    }

    private void SpawnBoss()
    {
        if (isBossSpawned) return;

        isBossSpawned = true;

        spawnPos.x = 0;

        Instantiate(bossEnemy, spawnPos, Quaternion.identity);

        TimeUtil.TimerStop();
    }

    private void SendSeed()
    {
        spawnSeed = Random.Range(int.MinValue, int.MaxValue);
        Debug.Log($"【サーバー】シード値：{spawnSeed}");   
        
        rnd = new System.Random(spawnSeed);

        byte[] buffer = new byte[256];
        buffer = System.BitConverter.GetBytes(spawnSeed);
        m_transport.Send(buffer, buffer.Length);

        SeedTextUpdate();

        sendSeed = true;
    }

    private bool ReceiveSeed()
    {
        byte[] data = new byte[256];

        int recvSize = m_transport.Receive(ref data, data.Length);

        if (recvSize < 0)
        {
            Debug.Log("シード値を受信できませんでした");
            return false;
        }

        spawnSeed = System.BitConverter.ToInt32(data, 0);

        Debug.Log(System.BitConverter.ToString(data, 0, recvSize));

        receivedSeed = true;

        Debug.Log($"【クライアント】シード値：{spawnSeed}");

        rnd = new System.Random(spawnSeed);

        SeedTextUpdate();

        return true;
    }

    public void SetNetworkController(NetworkController networkController)
    {
        m_networkController = networkController;
    }

    public void SetTransportTCP(TransportTCP transportTCP)
    {
        this.m_transport = transportTCP;
    }

    private void SeedTextUpdate()
    {
        if (seedText == null) return;

        seedText.text = "Seed: " + spawnSeed.ToString();
    }
}
