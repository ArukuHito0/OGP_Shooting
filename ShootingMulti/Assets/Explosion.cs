using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Explosion : MonoBehaviour
{
    private void Awake()
    {
        Invoke(nameof(Extinction), 0.3f);
    }

    private void Extinction()
    {
        Destroy(gameObject);
    }
}
