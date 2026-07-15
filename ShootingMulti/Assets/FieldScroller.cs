using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FieldScroller : MonoBehaviour
{
    // スクロールする対象
    [System.Serializable]
    public struct ScrollObject
    {
        public GameObject[] scrollTargets;  // スクロール対象
        public float scrollSpeed;           // スクロールスピード
        public float jumpHeight;            // 対象を飛ばすY座標 
        public float jumpTriggerHeight;     // 対象が飛ぶ時のY座標
    }

    [SerializeField]
    private ScrollObject background;
    [SerializeField]
    private ScrollObject wall;
    [SerializeField]
    private ScrollObject tile;

    // Update is called once per frame
    void Update()
    {
        Scroll(background);
        Scroll(wall);
        Scroll(tile);
    }

    /// <summary>
    /// 渡されたScrollObjectを使ってオブジェクトをスクロールさせる関数
    /// </summary>
    /// <param name="scrollObject"></param>
    private void Scroll(ScrollObject scrollObject)
    {
        foreach (GameObject target in scrollObject.scrollTargets)
        {
            // 下に移動させる
            target.transform.position += Vector3.down * scrollObject.scrollSpeed * Time.deltaTime;

            // 移動させている対象がジャンプ対象の座標まで移動したら、
            // ジャンプ先の座標を代入する
            if (target.transform.position.y <= scrollObject.jumpTriggerHeight)
            {
                Vector3 pos = target.transform.position;
                pos.y = scrollObject.jumpHeight;
                target.transform.position = pos;
            }
        }
    }
}
