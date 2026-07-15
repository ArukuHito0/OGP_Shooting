// 「フロクのいなりずし」の全体シーケンス、フレーム制御
//
// ■プログラムの説明
// 通信の接続、切断、送受信の定型処理をまとめたクラスです.
// 接続全般の処理を OnGUI()、UpdateReady() 関数で行います.
// ゲームは UpdateGame() 関数でを行っています. 
// ゲーム本体のプログラムは GameControllerクラス で処理していますがゲーム内の通信制御は このクラスで処理しています.
// ゲームで使用するデータの送受信は LateUpdate() 関数内の NetworkController.UpdateSync() 関数で処理しています.
// 切断を検知したら NotifyDisconnection() 関数が呼び出されます.
//
/// 役割
/// ・タイトル画面
/// ・ネットワーク接続
/// ・ゲーム開始
/// ・ゲーム進行
/// ・リザルト表示
/// ・切断監視
///
/// また、NetworkControllerを利用して
/// フレーム同期を制御する。
/// 
/// FixedUpdate()
/// ↓
/// ゲーム1フレーム進行
/// ↓
/// Time.timeScale = 0
///

// 通信回りの親であり　ゲーム進行の親

using UnityEngine;
using UnityEngine.SceneManagement;
using System.Net;
using TMPro;
using UnityEngine.UI;

public class Shooting : MonoBehaviour {

    // サーバー側プレイヤーのバー
    public GameObject m_serverPlayerPrefab;
    // クライアント側プレイヤーのバー
    public GameObject m_clientPlayerPrefab;
    // エネミースポナー
    public EnemySpawner m_enemyGenerator;

    // 現在のゲーム状態
    GameMode m_gameMode;
    // デフォルトのタイムスケールを記憶しておく.
    float m_timeScale;

    // 接続先IPアドレス
    string m_hostAddress;
    // ネットワーク同期管理
    public NetworkController m_networkController { get; private set; } = null;

    public TMP_Dropdown playMode;
    public TMP_InputField IPinput;
    public Button serverButton;
    public Button clientButton;
    public Canvas titleCanvas;
    public Canvas inGameCanvas;
    public Canvas resultCanvas;
    public TextMeshProUGUI resultScoreText;
    public TextMeshProUGUI debugShowText;
    private FPSCounter fPSCounter;

    public enum GameMode {
		Ready = 0,  //接続待ち.        
        Game,       //ゲーム中.
        Result,     //結果表示.
	};

	void Awake()
	{
        // デフォルト速度を保存
        m_timeScale = 1;

        // ネットワーク同期完了までは停止
        Time.timeScale = 0;

        if (titleCanvas == null)
        {
            titleCanvas = GameObject.Find("Title Canvas").GetComponent<Canvas>();
        }

        if (inGameCanvas == null)
        {
            inGameCanvas = GameObject.Find("InGame Canvas").GetComponent<Canvas>();
        }

        titleCanvas.enabled = true;
        inGameCanvas.enabled = false;

        fPSCounter = new FPSCounter();
    }


	// Use this for initialization
	void Start()
	{
        // 接続待ち状態から開始
        m_gameMode = GameMode.Ready;

        // ホスト名を取得します.
		m_hostAddress = GetServerIPAddress();
        IPinput.text = m_hostAddress;
    }

    public void OnOptionChanged()
    {
        switch ((NetworkController.PlayMode)playMode.value)
        {
            case NetworkController.PlayMode.Single:
                clientButton.interactable = false;
                break;
            case NetworkController.PlayMode.LocalMulti:
            case NetworkController.PlayMode.NetworkMulti:
                clientButton.interactable = true;
                break;
            default:
                serverButton.interactable = false;
                clientButton.interactable = false;
                break;
        }
    }

    void FixedUpdate() {

        switch (m_gameMode) {
		case GameMode.Ready:
			UpdateReady();
			break;

		case GameMode.Game:
            UpdateGame();
            break;

		case GameMode.Result:
			UpdateResult();
			break;
		}

        /*
			通常のUnityゲームなら

			FixedUpdate
			↓
			物理更新
			↓
			次フレーム

			ですが、このゲームでは

			同期確認
			↓
			同期済みなら1フレーム進める
			↓
			すぐ停止
			↓
			同期確認 ・・・Loop

			という制御になっています。
		 
		 */

        // フレーム同期を進行してよいかチェックします.
        if (m_networkController != null && m_networkController.IsSync()) {
            // ネットワーク入力が揃っていたら同期済みフラグを消す。
            m_networkController.ClearSync();
            
            Time.timeScale = 0; //この周のFixedUpdate関連の更新はfixedDeltaTimｅで更新されるが、2回目以降の呼び出しを防ぐため=0としています.
		}
	}

    // ここで通信処理を行います。
    void LateUpdate(){

        if (m_networkController != null)
        {
            debugShowText.text = "FSP : " + fPSCounter.GetFPS(Time.unscaledDeltaTime) + "\n"
                + m_networkController.GetDebugInfo(Time.unscaledDeltaTime) + "\n"
                + "Time.timeScale = " + Time.timeScale.ToString();

            // UpdateSync() で 入力取得 → 送信 → 受信 → 同期判定 をやっています
            if (m_networkController.UpdateSync()) {
                // 停止状態を解除します
                Resume(); // Time.timeScale = 1; になり FixedUpdate が可能になります
            }
            else {
                // 入力情報を受信していないため次のフレームを処理することができません.
                Suspend(); // Time.timeScale = 0; のままゲームは停止
            }
		}
	}


	// 接続待ち.
	void UpdateReady(){

        //通信接続待ちをしてからゲームを始めます.
        if (m_networkController != null) {

            // ゲーム開始
            if (m_networkController.IsConnected() == true) {

                NetworkController.HostType hostType = m_networkController.GetHostType();

                // GameStart() を呼びます
                GameStart(hostType == NetworkController.HostType.Server);

                // 状態遷移
                m_gameMode = GameMode.Game;
            }
        }
	}

    // ゲーム中.
    void UpdateGame() {
        // 勝敗判定
        if (Boss.isDefeated) {

            // 相手へ ゲーム終了したので切断したい とメッセージを送る 0x01 (0001)
            m_networkController.SuspendSync();

            // 相手も両状済みのメッセージが届いた 0x03 (0011)
            if (m_networkController.IsSuspned() == true) {

				// リザルトへ移行
				m_gameMode = GameMode.Result;
			}
        }
    }
    
	// 結果表示.
	void UpdateResult(){
        resultCanvas.enabled = true;
        resultScoreText.text = ScoreManager.Instance.CurrentScore.ToString();
	}

    // ゲーム再開
    public void Resume(){
        Time.timeScale = m_timeScale;
	}

    // ゲーム停止
    public void Suspend(){
		Time.timeScale = 0;
	}

	// ゲーム開始.
	void GameStart(bool isServer){
        // プレイヤー生成 (バーを生成します)
        GameObject serverPlayer = Instantiate(m_serverPlayerPrefab) as GameObject;
        serverPlayer.GetComponent<PlayerScript>().SetBarId(0);
        serverPlayer.name = m_serverPlayerPrefab.name;

        if ((NetworkController.PlayMode)playMode.value != NetworkController.PlayMode.Single)
        {
            GameObject clientPlayer = Instantiate(m_clientPlayerPrefab) as GameObject;
            clientPlayer.GetComponent<PlayerScript>().SetBarId(1);
            clientPlayer.name = m_clientPlayerPrefab.name;
        }

        inGameCanvas.enabled = true;
        TimeUtil.TimerStart();
	}

    void OnGUI() {

   //     // リザルト終了時はボタンで << リセット >> できるようにします.
   //     GameObject resultController = GameObject.Find(m_resultControllerPrefab.name);
   //     if (resultController && resultController.GetComponent<ResultController>().IsEnd()) {
   //         // 終了ボタンを表示します.
   //         if (GUI.Button(new Rect(20, Screen.height - 100, 80, 80), "RESET")) {
   //             //SceneManager.LoadScene("PingPong");
			//	m_networkController.Disconnect();
			//	m_networkController = null;
   //         } 
			//return;
   //     }

        // 切断検知 (ゲーム中に相手が落ちた場合)
        if (m_networkController != null &&
			m_networkController.IsConnected() == false &&
		    m_networkController.IsSuspned() == false &&
		    m_networkController.GetSyncState() != NetworkController.SyncState.NotStarted) {
            // 切断画面表示 (切断しました)
            NotifyDisconnection(); 
		}
    }

    public void NetworkRunServer()
    {
        if (m_networkController == null)
        {
            PlayerInfo info = PlayerInfo.GetInstance();
            // << サーバー >> として起動します.
            m_networkController = new NetworkController(m_hostAddress, true, (NetworkController.PlayMode)playMode.value);
            info.SetPlayerId(0);  // プレイヤーIDを設定します.

            titleCanvas.enabled = false; // タイトル表示OFF.
        }

        FindObjectOfType<EnemySpawner>().SetNetworkController(m_networkController);
    }

    public void NetworkRunClient()
    {
        if (m_networkController == null)
        {
            PlayerInfo info = PlayerInfo.GetInstance();
            // << クライアント >> として起動します.
            m_networkController = new NetworkController(m_hostAddress, false, (NetworkController.PlayMode)playMode.value);
            info.SetPlayerId(1);  // プレイヤーIDを設定します.

            titleCanvas.enabled = false; // タイトル表示OFF.
        }

        FindObjectOfType<EnemySpawner>().SetNetworkController(m_networkController);
    }

    public void SetTargetAddress(string address)
    {
        m_hostAddress = address;
    }

    // 切断通知.
    void NotifyDisconnection()
	{
		GUISkin skin = GUI.skin;
		GUIStyle style = new GUIStyle(GUI.skin.GetStyle("button"));
		style.normal.textColor = Color.white;
		style.fontSize = 25;
		
		float sx = 450;
		float sy = 200;
		float px = Screen.width / 2 - sx * 0.5f;
		float py = Screen.height / 2 - sy * 0.5f;
		
		string message = "回線が切断しました.\n\nぼたんをおしてね.";
		
		// 終了ボタンを表示します.  
		if (GUI.Button (new Rect (px, py, sx, sy), message, style)) {
			// ゲームが終了しました.
			SceneManager.LoadScene("Shooting");
		}
	}

    public void OnClick()
    {
        SceneManager.LoadScene("Shooting");
    }

	// 端末のIPアドレスを取得 (最初の章の SampleScene でもあったので、Library化してもいいかも)
	public string GetServerIPAddress() {

		string hostAddress = "";

        // ホスト名取得
        string hostname = Dns.GetHostName();

		// ホスト名からIPアドレスを取得します.
		IPAddress[] adrList = Dns.GetHostAddresses(hostname);

        // IPアドレスメイキング
		for (int i = 0; i < adrList.Length; ++i) {
			string addr = adrList[i].ToString();
			string [] c = addr.Split('.');

            // IPv4選択
            if (c.Length == 4) {
				hostAddress = addr;
				break;
			}
		}

		return hostAddress;
	}
}